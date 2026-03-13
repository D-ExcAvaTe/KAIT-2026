using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.Rendering;

// ─────────────────────────────────────────────────────────────────────────────
// SelectionVisualizer
//
// Uses GL (OpenGL immediate mode) in OnRenderObject() so lines always appear
// in the Game View — no Gizmos toggle required. Also visible in Scene View.
//
// Attach to any always-alive GameObject in the scene.
// ─────────────────────────────────────────────────────────────────────────────
public class SelectionVisualizer : MonoBehaviour
{
    [Header("Boid Colors")]
    [SerializeField] private Color m_flockingRingColor   = new Color(1f,  1f,  1f,  0.9f);
    [SerializeField] private Color m_separationRingColor = new Color(1f,  0.2f,0.2f,0.9f);
    [SerializeField] private Color m_fovConeColor        = new Color(0f,  1f,  1f,  0.9f);
    [SerializeField] private Color m_neighborColor       = new Color(1f,  1f,  0f,  0.8f);
    [SerializeField] private Color m_velocityColor       = new Color(0.3f,0.3f,1f,  1f);

    [Header("Tower Colors")]
    [SerializeField] private Color m_rangeRingColor  = new Color(0.2f,1f,0.3f,0.9f);
    [SerializeField] private Color m_targetLineColor = new Color(1f,  0.4f,0.1f,1f);

    [Header("Settings")]
    [SerializeField] private int m_circleSegments = 32;

    // ── GL material ───────────────────────────────────────────────────────────
    private Material _mat;

    private EntityManager _em;
    private EntityQuery   _spatialHashQuery;

    // ─────────────────────────────────────────────────────────────────────────

    private void Start()
    {
        // "Hidden/Internal-Colored" is built into every Unity installation.
        // It draws un-textured colored geometry with alpha blending.
        var shader = Shader.Find("Hidden/Internal-Colored");
        _mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        _mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        _mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        _mat.SetInt("_Cull",     (int)CullMode.Off);
        _mat.SetInt("_ZWrite",   0);
        _mat.SetInt("_ZTest",    (int)CompareFunction.Always); // draw on top of everything

        _em               = World.DefaultGameObjectInjectionWorld.EntityManager;
        _spatialHashQuery = _em.CreateEntityQuery(typeof(SpatialHashData));
    }

    private void OnDestroy()
    {
        if (_mat != null) Destroy(_mat);
    }

    // OnRenderObject fires after the camera finishes rendering its frame.
    // Lines drawn here appear directly in the Game View output.
    private void OnRenderObject()
    {
        if (!Application.isPlaying) return;
        var sel = SelectionManager.Instance;
        if (sel == null || sel.CurrentType == SelectionManager.SelectionType.None) return;

        _mat.SetPass(0);
        GL.PushMatrix();

        if      (sel.CurrentType == SelectionManager.SelectionType.Boid)  DrawBoid(sel);
        else if (sel.CurrentType == SelectionManager.SelectionType.Tower) DrawTower(sel);

        GL.PopMatrix();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // BOID
    // ─────────────────────────────────────────────────────────────────────────
    private void DrawBoid(SelectionManager sel)
    {
        if (!_em.Exists(sel.SelectedEntity)) return;

        LocalTransform lt     = _em.GetComponentData<LocalTransform>(sel.SelectedEntity);
        BoidData       data   = sel.SelectedBoidData;
        BoidConfig     config = sel.SelectedBoidConfig;
        Vector3        pos    = lt.Position;

        Vector3 forward = math.lengthsq(data.velocity) > 0.001f
            ? (Vector3)math.normalize(data.velocity)
            : (Vector3)math.forward(lt.Rotation);

        DrawCircleXZ(pos, config.flockingRadius,   m_flockingRingColor);
        DrawCircleXZ(pos, config.separationRadius, m_separationRingColor);
        DrawFOVCone(pos, forward, config.flockingFOVThreshold, config.flockingRadius);
        DrawLine(pos, pos + forward * 1.5f, m_velocityColor);
        DrawNeighborLines(pos, config.flockingRadius);
    }

    private void DrawNeighborLines(Vector3 origin, float radius)
    {
        if (!_spatialHashQuery.HasSingleton<SpatialHashData>()) return;

        SpatialHashData hashData = _spatialHashQuery.GetSingleton<SpatialHashData>();
        float radiusSq = radius * radius;
        int   cellX    = (int)math.floor(origin.x / hashData.cellSize);
        int   cellZ    = (int)math.floor(origin.z / hashData.cellSize);

        for (int i = -1; i <= 1; i++)
        for (int j = -1; j <= 1; j++)
        {
            long key = SpatialHash.Key(cellX + i, cellZ + j);
            if (!hashData.hashMap.TryGetFirstValue(key, out BoidGridData nb, out var it)) continue;
            do
            {
                float3 d = new float3(origin.x, 0, origin.z) -
                           new float3(nb.position.x, 0, nb.position.z);
                if (math.lengthsq(d) < radiusSq)
                    DrawLine(origin, nb.position, m_neighborColor);
            }
            while (hashData.hashMap.TryGetNextValue(out nb, ref it));
        }
    }

    private void DrawFOVCone(Vector3 origin, Vector3 forward, float fovThreshold, float length)
    {
        float      halfAngle = Mathf.Acos(fovThreshold) * Mathf.Rad2Deg;
        Quaternion leftRot   = Quaternion.AngleAxis(-halfAngle, Vector3.up);
        Quaternion rightRot  = Quaternion.AngleAxis( halfAngle, Vector3.up);

        DrawLine(origin, origin + leftRot  * forward * length, m_fovConeColor);
        DrawLine(origin, origin + rightRot * forward * length, m_fovConeColor);

        int     steps     = 16;
        float   stepAngle = halfAngle * 2f / steps;
        Vector3 prev      = origin + leftRot * forward * length;
        for (int i = 1; i <= steps; i++)
        {
            Quaternion r   = Quaternion.AngleAxis(-halfAngle + stepAngle * i, Vector3.up);
            Vector3    cur = origin + (r * forward) * length;
            DrawLine(prev, cur, m_fovConeColor);
            prev = cur;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // TOWER
    // ─────────────────────────────────────────────────────────────────────────
    private void DrawTower(SelectionManager sel)
    {
        if (!_em.Exists(sel.SelectedEntity)) return;

        LocalTransform lt   = _em.GetComponentData<LocalTransform>(sel.SelectedEntity);
        TowerData      data = sel.SelectedTowerData;
        Vector3        pos  = lt.Position;

        DrawCircleXZ(pos, data.AttackRange, m_rangeRingColor);

        if (data.TargetEntity != Entity.Null && _em.Exists(data.TargetEntity))
        {
            Vector3 tPos = _em.GetComponentData<LocalTransform>(data.TargetEntity).Position;
            DrawLine(pos, tPos, m_targetLineColor);
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // GL primitives — each call must be wrapped with _mat.SetPass(0) before use
    // ─────────────────────────────────────────────────────────────────────────
    private void DrawLine(Vector3 a, Vector3 b, Color color)
    {
        GL.Begin(GL.LINES);
        GL.Color(color);
        GL.Vertex(a);
        GL.Vertex(b);
        GL.End();
    }

    private void DrawCircleXZ(Vector3 center, float radius, Color color)
    {
        float   step = 360f / m_circleSegments;
        Vector3 prev = center + new Vector3(radius, 0f, 0f);

        GL.Begin(GL.LINES);
        GL.Color(color);
        for (int i = 1; i <= m_circleSegments; i++)
        {
            float   a   = i * step * Mathf.Deg2Rad;
            Vector3 cur = center + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            GL.Vertex(prev);
            GL.Vertex(cur);
            prev = cur;
        }
        GL.End();
    }
}
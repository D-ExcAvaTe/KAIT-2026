using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// SelectionVisualizer
//
// Uses Debug.DrawLine / Debug.DrawRay in Update() instead of OnDrawGizmos.
// Debug.Draw* always shows in the Game View (no Gizmos toggle needed),
// AND shows in Scene View. Duration = 0 means lines last exactly one frame.
// ─────────────────────────────────────────────────────────────────────────────
public class SelectionVisualizer : MonoBehaviour
{
    [Header("Boid Colors")]
    [SerializeField] private Color m_flockingRingColor   = new Color(1f, 1f, 1f, 0.8f);
    [SerializeField] private Color m_separationRingColor = new Color(1f, 0.2f, 0.2f, 0.9f);
    [SerializeField] private Color m_fovConeColor        = new Color(0f, 1f, 1f, 0.9f);
    [SerializeField] private Color m_neighborColor       = new Color(1f, 1f, 0f, 0.9f);
    [SerializeField] private Color m_velocityColor       = Color.blue;

    [Header("Tower Colors")]
    [SerializeField] private Color m_rangeRingColor  = new Color(0.2f, 1f, 0.3f, 0.8f);
    [SerializeField] private Color m_targetLineColor = new Color(1f, 0.4f, 0.1f, 1f);

    [Header("Settings")]
    [SerializeField] private int m_circleSegments = 32;

    private EntityManager _em;
    private EntityQuery   _spatialHashQuery;

    private void Start()
    {
        _em               = World.DefaultGameObjectInjectionWorld.EntityManager;
        _spatialHashQuery = _em.CreateEntityQuery(typeof(SpatialHashData));
    }

    private void Update()
    {
        if (!Application.isPlaying) return;
        var sel = SelectionManager.Instance;
        if (sel == null || sel.CurrentType == SelectionManager.SelectionType.None) return;

        if      (sel.CurrentType == SelectionManager.SelectionType.Boid)  DrawBoid(sel);
        else if (sel.CurrentType == SelectionManager.SelectionType.Tower) DrawTower(sel);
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
        Debug.DrawRay(pos, forward * 1.5f, m_velocityColor);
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
            if (!hashData.hashMap.TryGetFirstValue(key, out BoidGridData neighbor, out var it))
                continue;
            do
            {
                float3 d = new float3(origin.x, 0, origin.z) - new float3(neighbor.position.x, 0, neighbor.position.z);
                if (math.lengthsq(d) < radiusSq)
                    Debug.DrawLine(origin, neighbor.position, m_neighborColor);
            }
            while (hashData.hashMap.TryGetNextValue(out neighbor, ref it));
        }
    }

    private void DrawFOVCone(Vector3 origin, Vector3 forward, float fovThreshold, float length)
    {
        // fovThreshold = cos(halfAngle), so halfAngle = acos(threshold)
        float halfAngle = Mathf.Acos(fovThreshold) * Mathf.Rad2Deg;
        Quaternion leftRot  = Quaternion.AngleAxis(-halfAngle, Vector3.up);
        Quaternion rightRot = Quaternion.AngleAxis( halfAngle, Vector3.up);

        Vector3 leftEdge  = leftRot  * forward;
        Vector3 rightEdge = rightRot * forward;
        Debug.DrawRay(origin, leftEdge  * length, m_fovConeColor);
        Debug.DrawRay(origin, rightEdge * length, m_fovConeColor);

        // Arc across the cone tip
        int   steps     = 16;
        float stepAngle = halfAngle * 2f / steps;
        Vector3 prev    = origin + leftEdge * length;
        for (int i = 1; i <= steps; i++)
        {
            Quaternion r   = Quaternion.AngleAxis(-halfAngle + stepAngle * i, Vector3.up);
            Vector3    cur = origin + (r * forward) * length;
            Debug.DrawLine(prev, cur, m_fovConeColor);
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
            Vector3 targetPos = _em.GetComponentData<LocalTransform>(data.TargetEntity).Position;
            Debug.DrawLine(pos, targetPos, m_targetLineColor);
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────────────
    private void DrawCircleXZ(Vector3 center, float radius, Color color)
    {
        float   step = 360f / m_circleSegments;
        Vector3 prev = center + new Vector3(radius, 0f, 0f);
        for (int i = 1; i <= m_circleSegments; i++)
        {
            float   a   = i * step * Mathf.Deg2Rad;
            Vector3 cur = center + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            Debug.DrawLine(prev, cur, color);
            prev = cur;
        }
    }
}
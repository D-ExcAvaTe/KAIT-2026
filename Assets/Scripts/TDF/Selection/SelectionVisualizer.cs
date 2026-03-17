using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// SelectionVisualizer
//
// Spawns your own prefabs when something is selected and destroys them
// when deselected. You supply the art — this script handles lifetime and
// sizing/positioning each frame.
//
// RING PREFAB — make a unit-radius circle mesh (radius = 1 world unit).
//   The script scales it uniformly so it matches the actual game radius.
//
// LINE PREFAB — add a LineRenderer component with 2 positions.
//   The script sets positions[0] = tower, positions[1] = target each frame.
//   Width, material, color — all yours to set on the prefab.
//
// FOV + NEIGHBOR LINES still use GL (they're dynamic every frame and
// awkward to represent with prefab instances).
// ─────────────────────────────────────────────────────────────────────────────
public class SelectionVisualizer : MonoBehaviour
{
    // ── Boid prefab slots ─────────────────────────────────────────────────────
    [Header("Boid Selection Prefabs")]
    [Tooltip("Unit-radius circle mesh (radius=1). Scaled to flocking radius.")]
    public GameObject FlockingRingPrefab;
    [Tooltip("Unit-radius circle mesh. Scaled to separation radius.")]
    public GameObject SeparationRingPrefab;

    // ── Tower prefab slots ────────────────────────────────────────────────────
    [Header("Tower Selection Prefabs")]
    [Tooltip("Unit-radius circle mesh. Scaled to attack range.")]
    public GameObject AttackRingPrefab;
    [Tooltip("GameObject with a LineRenderer (2 positions). Drawn tower → target.")]
    public GameObject TargetLinePrefab;

    // ── Fallback GL for FOV cone + neighbor lines ─────────────────────────────
    [Header("GL Overlay (FOV + Neighbors)")]
    [SerializeField] private Color m_fovConeColor    = new Color(0f, 1f, 1f, 0.8f);
    [SerializeField] private Color m_neighborColor   = new Color(1f, 1f, 0f, 0.7f);
    [SerializeField] private Color m_velocityColor   = new Color(0.3f, 0.3f, 1f, 1f);
    [SerializeField] private int   m_circleSegments  = 32;

    // ── Live instances ────────────────────────────────────────────────────────
    private GameObject _flockingRingInst;
    private GameObject _separationRingInst;
    private GameObject _attackRingInst;
    private GameObject _targetLineInst;
    private LineRenderer _targetLR;

    // ── GL ────────────────────────────────────────────────────────────────────
    private Material _glMat;

    // ── ECS ───────────────────────────────────────────────────────────────────
    private EntityManager _em;
    private EntityQuery   _spatialHashQuery;

    // ─────────────────────────────────────────────────────────────────────────

    private void Start()
    {
        _em               = World.DefaultGameObjectInjectionWorld.EntityManager;
        _spatialHashQuery = _em.CreateEntityQuery(typeof(SpatialHashData));

        var shader = Shader.Find("Hidden/Internal-Colored");
        _glMat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        _glMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        _glMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        _glMat.SetInt("_Cull",    (int)UnityEngine.Rendering.CullMode.Off);
        _glMat.SetInt("_ZWrite",  0);
        _glMat.SetInt("_ZTest",   (int)UnityEngine.Rendering.CompareFunction.Always);

        // Listen for selection changes to spawn / despawn prefab instances
        if (SelectionManager.Instance != null)
            SelectionManager.Instance.OnSelectionChanged += OnSelectionChanged;
    }

    private void OnDestroy()
    {
        if (SelectionManager.Instance != null)
            SelectionManager.Instance.OnSelectionChanged -= OnSelectionChanged;
        DestroyAllInstances();
        if (_glMat != null) Destroy(_glMat);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Selection events — spawn or destroy prefab instances
    // ─────────────────────────────────────────────────────────────────────────
    private void OnSelectionChanged(Unity.Entities.Entity entity,
                                    SelectionManager.SelectionType type)
    {
        DestroyAllInstances();

        if (type == SelectionManager.SelectionType.Boid)
        {
            _flockingRingInst   = SpawnPrefab(FlockingRingPrefab);
            _separationRingInst = SpawnPrefab(SeparationRingPrefab);
        }
        else if (type == SelectionManager.SelectionType.Tower)
        {
            _attackRingInst = SpawnPrefab(AttackRingPrefab);
            _targetLineInst = SpawnPrefab(TargetLinePrefab);
            if (_targetLineInst != null)
                _targetLR = _targetLineInst.GetComponent<LineRenderer>();
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Update — reposition / rescale every frame
    // ─────────────────────────────────────────────────────────────────────────
    private void Update()
    {
        var sel = SelectionManager.Instance;
        if (sel == null || sel.CurrentType == SelectionManager.SelectionType.None) return;

        if (sel.CurrentType == SelectionManager.SelectionType.Boid)
            UpdateBoidInstances(sel);
        else if (sel.CurrentType == SelectionManager.SelectionType.Tower)
            UpdateTowerInstances(sel);
    }

    private void UpdateBoidInstances(SelectionManager sel)
    {
        if (!_em.Exists(sel.SelectedEntity)) return;

        LocalTransform lt     = _em.GetComponentData<LocalTransform>(sel.SelectedEntity);
        BoidConfig     config = sel.SelectedBoidConfig;
        Vector3        pos    = lt.Position;
        // Rings sit flat on the ground (Y = entity Y)
        SetRingTransform(_flockingRingInst,   pos, config.flockingRadius);
        SetRingTransform(_separationRingInst, pos, config.separationRadius);
    }

    private void UpdateTowerInstances(SelectionManager sel)
    {
        if (!_em.Exists(sel.SelectedEntity)) return;

        LocalTransform lt   = _em.GetComponentData<LocalTransform>(sel.SelectedEntity);
        TowerData      data = sel.SelectedTowerData;
        Vector3        pos  = lt.Position;

        SetRingTransform(_attackRingInst, pos, data.AttackRange);

        // Line renderer: tower → current target
        if (_targetLR != null)
        {
            _targetLineInst.SetActive(
                data.TargetEntity != Unity.Entities.Entity.Null &&
                _em.Exists(data.TargetEntity));

            if (_targetLineInst.activeSelf)
            {
                Vector3 tPos = _em.GetComponentData<LocalTransform>(data.TargetEntity).Position;
                _targetLR.SetPosition(0, pos);
                _targetLR.SetPosition(1, tPos);
            }
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // GL overlay — FOV cone and neighbor lines (boid only)
    // ─────────────────────────────────────────────────────────────────────────
    private void OnRenderObject()
    {
        if (!Application.isPlaying) return;
        var sel = SelectionManager.Instance;
        if (sel == null || sel.CurrentType != SelectionManager.SelectionType.Boid) return;
        if (!_em.Exists(sel.SelectedEntity)) return;

        LocalTransform lt     = _em.GetComponentData<LocalTransform>(sel.SelectedEntity);
        BoidData       data   = sel.SelectedBoidData;
        BoidConfig     config = sel.SelectedBoidConfig;
        Vector3        pos    = lt.Position;

        Vector3 forward = math.lengthsq(data.velocity) > 0.001f
            ? (Vector3)math.normalize(data.velocity)
            : (Vector3)math.forward(lt.Rotation);

        _glMat.SetPass(0);
        GL.PushMatrix();
        DrawFOVCone(pos, forward, config.flockingFOVThreshold, config.flockingRadius);
        DrawLine(pos, pos + forward * 1.5f, m_velocityColor);
        DrawNeighborLines(pos, config.flockingRadius);
        GL.PopMatrix();
    }

    private void DrawNeighborLines(Vector3 origin, float radius)
    {
        if (!_spatialHashQuery.HasSingleton<SpatialHashData>()) return;
        SpatialHashData hashData = _spatialHashQuery.GetSingleton<SpatialHashData>();
        float radiusSq = radius * radius;
        int   cx       = (int)math.floor(origin.x / hashData.cellSize);
        int   cz       = (int)math.floor(origin.z / hashData.cellSize);
        for (int i = -1; i <= 1; i++)
        for (int j = -1; j <= 1; j++)
        {
            long key = SpatialHash.Key(cx + i, cz + j);
            if (!hashData.hashMap.TryGetFirstValue(key, out BoidGridData nb, out var it)) continue;
            do
            {
                float3 d = new float3(origin.x,0,origin.z) - new float3(nb.position.x,0,nb.position.z);
                if (math.lengthsq(d) < radiusSq)
                    DrawLine(origin, nb.position, m_neighborColor);
            }
            while (hashData.hashMap.TryGetNextValue(out nb, ref it));
        }
    }

    private void DrawFOVCone(Vector3 origin, Vector3 forward, float fovThreshold, float length)
    {
        float      half  = Mathf.Acos(fovThreshold) * Mathf.Rad2Deg;
        Quaternion lRot  = Quaternion.AngleAxis(-half, Vector3.up);
        Quaternion rRot  = Quaternion.AngleAxis( half, Vector3.up);
        DrawLine(origin, origin + lRot * forward * length, m_fovConeColor);
        DrawLine(origin, origin + rRot * forward * length, m_fovConeColor);
        int     steps = 16;
        float   step  = half * 2f / steps;
        Vector3 prev  = origin + lRot * forward * length;
        for (int i = 1; i <= steps; i++)
        {
            Quaternion r   = Quaternion.AngleAxis(-half + step * i, Vector3.up);
            Vector3    cur = origin + (r * forward) * length;
            DrawLine(prev, cur, m_fovConeColor);
            prev = cur;
        }
    }

    private void DrawLine(Vector3 a, Vector3 b, Color c)
    {
        GL.Begin(GL.LINES);
        GL.Color(c);
        GL.Vertex(a); GL.Vertex(b);
        GL.End();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Positions the ring on the XZ plane at entityPos and scales it so a
    /// unit-radius circle (radius=1) matches the given worldRadius.
    /// </summary>
    private static void SetRingTransform(GameObject go, Vector3 center, float worldRadius)
    {
        if (go == null) return;
        go.transform.position   = center;
        go.transform.localScale = Vector3.one * worldRadius;
    }

    private static GameObject SpawnPrefab(GameObject prefab)
    {
        if (prefab == null) return null;
        var go = Instantiate(prefab);
        go.SetActive(true);
        return go;
    }

    private void DestroyAllInstances()
    {
        DestroyInstance(ref _flockingRingInst);
        DestroyInstance(ref _separationRingInst);
        DestroyInstance(ref _attackRingInst);
        DestroyInstance(ref _targetLineInst);
        _targetLR = null;
    }

    private static void DestroyInstance(ref GameObject go)
    {
        if (go != null) { Destroy(go); go = null; }
    }
}
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.InputSystem;

// ─────────────────────────────────────────────────────────────────────────────
// Controls during placement:
//   Left click on VALID cell   → place tower, end placement
//   Left click on INVALID cell → cancel placement
//   Right click / middle click / ESC / any keyboard key → cancel placement
// ─────────────────────────────────────────────────────────────────────────────
public class TowerPlacementManager : MonoBehaviour
{
    public static TowerPlacementManager Instance { get; private set; }

    public bool IsPlacing { get; private set; }

    [Header("Ghost Materials")]
    [SerializeField] private Material m_validMaterial;
    [SerializeField] private Material m_invalidMaterial;

    private TowerConfigSO _pendingConfig;
    private GameObject    _ghostGO;
    private Renderer[]    _ghostRenderers;

    private readonly HashSet<Vector2Int> _occupiedCells = new();

    private EntityManager _em;
    private EntityQuery   _gridQuery;
    private EntityQuery   _flowQuery;
    private EntityQuery   _registryQuery;
    private EntityQuery   _benchmarkQuery;
    private Camera        _cam;
    private Plane         _groundPlane = new Plane(Vector3.up, Vector3.zero);

    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        _em             = World.DefaultGameObjectInjectionWorld.EntityManager;
        _gridQuery      = _em.CreateEntityQuery(typeof(GridData));
        _flowQuery      = _em.CreateEntityQuery(typeof(FlowFieldData));
        _registryQuery  = _em.CreateEntityQuery(typeof(TowerPrefabElement));
        //_benchmarkQuery = _em.CreateEntityQuery(typeof(BenchmarkConfig));
        _cam            = Camera.main;
    }

    private void Update()
    {
        if (!IsPlacing) return;

        UpdateGhost();

        // ── Left click ────────────────────────────────────────────────────
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            bool placed = TryPlace();
            if (!placed) Cancel(); // invalid cell → auto-cancel
            return;
        }

        // ── Everything else cancels ───────────────────────────────────────
        if (Mouse.current.rightButton.wasPressedThisFrame  ||
            Mouse.current.middleButton.wasPressedThisFrame ||
            Keyboard.current.escapeKey.wasPressedThisFrame ||
            Keyboard.current.anyKey.wasPressedThisFrame)
            Cancel();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────────────

    public void StartPlacement(TowerConfigSO config)
    {
        if (IsPlacing) Cancel();
        _pendingConfig = config;
        IsPlacing      = true;
        if (config.PreviewPrefab != null)
        {
            _ghostGO        = Instantiate(config.PreviewPrefab);
            _ghostRenderers = _ghostGO.GetComponentsInChildren<Renderer>();
        }
    }

    public void Cancel()
    {
        if (_ghostGO != null) Destroy(_ghostGO);
        _ghostGO        = null;
        _ghostRenderers = null;
        _pendingConfig  = null;
        IsPlacing       = false;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Ghost
    // ─────────────────────────────────────────────────────────────────────────

    private void UpdateGhost()
    {
        if (_ghostGO == null) return;
        if (!GetMouseCell(out Vector2Int cell, out Vector3 snapped)) return;

        _ghostGO.transform.position = snapped;

        bool   valid = IsValidCell(cell);
        Material mat = valid ? m_validMaterial : m_invalidMaterial;
        if (mat != null)
            foreach (var r in _ghostRenderers) r.sharedMaterial = mat;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Placement
    // ─────────────────────────────────────────────────────────────────────────

    /// <returns>true if placement succeeded, false if cell is invalid</returns>
    private bool TryPlace()
    {
        if (!GetMouseCell(out Vector2Int cell, out Vector3 snapped)) return false;
        if (!IsValidCell(cell)) return false;

        Entity prefab = FindPrefabEntity(_pendingConfig.TowerTypeId);
        if (prefab == Entity.Null)
        {
            Debug.LogWarning($"[TowerPlacement] No baked prefab for TowerTypeId {_pendingConfig.TowerTypeId}");
            return false;
        }

        Entity tower = _em.Instantiate(prefab);
        _em.SetComponentData(tower, LocalTransform.FromPosition(
            new float3(snapped.x, snapped.y, snapped.z)));

        _occupiedCells.Add(cell);

        // ── Trigger FlowField regeneration ───────────────────────────────
        // Sets ShouldGenerateFlowField = true on the BenchmarkConfig singleton,
        // which the FlowFieldSystem reads each frame to know when to rebuild.
        // if (_benchmarkQuery.HasSingleton<BenchmarkConfig>())
        // {
        //     var cfg = _benchmarkQuery.GetSingleton<BenchmarkConfig>();
        //     cfg.ShouldGenerateFlowField = true;
        //     _benchmarkQuery.SetSingleton(cfg);
        // }

        Cancel();
        return true;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Validity
    // ─────────────────────────────────────────────────────────────────────────

    private bool IsValidCell(Vector2Int cell)
    {
        if (!_gridQuery.HasSingleton<GridData>()) return false;
        GridData grid = _gridQuery.GetSingleton<GridData>();

        int2 gp = new int2(cell.x, cell.y);
        if (!GridHelper.IsInsideGrid(gp, grid.GridSize)) return false;

        if (_flowQuery.HasSingleton<FlowFieldData>())
        {
            FlowFieldData ff = _flowQuery.GetSingleton<FlowFieldData>();
            if (ff.Cost.TryGetValue(gp, out byte cost) && cost >= 255) return false;
        }

        return !_occupiedCells.Contains(cell);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────────────

    private bool GetMouseCell(out Vector2Int cell, out Vector3 snapped)
    {
        cell = default; snapped = default;
        Ray ray = _cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (!_groundPlane.Raycast(ray, out float dist)) return false;
        Vector3 hit = ray.GetPoint(dist);
        if (!_gridQuery.HasSingleton<GridData>()) return false;
        GridData grid = _gridQuery.GetSingleton<GridData>();
        if (!GridHelper.TryWorldToGrid(new float3(hit.x, hit.y, hit.z), grid, out int2 gp)) return false;
        cell = new Vector2Int(gp.x, gp.y);
        float3 s = GridHelper.GridToWorld(gp, grid);
        snapped = new Vector3(s.x, s.y, s.z);
        return true;
    }

    private Entity FindPrefabEntity(int typeId)
    {
        var entities = _registryQuery.ToEntityArray(Allocator.Temp);
        Entity found = Entity.Null;
        foreach (Entity re in entities)
        {
            var buf = _em.GetBuffer<TowerPrefabElement>(re);
            foreach (var e in buf)
                if (e.TowerTypeId == typeId) { found = e.PrefabEntity; break; }
            if (found != Entity.Null) break;
        }
        entities.Dispose();
        return found;
    }
}
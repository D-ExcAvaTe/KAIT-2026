using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.InputSystem;

// ─────────────────────────────────────────────────────────────────────────────
// TowerPlacementManager  (Mono singleton)
//
// Flow:
//   UI card calls StartPlacement(config)
//     → ghost preview GO spawns and follows mouse snapped to grid
//     → Green renderer = can place, Red = blocked
//     → Left click confirms placement → spawns ECS tower entity
//     → Right click / ESC cancels
//
// Validity checks (AND — all must pass):
//   1. Mouse is inside the grid
//   2. FlowField Cost at that cell != 255 (not an obstacle)
//   3. Cell not already occupied by another tower (tracked in _occupiedCells)
//
// Note: after placing a tower you'll want to regenerate the FlowField so
// enemies path around it. Wire that up when your buddy's FlowField work is done.
// ─────────────────────────────────────────────────────────────────────────────
public class TowerPlacementManager : MonoBehaviour
{
    public static TowerPlacementManager Instance { get; private set; }

    public bool IsPlacing { get; private set; }

    [Header("Placement Feedback Materials")]
    [SerializeField] private Material m_validMaterial;
    [SerializeField] private Material m_invalidMaterial;

    // ── Private ───────────────────────────────────────────────────────────────
    private TowerConfigSO  _pendingConfig;
    private GameObject     _ghostGO;
    private Renderer[]     _ghostRenderers;

    // Tracks which grid cells have towers so we don't double-place
    private readonly HashSet<Vector2Int> _occupiedCells = new();

    // Cached ECS access
    private EntityManager _em;
    private EntityQuery   _gridQuery;
    private EntityQuery   _flowQuery;
    private EntityQuery   _registryQuery;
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
        _cam            = Camera.main;
    }

    private void Update()
    {
        if (!IsPlacing) return;

        UpdateGhostPosition();

        // Confirm placement
        if (Mouse.current.leftButton.wasPressedThisFrame)
            TryPlace();

        // Cancel
        if (Mouse.current.rightButton.wasPressedThisFrame ||
            Keyboard.current.escapeKey.wasPressedThisFrame)
            CancelPlacement();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Public API — call from UI card
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>Called by the UI drag/button to start placing a tower.</summary>
    public void StartPlacement(TowerConfigSO config)
    {
        if (IsPlacing) CancelPlacement();

        _pendingConfig = config;
        IsPlacing      = true;

        // Spawn the ghost preview GO (plain Mono GO — not ECS)
        if (config.PreviewPrefab != null)
        {
            _ghostGO        = Instantiate(config.PreviewPrefab);
            _ghostRenderers = _ghostGO.GetComponentsInChildren<Renderer>();
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Ghost update
    // ─────────────────────────────────────────────────────────────────────────

    private void UpdateGhostPosition()
    {
        if (!GetMouseGridCell(out Vector2Int cell, out Vector3 worldSnapped)) return;

        if (_ghostGO != null)
        {
            _ghostGO.transform.position = worldSnapped;

            bool canPlace = IsValidPlacement(cell);
            Material mat  = canPlace ? m_validMaterial : m_invalidMaterial;

            if (mat != null)
                foreach (var r in _ghostRenderers)
                    r.sharedMaterial = mat;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Placement
    // ─────────────────────────────────────────────────────────────────────────

    private void TryPlace()
    {
        if (!GetMouseGridCell(out Vector2Int cell, out Vector3 worldSnapped)) return;
        if (!IsValidPlacement(cell)) return;

        // ── Look up the prefab entity from the baked registry ────────────
        Entity prefabEntity = FindPrefabEntity(_pendingConfig.TowerTypeId);
        if (prefabEntity == Entity.Null)
        {
            Debug.LogWarning($"[TowerPlacement] No baked prefab found for TowerTypeId {_pendingConfig.TowerTypeId}. " +
                             $"Make sure TowerPrefabRegistryAuthoring is in the SubScene.");
            return;
        }

        // ── Instantiate the ECS tower entity ─────────────────────────────
        Entity tower = _em.Instantiate(prefabEntity);
        _em.SetComponentData(tower, LocalTransform.FromPosition(
            new float3(worldSnapped.x, worldSnapped.y, worldSnapped.z)));

        // Mark cell as occupied
        _occupiedCells.Add(cell);

        // ── TODO: trigger FlowField regeneration here once your buddy ─────
        //         has wired that up. The enemies need to re-path around the
        //         newly placed tower.

        CancelPlacement(); // clean up ghost, reset state
    }

    private void CancelPlacement()
    {
        if (_ghostGO != null) Destroy(_ghostGO);
        _ghostGO        = null;
        _ghostRenderers = null;
        _pendingConfig  = null;
        IsPlacing       = false;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Validity
    // ─────────────────────────────────────────────────────────────────────────

    private bool IsValidPlacement(Vector2Int cell)
    {
        // 1. Must be inside grid
        if (!_gridQuery.HasSingleton<GridData>()) return false;
        GridData grid = _gridQuery.GetSingleton<GridData>();

        int2 gridPos = new int2(cell.x, cell.y);
        if (!GridHelper.IsInsideGrid(gridPos, grid.GridSize)) return false;

        // 2. Must not be an obstacle cell (Cost == 255 in FlowField)
        if (_flowQuery.HasSingleton<FlowFieldData>())
        {
            FlowFieldData ff = _flowQuery.GetSingleton<FlowFieldData>();
            if (ff.Cost.TryGetValue(gridPos, out byte cost) && cost >= 255)
                return false;
        }

        // 3. Must not already have a tower
        if (_occupiedCells.Contains(cell)) return false;

        return true;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>Raycast mouse to ground → snap to nearest grid cell center.</summary>
    private bool GetMouseGridCell(out Vector2Int cell, out Vector3 worldSnapped)
    {
        cell        = default;
        worldSnapped = default;

        Ray ray = _cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (!_groundPlane.Raycast(ray, out float dist)) return false;

        Vector3 hitPos = ray.GetPoint(dist);

        if (!_gridQuery.HasSingleton<GridData>()) return false;
        GridData grid = _gridQuery.GetSingleton<GridData>();

        float3 hitPos3 = new float3(hitPos.x, hitPos.y, hitPos.z);
        if (!GridHelper.TryWorldToGrid(hitPos3, grid, out int2 gridPos)) return false;

        cell         = new Vector2Int(gridPos.x, gridPos.y);
        float3 snapped = GridHelper.GridToWorld(gridPos, grid);
        worldSnapped = new Vector3(snapped.x, snapped.y, snapped.z);
        return true;
    }

    /// <summary>Finds the baked prefab entity matching the given TowerTypeId.</summary>
    private Entity FindPrefabEntity(int typeId)
    {
        NativeArray<Entity> registryEntities =
            _registryQuery.ToEntityArray(Allocator.Temp);

        Entity found = Entity.Null;

        foreach (Entity re in registryEntities)
        {
            DynamicBuffer<TowerPrefabElement> buffer =
                _em.GetBuffer<TowerPrefabElement>(re);

            foreach (var elem in buffer)
            {
                if (elem.TowerTypeId == typeId)
                {
                    found = elem.PrefabEntity;
                    break;
                }
            }
            if (found != Entity.Null) break;
        }

        registryEntities.Dispose();
        return found;
    }
}

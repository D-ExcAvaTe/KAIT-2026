using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.InputSystem;

// ═════════════════════════════════════════════════════════════════════════════
// TowerPlacementManager - Handles tower placement with zone validation
//
// NEW FEATURES:
// - Validates placement against PlacementZone restrictions
// - Adds ObstacleData to towers so boids avoid them
// - Triggers flow field regeneration after placement
// - Integrates with cooldown system via TowerInventory
// ═════════════════════════════════════════════════════════════════════════════

public class TowerPlacementManager : MonoBehaviour
{
    public static TowerPlacementManager Instance { get; private set; }

    public bool IsPlacing { get; private set; }

    [Header("Ghost Materials")]
    [SerializeField] private Material m_validMaterial;
    [SerializeField] private Material m_invalidMaterial;
    
    [Header("Obstacle Settings")]
    [Tooltip("Shape of tower collision (for boid avoidance)")]
    [SerializeField] private ObstacleShape m_towerObstacleShape = ObstacleShape.Circle;
    
    [Tooltip("Collision radius/size for boid avoidance")]
    [SerializeField] private float m_towerCollisionRadius = 1f;

    private TowerConfigSO _pendingConfig;
    private GameObject    _ghostGO;
    private Renderer[]    _ghostRenderers;

    private readonly HashSet<Vector2Int> _occupiedCells = new();

    private EntityManager     _em;
    private EntityQuery       _gridQuery;
    private EntityQuery       _flowQuery;
    private EntityQuery       _registryQuery;
    private EntityQuery       _placementZoneQuery;
    private FlowFieldManager  _flowFieldManager;
    private Camera            _cam;
    private Plane             _groundPlane = new Plane(Vector3.up, Vector3.zero);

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
        _placementZoneQuery = _em.CreateEntityQuery(typeof(PlacementZoneData));
        _cam            = Camera.main;
        
        //  Cache FlowFieldManager reference
        _flowFieldManager = FindObjectOfType<FlowFieldManager>();
        if (_flowFieldManager == null)
            Debug.LogWarning("[TowerPlacement] FlowFieldManager not found - flow field won't update!");

        InputManager.Instance.PlaceConfirm.performed += OnPlaceConfirm;
        InputManager.Instance.Cancel.performed       += OnCancel;
    }

    private void OnDestroy()
    {
        if (InputManager.Instance == null) return;
        InputManager.Instance.PlaceConfirm.performed -= OnPlaceConfirm;
        InputManager.Instance.Cancel.performed       -= OnCancel;
    }

    // ── Callbacks ─────────────────────────────────────────────────────────────

    private void OnPlaceConfirm(InputAction.CallbackContext context)
    {
        if (!IsPlacing) return;
        if (!TryPlace()) Cancel(); // invalid cell → auto-cancel
    }

    private void OnCancel(InputAction.CallbackContext context)
    {
        if (IsPlacing) Cancel();
    }

    // ── Per-frame ─────────────────────────────────────────────────────────────

    private void Update()
    {
        if (IsPlacing) UpdateGhost();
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
    
    /// <summary>
    /// Remove a cell from occupied set (used when selling towers)
    /// </summary>
    public void RemoveOccupiedCell(Vector2Int cell)
    {
        _occupiedCells.Remove(cell);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Ghost
    // ─────────────────────────────────────────────────────────────────────────

    private void UpdateGhost()
    {
        if (_ghostGO == null) return;
        if (!GetMouseCell(out Vector2Int cell, out Vector3 snapped)) return;

        _ghostGO.transform.position = snapped;
        bool     valid = IsValidPlacement(cell, snapped);
        Material mat   = valid ? m_validMaterial : m_invalidMaterial;
        if (mat != null)
            foreach (var r in _ghostRenderers) r.sharedMaterial = mat;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Placement
    // ─────────────────────────────────────────────────────────────────────────

    private bool TryPlace()
    {
        if (!GetMouseCell(out Vector2Int cell, out Vector3 snapped)) return false;
        if (!IsValidPlacement(cell, snapped)) return false;

        //  Check cooldown via TowerInventory
        if (TowerInventory.Instance != null && !TowerInventory.Instance.CanPlaceTower(_pendingConfig))
        {
            Debug.Log($"[TowerPlacement] Tower on cooldown!");
            return false;
        }

        Entity prefab = FindPrefabEntity(_pendingConfig.TowerTypeId);
        if (prefab == Entity.Null)
        {
            Debug.LogWarning($"[TowerPlacement] No baked prefab for TowerTypeId {_pendingConfig.TowerTypeId}");
            return false;
        }

        //  Instantiate tower
        Entity tower = _em.Instantiate(prefab);
        _em.SetComponentData(tower, LocalTransform.FromPosition(
            new float3(snapped.x, snapped.y, snapped.z)));
        _occupiedCells.Add(cell);
        
        //  Add ObstacleData so boids avoid this tower
        AddTowerObstacle(tower, snapped);
        
        //  Trigger cooldown
        if (TowerInventory.Instance != null)
            TowerInventory.Instance.OnTowerPlaced(_pendingConfig);
        
        //  Regenerate flow field
        UpdateFlowField();
        
        Cancel();
        return true;
    }

    private async void UpdateFlowField()
    {
        // wait 2 frames because fuck me that's why
        await Awaitable.NextFrameAsync();
        await Awaitable.NextFrameAsync();
        
        if (_flowFieldManager != null)
        {
            _flowFieldManager.UpdateFlowField();
            Debug.Log("[TowerPlacement] Flow field regenerated");
        }
        
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Validation
    // ─────────────────────────────────────────────────────────────────────────

    private bool IsValidPlacement(Vector2Int cell, Vector3 worldPos)
    {
        // 1. Check grid bounds
        if (!_gridQuery.HasSingleton<GridData>()) return false;
        GridData grid = _gridQuery.GetSingleton<GridData>();
        int2 gp = new int2(cell.x, cell.y);
        if (!GridHelper.IsInsideGrid(gp, grid.GridSize)) return false;

        // 2. Check if cell is already occupied
        if (_occupiedCells.Contains(cell)) return false;
        
        // 3. Check flow field cost (don't place on walls)
        if (_flowQuery.HasSingleton<FlowFieldData>())
        {
            FlowFieldData ff = _flowQuery.GetSingleton<FlowFieldData>();
            if (ff.Cost.TryGetValue(gp, out byte cost) && cost >= 255) return false;
        }
        
        // 4.  NEW: Check placement zone restrictions
        if (!IsInValidPlacementZone(worldPos, _pendingConfig))
        {
            return false;
        }

        return true;
    }
    
    /// <summary>
    /// Check if the tower can be placed at this world position based on placement zones
    /// </summary>
    private bool IsInValidPlacementZone(Vector3 worldPos, TowerConfigSO config)
    {
        // If no placement zones exist, allow placement anywhere (fallback behavior)
        if (_placementZoneQuery.IsEmpty) return true;
        
        float3 pos = new float3(worldPos.x, worldPos.y, worldPos.z);
        
        var zones = _placementZoneQuery.ToComponentDataArray<PlacementZoneData>(Allocator.Temp);
        var entities = _placementZoneQuery.ToEntityArray(Allocator.Temp);
        
        bool foundValidZone = false;
        
        for (int i = 0; i < zones.Length; i++)
        {
            PlacementZoneData zone = zones[i];
            
            // Check if position is inside this zone's bounds
            if (!IsInsideZone(pos, zone)) continue;
            
            // Check if tower type matches zone requirements
            if (!IsCompatibleWithZone(config, zone, entities[i]))
                continue;
            
            foundValidZone = true;
            break;
        }
        
        zones.Dispose();
        entities.Dispose();
        
        return foundValidZone;
    }
    
    private bool IsInsideZone(float3 pos, PlacementZoneData zone)
    {
        float3 min = zone.Center - zone.HalfExtents;
        float3 max = zone.Center + zone.HalfExtents;
        
        return pos.x >= min.x && pos.x <= max.x &&
               pos.z >= min.z && pos.z <= max.z;
    }
    
    private bool IsCompatibleWithZone(TowerConfigSO config, PlacementZoneData zone, Entity zoneEntity)
    {
        // Check PlacementType compatibility
        if (zone.PlacementType != PlacementType.All &&
            zone.PlacementType != config.PlacementType)
        {
            return false;
        }
        
        // Check specific tower ID restrictions (if any)
        if (_em.HasBuffer<AllowedTowerElement>(zoneEntity))
        {
            var allowedIds = _em.GetBuffer<AllowedTowerElement>(zoneEntity);
            if (allowedIds.Length > 0)
            {
                bool found = false;
                foreach (var elem in allowedIds)
                {
                    if (elem.TowerTypeId == config.TowerTypeId)
                    {
                        found = true;
                        break;
                    }
                }
                if (!found) return false;
            }
        }
        
        return true;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Obstacle Registration
    // ─────────────────────────────────────────────────────────────────────────
    
    /// <summary>
    ///  NEW: Add ObstacleData to tower so boids avoid it
    /// </summary>
    private void AddTowerObstacle(Entity tower, Vector3 worldPos)
    {
        ObstacleShapeType shape = m_towerObstacleShape == ObstacleShape.Circle
            ? ObstacleShapeType.Circle
            : ObstacleShapeType.Rectangle;
        
        float3 halfExtents = shape == ObstacleShapeType.Rectangle
            ? new float3(m_towerCollisionRadius, 0f, m_towerCollisionRadius)
            : float3.zero;
        
        _em.AddComponentData(tower, new ObstacleData
        {
            shape = shape,
            halfExtents = halfExtents,
            radius = m_towerCollisionRadius,
            bakedPosition = worldPos // Set runtime position
        });
        
        //  Also add a tag to identify runtime-placed obstacles
        _em.AddComponentData(tower, new RuntimeObstacleTag());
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
        cell    = new Vector2Int(gp.x, gp.y);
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

// ─────────────────────────────────────────────────────────────────────────────
// Tag component to identify runtime-placed obstacles
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Tag added to runtime-placed obstacles (towers) to differentiate them
/// from baked static obstacles. Used by SpatialHashSystem.
/// </summary>
public struct RuntimeObstacleTag : IComponentData { }

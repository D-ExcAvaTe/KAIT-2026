using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

// ═════════════════════════════════════════════════════════════════════════════
// PlacementZoneAuthoring
//
// Attach to GameObjects that define valid tower placement areas.
// Uses a Collider (BoxCollider or custom) to define the bounds.
//
// USAGE:
// - Create empty GameObject with BoxCollider
// - Add this component
// - Set PlacementType (Path, Cliff, All)
// - Set AllowedTowerTypes if needed
// ═════════════════════════════════════════════════════════════════════════════

public enum PlacementType
{
    All,        // Any tower can be placed here
    Grass,       // Only path-blocking towers (placed on walkable areas)
    Sand,      // Only cliff/elevated towers (placed off-path)
}

public class PlacementZoneAuthoring : MonoBehaviour
{
    [Header("Zone Configuration")]
    [Tooltip("What type of towers can be placed in this zone")]
    public PlacementType placementType = PlacementType.All;
    
    [Header("Specific Tower Restrictions")]
    [Tooltip("If empty, allows all towers matching the PlacementType. Otherwise, only these specific tower IDs.")]
    public int[] allowedTowerTypeIds;
    
    [Header("Visual")]
    [Tooltip("Show this zone in the editor")]
    public bool showGizmo = true;
    public Color gizmoColor = new Color(0.2f, 1f, 0.3f, 0.2f);
    
    private Collider _collider;
    
    private void OnValidate()
    {
        _collider = GetComponent<Collider>();
        if (_collider == null)
        {
            Debug.LogWarning($"[PlacementZone] {gameObject.name} needs a Collider component!");
        }
    }
    
    class Baker : Baker<PlacementZoneAuthoring>
    {
        public override void Bake(PlacementZoneAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.Renderable);
            
            Collider col = authoring.GetComponent<Collider>();
            if (col == null)
            {
                Debug.LogError($"[PlacementZone] {authoring.gameObject.name} has no collider!");
                return;
            }
            
            // Get bounds from collider
            Bounds bounds = col.bounds;
            
            AddComponent(entity, new PlacementZoneData
            {
                PlacementType = authoring.placementType,
                Center = bounds.center,
                HalfExtents = bounds.extents,
            });
            
            // Add allowed tower IDs as buffer
            if (authoring.allowedTowerTypeIds != null && authoring.allowedTowerTypeIds.Length > 0)
            {
                var buffer = AddBuffer<AllowedTowerElement>(entity);
                foreach (int id in authoring.allowedTowerTypeIds)
                {
                    buffer.Add(new AllowedTowerElement { TowerTypeId = id });
                }
            }
        }
    }
    
#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (!showGizmo) return;
        
        _collider = GetComponent<Collider>();
        if (_collider == null) return;
        
        Gizmos.color = gizmoColor;
        Gizmos.DrawCube(_collider.bounds.center, _collider.bounds.size);
        
        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
        Gizmos.DrawWireCube(_collider.bounds.center, _collider.bounds.size);
        
        // Draw label
        UnityEditor.Handles.Label(
            _collider.bounds.center + Vector3.up * _collider.bounds.extents.y,
            $"{placementType} Zone",
            new GUIStyle() { normal = new GUIStyleState() { textColor = Color.white } }
        );
    }
#endif
}

// ─────────────────────────────────────────────────────────────────────────────
// ECS Data
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Defines a placement zone where towers can be placed.
/// Each zone has a type and optional list of allowed tower IDs.
/// </summary>
public struct PlacementZoneData : IComponentData
{
    public PlacementType PlacementType;
    public float3 Center;
    public float3 HalfExtents;
}

/// <summary>
/// Optional: list of specific tower IDs allowed in this zone.
/// If buffer is empty, all towers matching PlacementType are allowed.
/// </summary>
public struct AllowedTowerElement : IBufferElementData
{
    public int TowerTypeId;
}

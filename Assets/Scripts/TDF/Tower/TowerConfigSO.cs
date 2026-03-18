using UnityEngine;

// ═════════════════════════════════════════════════════════════════════════════
// TowerConfigSO - Tower Configuration ScriptableObject
//
// Defines all properties for a tower type.
// Used both for:
// - Baking tower prefabs (TowerAuthoring reads this)
// - Runtime tower placement UI (TowerInventory references these)
// - Prefab registry (TowerPrefabRegistryAuthoring bakes this)
// ═════════════════════════════════════════════════════════════════════════════

[CreateAssetMenu(fileName = "TowerConfig", menuName = "TDF/TowerConfig")]
public class TowerConfigSO : ScriptableObject
{
    [Header("Identity")]
    [Tooltip("Unique ID for this tower type (must match registry)")]
    public int TowerTypeId;
    
    [Tooltip("Display name shown in UI")]
    public string TowerName = "Basic Tower";
    
    [Header("Placement")]
    [Tooltip("Where this tower can be placed")]
    public PlacementType PlacementType = PlacementType.All;
    
    [Tooltip("Build cost in money (0 = free for testing)")]
    public int BuildCost = 50;
    
    [Tooltip("Cooldown in seconds before this tower type can be placed again")]
    public float PlacementCooldown = 2f;
    
    [Header("Prefabs")]
    [Tooltip("The tower prefab that lives in SubScene with TowerAuthoring on it")]
    public GameObject TowerPrefab;
    
    [Tooltip("Ghost preview GO shown during drag-and-drop placement (plain mesh, no ECS)")]
    public GameObject PreviewPrefab;
    
    [Tooltip("The projectile prefab this tower shoots (must have ProjectileAuthoring)")]
    public GameObject ProjectilePrefab;
    
    [Header("Visual")]
    [Tooltip("Sprite shown in tower selection UI")]
    public Sprite UISprite;
    
    [Header("Combat Stats")]
    [Tooltip("How far this tower can attack")]
    public float AttackRange = 8f;
    
    [Tooltip("Time between attacks in seconds")]
    public float AttackInterval = 1f;
    
    [Tooltip("Speed of fired projectiles")]
    public float ProjectileSpeed = 15f;
    
    [Tooltip("Damage dealt per projectile")]
    public int Damage = 1;
    
    [Tooltip("AOE explosion radius (0 = single target)")]
    public float AOERadius = 0f;
    
    [Header("Tower Description")]
    [TextArea(3, 5)]
    public string Description = "A basic defensive tower.";
}
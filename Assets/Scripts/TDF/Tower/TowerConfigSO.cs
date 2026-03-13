using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// TowerConfigSO — one asset per tower type
//
// The ECS TowerAuthoring component reads from this SO at bake time,
// copying all stats into TowerData on the entity.
//
// Add new fields here freely — TowerAuthoring.Baker and TowerData
// are the only things that need updating when you add a stat.
// ─────────────────────────────────────────────────────────────────────────────
[CreateAssetMenu(fileName = "TowerConfig", menuName = "TDF/TowerConfig")]
public class TowerConfigSO : ScriptableObject
{
    [Header("Identity")]
    [Tooltip("Used to match this config to its baked entity in the registry")]
    public int TowerTypeId;

    [Header("Targeting")]
    [Tooltip("World-unit radius around the tower that is scanned for enemies")]
    public float AttackRange = 8f;

    [Header("Firing")]
    [Tooltip("Seconds between each shot")]
    public float AttackInterval = 1.5f;
    public float ProjectileSpeed = 12f;

    [Header("Damage")]
    [Tooltip("Damage dealt per projectile hit")]
    public int Damage = 1;
    [Tooltip("Splash radius in world units. 0 = single target only")]
    public float AOERadius = 0f;

    [Header("Prefabs")]
    [Tooltip("The tower prefab that lives in SubScene with TowerAuthoring on it")]
    public GameObject TowerPrefab;
    [Tooltip("Ghost preview GO shown during drag-and-drop placement (plain mesh, no ECS)")]
    public GameObject PreviewPrefab;
}

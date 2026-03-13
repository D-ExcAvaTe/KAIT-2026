using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// ProjectileAuthoring
// Attach to the projectile prefab.
// Most fields are populated at runtime by TowerTargetingSystem when spawning.
// ─────────────────────────────────────────────────────────────────────────────
public class ProjectileAuthoring : MonoBehaviour
{
    [Tooltip("Fallback speed if not overridden at spawn time")]
    public float Speed  = 12f;
    [Tooltip("World-unit radius for hit detection")]
    public float HitRadius = 0.4f;

    class Baker : Baker<ProjectileAuthoring>
    {
        public override void Bake(ProjectileAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(entity, new ProjectileData
            {
                Speed     = authoring.Speed,
                HitRadius = authoring.HitRadius,
                // Runtime fields are zeroed/null — filled by TowerTargetingSystem
            });
        }
    }
}

/// <summary>
/// Data on each in-flight projectile.
/// Written by TowerTargetingSystem at spawn time.
/// Read + updated every frame by ProjectileSystem.
/// </summary>
public struct ProjectileData : IComponentData
{
    public float  Speed;
    public float  HitRadius;
    public int    Damage;
    public float  AOERadius;    // 0 = single target

    // Who fired this projectile — used to avoid tower-self-harm in AOE (future)
    public Entity SourceTower;

    // Homing target — tracked each frame until hit or target dies
    public Entity  TargetEntity;
    public float3  LastKnownTargetPos; // fallback when target is destroyed mid-flight
}

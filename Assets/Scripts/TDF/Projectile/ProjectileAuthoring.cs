using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

// ═════════════════════════════════════════════════════════════════════════════
// ProjectileAuthoring - WITH PARTICLE SYSTEM VFX SUPPORT
//
// Stores VFX INDEX instead of entity reference
// VFX is spawned as GameObject (ParticleSystem) at runtime via VFXSpawner
// ═════════════════════════════════════════════════════════════════════════════

public class ProjectileAuthoring : MonoBehaviour
{
    
    [Header("Fallback Values (overridden by tower)")]
    [Tooltip("Default speed if not set by tower")]
    public float DefaultSpeed = 12f;
    
    [Tooltip("Default hit detection radius")]
    public float DefaultHitRadius = 0.4f;
    

    class Baker : Baker<ProjectileAuthoring>
    {
        public override void Bake(ProjectileAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.Dynamic);
            
            AddComponent(entity, new ProjectileData
            {
                Speed        = authoring.DefaultSpeed,
                HitRadius    = authoring.DefaultHitRadius,
            });
        }
    }
}

/// <summary>
/// Data on each in-flight projectile.
/// </summary>
public struct ProjectileData : IComponentData
{
    public float  Speed;
    public float  HitRadius;
    public int    Damage;
    public float  AOERadius;
    
    public int HitVFXIndex;

    public Entity SourceTower;
    public Entity TargetEntity;
    public float3 LastKnownTargetPos;
}
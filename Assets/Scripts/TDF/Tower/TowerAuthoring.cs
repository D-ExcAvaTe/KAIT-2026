using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class TowerAuthoring : MonoBehaviour
{
    public TowerConfigSO Config;

    [Header("Projectile Spawn Point")]
    [Tooltip("Drag a child Transform here (e.g. 'FirePoint') to set the exact world position " +
             "where projectiles are spawned. Leave empty to use SpawnOffset instead.")]
    public Transform FirePoint;

    [Tooltip("Used only when FirePoint is null. Local-space offset from the tower's center " +
             "where projectiles spawn. (0,1,0) = 1 unit above the pivot, etc.)")]
    public Vector3 SpawnOffset = new Vector3(0f, 1f, 0f);

    
    [SerializeField] private int m_hitVFXIndex = -1;
    class Baker : Baker<TowerAuthoring>
    {
        public override void Bake(TowerAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.Dynamic);

            // Prefer the dragged-in Transform, fall back to the plain offset
            float3 spawnOffset = authoring.FirePoint != null
                ? (float3)authoring.FirePoint.localPosition
                : (float3)authoring.SpawnOffset;
            
            Entity projectilePrefab = Entity.Null;
            if (authoring.Config.ProjectilePrefab != null)
            {
                projectilePrefab = GetEntity(authoring.Config.ProjectilePrefab, TransformUsageFlags.Dynamic);
            }
            
            AddComponent(entity, new TowerData
            {
                TowerTypeId      = authoring.Config.TowerTypeId,
                AttackRange      = authoring.Config.AttackRange,
                AttackInterval   = authoring.Config.AttackInterval,
                ProjectileSpeed  = authoring.Config.ProjectileSpeed,
                Damage           = authoring.Config.Damage,
                AOERadius        = authoring.Config.AOERadius,
                SpawnOffset      = spawnOffset,
                ProjectilePrefab = projectilePrefab,
                AttackTimer      = 0f,
                TargetEntity     = Entity.Null,
                HitVFXIndex      = authoring.m_hitVFXIndex,
                ShouldRemove     = false,
                ShouldUpgrade    = false
            });
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (Config == null) return;
        UnityEditor.Handles.color = new Color(0.2f, 1f, 0.3f, 0.25f);
        UnityEditor.Handles.DrawWireDisc(transform.position, Vector3.up, Config.AttackRange);

        // Show fire point
        Vector3 firePos = FirePoint != null
            ? FirePoint.position
            : transform.position + SpawnOffset;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(firePos, 0.15f);
    }
#endif
}

public struct TowerData : IComponentData
{
    public int   TowerTypeId;
    public float AttackRange;
    public float AttackInterval;
    public float ProjectileSpeed;
    public int   Damage;
    public float AOERadius;
    public float3 SpawnOffset;
    public Entity ProjectilePrefab;

    public float  AttackTimer;
    public Entity TargetEntity;
    
    public int HitVFXIndex;
    public bool ShouldUpgrade;
    public bool ShouldRemove;
}


public struct TowerPrefabElement : IBufferElementData
{
    public int    TowerTypeId;
    public Entity PrefabEntity;
}
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// TowerAuthoring
// Attach to each tower prefab. Bakes TowerConfigSO stats into TowerData.
// ─────────────────────────────────────────────────────────────────────────────
public class TowerAuthoring : MonoBehaviour
{
    public TowerConfigSO Config;

    class Baker : Baker<TowerAuthoring>
    {
        public override void Bake(TowerAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(entity, new TowerData
            {
                TowerTypeId     = authoring.Config.TowerTypeId,
                AttackRange     = authoring.Config.AttackRange,
                AttackInterval  = authoring.Config.AttackInterval,
                ProjectileSpeed = authoring.Config.ProjectileSpeed,
                Damage          = authoring.Config.Damage,
                AOERadius       = authoring.Config.AOERadius,
                // Runtime fields start at defaults
                AttackTimer     = 0f,
                TargetEntity    = Entity.Null,
            });
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (Config == null) return;
        UnityEditor.Handles.color = new Color(0.2f, 1f, 0.3f, 0.25f);
        UnityEditor.Handles.DrawWireDisc(transform.position, Vector3.up, Config.AttackRange);
    }
#endif
}

// ─────────────────────────────────────────────────────────────────────────────
// TowerData — all tower stats + runtime state on a single component.
// Kept flat (no nesting) so Burst can read it without indirection.
// ─────────────────────────────────────────────────────────────────────────────
public struct TowerData : IComponentData
{
    // ── Identity ─────────────────────────────────────────────────────────
    public int TowerTypeId;

    // ── Stats (set at bake time, can be tuned at runtime via editor) ──────
    public float AttackRange;
    public float AttackInterval;
    public float ProjectileSpeed;
    public int   Damage;
    public float AOERadius;         // 0 = single target

    // ── Runtime state (written every frame by TowerTargetingSystem) ───────
    public float  AttackTimer;      // counts down to 0, then fires
    public Entity TargetEntity;     // entity.Null = no target this frame
}


/// <summary>One entry per tower type. Stored as a buffer on the registry entity.</summary>
public struct TowerPrefabElement : IBufferElementData
{
    public int    TowerTypeId;
    public Entity PrefabEntity;
}

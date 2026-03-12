using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// BaseAuthoring
// Attach to your base GO inside the SubScene.
// Bakes position at build time (base is static — no LocalTransform needed at runtime).
// BaseHitSystem reads BaseData.Position every frame in a hot loop,
// so baking it avoids a per-frame component lookup.
// ─────────────────────────────────────────────────────────────────────────────
public class BaseAuthoring : MonoBehaviour
{
    [Tooltip("Starting and maximum HP of the player base")]
    public int MaxHP = 20;

    [Tooltip("Distance from base center at which a boid is counted as a hit")]
    public float HitRadius = 2f;

    class Baker : Baker<BaseAuthoring>
    {
        public override void Bake(BaseAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.Renderable);
            AddComponent(entity, new BaseData
            {
                HP        = authoring.MaxHP,
                MaxHP     = authoring.MaxHP,
                Position  = authoring.transform.position,
                HitRadius = authoring.HitRadius,
            });
        }
    }

#if UNITY_EDITOR
    // Editor-only gizmo so you can see the hit radius in the scene view
    private void OnDrawGizmosSelected()
    {
        UnityEditor.Handles.color = new Color(1f, 0.3f, 0.3f, 0.4f);
        UnityEditor.Handles.DrawSolidDisc(transform.position, Vector3.up, HitRadius);
        UnityEditor.Handles.color = Color.red;
        UnityEditor.Handles.DrawWireDisc(transform.position, Vector3.up, HitRadius);
    }
#endif
}

/// <summary>
/// Singleton that represents the player's base.
/// HP is written by BaseHitSystem. Position is static (baked).
/// </summary>
public struct BaseData : IComponentData
{
    public int    HP;
    public int    MaxHP;
    public float3 Position;
    public float  HitRadius;
}

using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// SpawnPointAuthoring
// Place on any empty GO inside the SubScene to mark a valid enemy spawn location.
// WaveSpawnerSystem picks one at random per spawn event.
// ─────────────────────────────────────────────────────────────────────────────
public class SpawnPointAuthoring : MonoBehaviour
{
    class Baker : Baker<SpawnPointAuthoring>
    {
        public override void Bake(SpawnPointAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.None);
            AddComponent(entity, new SpawnPoint
            {
                Position = authoring.transform.position,
            });
        }
    }
}

/// <summary>Static world-space spawn position, baked at SubScene build time.</summary>
public struct SpawnPoint : IComponentData
{
    public float3 Position;
}

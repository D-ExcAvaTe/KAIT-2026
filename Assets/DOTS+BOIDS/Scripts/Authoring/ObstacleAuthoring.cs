using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class ObstacleAuthoring : MonoBehaviour
{
    [Tooltip("Leave at zero to auto-read from the GameObject's scale. " +
             "Set manually only if you want collision size to differ from the visual.")]
    public Vector3 customHalfExtents = Vector3.zero;

    public class Baker : Baker<ObstacleAuthoring>
    {
        public override void Bake(ObstacleAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.Dynamic);

            // Auto-bake from GameObject scale so the visual cube IS the collision box.
            // halfExtents = half the full size in each axis (same as Unity's BoxCollider).
            // e.g. a cube scaled (4, 2, 1) → halfExtents = (2, 1, 0.5)
            // Just scale your wall cube in the editor — no manual setup needed.
            float3 halfExtents = math.lengthsq((float3)(Vector3)authoring.customHalfExtents) > 0f
                ? (float3)(Vector3)authoring.customHalfExtents
                : (float3)authoring.transform.localScale * 0.5f;

            AddComponent(entity, new ObstacleData
            {
                halfExtents = halfExtents
            });
        }
    }
}

public struct ObstacleData : IComponentData
{
    // Half-size of the obstacle box in world units (auto-baked from GameObject scale).
    // X and Z are used for boid collision. Y is stored but ignored (boids move on XZ plane).
    public float3 halfExtents;
}
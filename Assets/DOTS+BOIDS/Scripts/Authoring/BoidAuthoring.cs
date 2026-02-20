using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class BoidAuthoring : MonoBehaviour
{
    public BoidSettings settings;

    public class Baker : Baker<BoidAuthoring>
    {
        public override void Bake(BoidAuthoring authoring)
        {
            if (authoring.settings == null)
            {
                Debug.LogError("BoidSettings missing!");
                return;
            }

            Entity entity = GetEntity(TransformUsageFlags.Dynamic);

            AddComponent(entity, new BoidData
            {
                moveSpeed = authoring.settings.moveSpeed,
                rotationSpeed = authoring.settings.rotationSpeed,

                // Start moving forward in local Z
                velocity = new float3(0, 0, authoring.settings.moveSpeed),

                perceptionRadius = authoring.settings.perceptionRadius,
                separationWeight = authoring.settings.separationWeight
            });
        }
    }
}

public struct BoidData : IComponentData
{
    public float moveSpeed;
    public float rotationSpeed;
    public float3 velocity;

    public float perceptionRadius;
    public float separationWeight;
}

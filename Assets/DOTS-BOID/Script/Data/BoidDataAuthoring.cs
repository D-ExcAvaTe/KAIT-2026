using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public struct BoidData : IComponentData
{
    public float minSpeed;
    public float maxSpeed;
    public float maxTurnSpeed;
    public float sizeRadius;
    public float alignmentWeight;
    public float cohesionWeight;
    public float separationWeight;
}

public class BoidDataAuthoring : MonoBehaviour
{
    public float minSpeed = 5;
    public float maxSpeed = 10;
    public float maxTurnSpeed = 5;
    public float sizeRadius = 2;
    public float alignmentWeight = 1;
    public float cohesionWeight = 1;
    public float separationWeight = 1;

    class Baker : Baker<BoidDataAuthoring>
    {
        public override void Bake(BoidDataAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(entity, new BoidData
            {
                minSpeed = authoring.minSpeed,
                maxSpeed = authoring.maxSpeed,
                maxTurnSpeed = authoring.maxTurnSpeed,
                sizeRadius = authoring.sizeRadius,
                alignmentWeight = authoring.alignmentWeight,
                cohesionWeight = authoring.cohesionWeight,
                separationWeight = authoring.separationWeight
            });
        }
    }
}
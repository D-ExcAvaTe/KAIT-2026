using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public struct accelerationObstacles : IComponentData
{
    public float3 acceleration;
}

public class accelerationObstaclesAuthoring : MonoBehaviour
{
    class Baker : Baker<accelerationObstaclesAuthoring>
    {
        public override void Bake(accelerationObstaclesAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(entity, new accelerationObstacles { acceleration = float3.zero });
        }
    }
}
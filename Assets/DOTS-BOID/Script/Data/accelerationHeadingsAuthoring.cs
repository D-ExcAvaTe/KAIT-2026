using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public struct accelerationHeadings : IComponentData
{
    public float3 acceleration;
}

public class accelerationHeadingsAuthoring : MonoBehaviour
{
    class Baker : Baker<accelerationHeadingsAuthoring>
    {
        public override void Bake(accelerationHeadingsAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(entity, new accelerationHeadings { acceleration = float3.zero });
        }
    }
}
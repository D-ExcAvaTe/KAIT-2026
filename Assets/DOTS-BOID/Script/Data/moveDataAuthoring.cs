using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public struct moveData : IComponentData
{
    public float3 velocity;
}

// เพิ่มส่วนนี้แทน [GenerateAuthoringComponent]
public class moveDataAuthoring : MonoBehaviour
{
    public float3 velocity;

    class Baker : Baker<moveDataAuthoring>
    {
        public override void Bake(moveDataAuthoring authoring)
        {
            var entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(entity, new moveData
            {
                velocity = authoring.velocity
            });
        }
    }
}
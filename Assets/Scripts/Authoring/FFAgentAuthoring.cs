using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class FFAgentAuthoring : MonoBehaviour
{
    public float Speed;
    public float SteeringForce;

    class PathfindingAgentBaker : Baker<FFAgentAuthoring>
    {
        public override void Bake(FFAgentAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(entity, new FFAgent()
            {
                Speed = authoring.Speed,
                SteeringForce = authoring.SteeringForce
            });
        }
    }
}

public struct FFAgent : IComponentData
{
    public bool IsAligned;
    public float Speed;
    public float SteeringForce;
    public int2 CurrentGridPosition;
    public float3 Velocity;
}


using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class AStarAgentAuthoring : MonoBehaviour
{
    public float Speed;
    public float SteeringForce;

    class Baker : Baker<AStarAgentAuthoring>
    {
        public override void Bake(AStarAgentAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(entity, new AStarAgent()
            {
                Speed = authoring.Speed,
                SteeringForce = authoring.SteeringForce,
            });
            AddBuffer<Waypoint>(entity);
        }
    }
}

public struct AStarAgent : IComponentData
{
    public float3 Destination;
    public float3 Velocity;
    public float Speed;
    public float SteeringForce;
    public int CurrWaypointIndex;
    public bool IsArrived;
    public bool HasPath;
}

public struct Waypoint : IBufferElementData
{
    public float3 Position;
}

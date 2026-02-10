using Authoring;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

class DotsNavAgentAuthoring : MonoBehaviour
{
    // Movement
    public float MaxSpeed;
    public float StoppingDistance;

    // Navmesh querying
    public float NavmeshCheckDistance;
    
    class DotsNavAgentBaker : Baker<DotsNavAgentAuthoring>
    {
        public override void Bake(DotsNavAgentAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(entity, new DotsNavAgent()
            {
                MaxSpeed = authoring.MaxSpeed,
                StoppingDistance = authoring.StoppingDistance,
                NavmeshCheckDistance = authoring.NavmeshCheckDistance,
            });
            AddBuffer<WaypointData>(entity);
        }
    }
}


public struct DotsNavAgent : IComponentData
{
    // Movement
    public float3 Velocity;
    public float MaxSpeed;
    public float Acceleration;
    public float StoppingDistance;

    // Target and navigation
    public float3 TargetPosition;
    public bool HasTarget;

    // Navmesh querying
    public float NavmeshCheckDistance;
    public float LastQueryTime;
    public float QueryInterval;
    public float3 LastValidPosition;
    public bool IsOnNavmesh;
}

public struct WaypointData : IBufferElementData
{
    public float3 Position;
}
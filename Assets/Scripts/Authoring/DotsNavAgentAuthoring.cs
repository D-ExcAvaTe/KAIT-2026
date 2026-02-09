using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

class DotsNavAgentAuthoring : MonoBehaviour
{
    // Movement
    public float MaxSpeed;
    public float StoppingDistance;
    
    [HideInInspector] public float3 Velocity;
    [HideInInspector] public float Acceleration;

    // Target and navigation
    [HideInInspector] public float3 TargetPosition;
    [HideInInspector] public bool HasTarget;

    // Navmesh querying
    public float NavmeshCheckDistance;
    [HideInInspector] public float LastQueryTime;
    [HideInInspector] public float QueryInterval;
    [HideInInspector] public float3 LastValidPosition;
    [HideInInspector] public bool IsOnNavmesh;
    
    class DotsNavAgentBaker : Baker<DotsNavAgentAuthoring>
    {
        public override void Bake(DotsNavAgentAuthoring authoring)
        {
            Entity entity = GetEntity();
            AddComponent(entity, new DotsNavAgent()
            {
                MaxSpeed = authoring.MaxSpeed,
                StoppingDistance = authoring.StoppingDistance,
                NavmeshCheckDistance = authoring.NavmeshCheckDistance,
            });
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
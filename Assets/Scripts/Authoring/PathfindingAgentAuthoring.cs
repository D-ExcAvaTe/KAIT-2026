using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class PathfindingAgentAuthoring : MonoBehaviour
{
    public bool UseFlowField;
    public float Speed;
    public float SteeringForce;
    [HideInInspector] public bool IsActive;
    [HideInInspector] public bool IsArrived;
    [HideInInspector] public float3 TargetPosition;

    class PathfindingAgentBaker : Baker<PathfindingAgentAuthoring>
    {
        public override void Bake(PathfindingAgentAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(entity, new PathfindingAgent()
            {
                UseFlowField = authoring.UseFlowField,
                Speed = authoring.Speed,
                IsActive = authoring.IsActive,
                IsArrived = authoring.IsArrived,
                TargetPosition = authoring.TargetPosition,
                SteeringForce = authoring.SteeringForce
            });
        }
    }
}

public struct PathfindingAgent : IComponentData
{
    public int id;
    public bool UseFlowField;
    public bool IsActive;
    public bool IsAligned;
    public bool IsArrived;
    public float Speed;
    public float SteeringForce;
    public int2 CurrentGridPosition;
    public float3 TargetPosition;
    public float3 Velocity;
    public int CurrentWaypointIndex;
}


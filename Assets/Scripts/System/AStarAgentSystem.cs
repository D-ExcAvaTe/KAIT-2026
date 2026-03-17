using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

[BurstCompile]
partial struct AStarAgentSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GridData>();
        state.RequireForUpdate<TargetData>();
        state.RequireForUpdate<BeginSimulationEntityCommandBufferSystem.Singleton>();
    }
    
    public void OnUpdate(ref SystemState state)
    {
        TargetData target = SystemAPI.GetSingleton<TargetData>();
        EntityManager em = state.EntityManager;
        EntityCommandBuffer ecb = SystemAPI.GetSingleton<BeginSimulationEntityCommandBufferSystem.Singleton>()
            .CreateCommandBuffer(state.WorldUnmanaged);
        
        foreach (var (agent, transform, physics, entity) in 
                 SystemAPI.Query<RefRW<AStarAgent>, RefRW<LocalTransform>, RefRW<PhysicsVelocity>>().WithEntityAccess())
        {
            DynamicBuffer<Waypoint> waypoints = em.GetBuffer<Waypoint>(entity); 
            if (!waypoints.IsCreated || !agent.ValueRO.Destination.Equals(target.Position))
            {
                InitializeAgent(agent, ref waypoints, transform, target);
            }
            
            if (agent.ValueRO.IsArrived || !agent.ValueRO.HasPath)
            {
                ecb.DestroyEntity(entity);
                continue;
            }

            float3 currWaypoint = waypoints[agent.ValueRO.CurrWaypointIndex].Position;

            if (math.lengthsq(transform.ValueRO.Position - currWaypoint) > 0.1f)
                MoveTowardsCurrDest(agent, waypoints, transform, physics, SystemAPI.Time.DeltaTime);
            else
            {
                if (agent.ValueRW.CurrWaypointIndex < waypoints.Length - 1)
                    agent.ValueRW.CurrWaypointIndex++;
                else agent.ValueRW.IsArrived = true;
            }
        }
    }

    [BurstCompile]
    private void InitializeAgent(
        RefRW<AStarAgent> agent, ref DynamicBuffer<Waypoint> waypoints, RefRW<LocalTransform> transform, TargetData target)
    {
        agent.ValueRW.Destination = target.Position;

        waypoints.Clear();
        
        NavMeshHit start, end;
        NavMesh.SamplePosition(transform.ValueRO.Position, out start, 20f, NavMesh.AllAreas);
        NavMesh.SamplePosition(target.Position, out end, 20f, NavMesh.AllAreas);
        
        NavMeshPath path = new NavMeshPath();
        if (NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path))
        {
            foreach (var waypoint in path.corners)
            {
                waypoints.Add(new Waypoint { Position = waypoint });
            }

            agent.ValueRW.CurrWaypointIndex = 0;
            agent.ValueRW.HasPath = true;
        }
        else
        {
            agent.ValueRW.HasPath = false;
            Debug.LogWarning($"Unable to find path to {agent.ValueRO.Destination}");
        }
    }

    [BurstCompile]
    private void MoveTowardsCurrDest(
        RefRW<AStarAgent> agent, DynamicBuffer<Waypoint> waypoints, RefRW<LocalTransform> transform, RefRW<PhysicsVelocity> physics, float deltaTime)
    {
        float3 currWaypoint = waypoints[agent.ValueRO.CurrWaypointIndex].Position;
        float3 desired = math.normalize(currWaypoint - transform.ValueRO.Position) * agent.ValueRO.Speed;
        float3 steer = desired - agent.ValueRO.Velocity;
        float3 acceleration = agent.ValueRO.Velocity + steer * agent.ValueRO.SteeringForce;
        agent.ValueRW.Velocity = acceleration * deltaTime;
        
        physics.ValueRW.Linear = agent.ValueRW.Velocity;
    }
}
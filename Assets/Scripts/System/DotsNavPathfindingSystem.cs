using Authoring;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.AI;

[BurstCompile]
partial struct DotsNavPathfindingSystem : ISystem
{
    public void OnUpdate(ref SystemState state)
    {
        foreach (var (agent, localTransform, pathfinder, entity) in 
                 SystemAPI.Query<RefRW<DotsNavAgent>, RefRO<LocalTransform>, EnabledRefRW<Pathfinder>>().WithEntityAccess())
        {
            DotsNavAgent agentRead = agent.ValueRO;
            DotsNavAgent agentWrite = agent.ValueRW;
            
            bool isTargetOnNavMesh = NavMesh.SamplePosition(
                agentRead.TargetPosition,
                out NavMeshHit hit,
                agentRead.NavmeshCheckDistance,
                NavMesh.AllAreas
                );

            if (isTargetOnNavMesh == false)
            {
                agentWrite.HasTarget = false;
            }
            else
            {
                agentWrite.HasTarget = true;

                DynamicBuffer<WaypointData> waypoints = SystemAPI.GetBuffer<WaypointData>(entity);
                FindPath(localTransform.ValueRO.Position, agentRead.TargetPosition, ref waypoints);
            }

            pathfinder.ValueRW = false;
        }
    }

    private void FindPath(float3 from, float3 to, ref DynamicBuffer<WaypointData> waypoints)
    {
        NavMeshPath navMeshPath = new NavMeshPath();
        
        if (NavMesh.CalculatePath(from, to, NavMesh.AllAreas, navMeshPath))
        {
            waypoints.Clear();
            foreach (var waypoint in navMeshPath.corners)
            {
                waypoints.Add(new WaypointData() { Position = waypoint });
            }
        }
        else
        {
            // Debug.LogError($"NavMesh Error: {navMeshPath.corners.Length}");
        }
    }
}

public partial struct PathfindJob : IJobEntity
{
    void Execute()
    {
        
    }
}
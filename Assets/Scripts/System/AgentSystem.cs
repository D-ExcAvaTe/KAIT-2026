using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.AI;
using IJobEntity = Unity.Entities.IJobEntity;

[BurstCompile]
partial struct AgentSystem : ISystem
{
    NativeParallelHashMap<int, NativeArray<float3>> m_waypoints;
    
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GridData>();
        state.RequireForUpdate<FlowFieldData>();
        state.RequireForUpdate<BeginSimulationEntityCommandBufferSystem.Singleton>();
        // state.RequireForUpdate<BenchmarkConfig>();
    }

    public void OnUpdate(ref SystemState state)
    {
        GridData data = SystemAPI.GetSingleton<GridData>();
        FlowFieldData flowField = SystemAPI.GetSingleton<FlowFieldData>();
        // BenchmarkConfig config = SystemAPI.GetSingleton<BenchmarkConfig>();

        var ecb = SystemAPI.GetSingleton<BeginSimulationEntityCommandBufferSystem.Singleton>()
            .CreateCommandBuffer(state.WorldUnmanaged);

        var moveAgentFF = new MoveAgentFFJob()
        {
            GridData = data,
            FlowField = flowField,
            DeltaTime = Time.deltaTime,
            Ecb = ecb.AsParallelWriter()
        }.ScheduleParallel(state.Dependency);
        
        moveAgentFF.Complete();

        // if (!m_waypoints.IsCreated)
        // {
        //     float3 worldTarget = GridHelper.GridToWorld(config.TargetPosition, data);
        //     m_waypoints = new NativeParallelHashMap<int, NativeArray<float3>>(5100, Allocator.Persistent);
        //     foreach ((RefRO<PathfindingAgent> agent, RefRO<LocalTransform> transform) in SystemAPI.Query<RefRO<PathfindingAgent>, RefRO<LocalTransform>>())
        //     {
        //         NavMeshPath path = new NavMeshPath();
        //         if (NavMesh.CalculatePath(transform.ValueRO.Position, worldTarget, NavMesh.AllAreas, path))
        //         {
        //             NativeArray<float3> positions = new NativeArray<float3>(path.corners.Length, Allocator.Persistent);
        //             for(int i = 0; i < path.corners.Length; i++)
        //             {
        //                 positions[i] = path.corners[i];
        //             }
        //             
        //             m_waypoints[agent.ValueRO.id] = positions;
        //         }
        //     }
        // }

        // new MoveAgentAStarJob()
        // {
        //     DeltaTime = Time.deltaTime,
        //     Waypoints = m_waypoints
        // }.ScheduleParallel();
    }

    public void OnDestroy(ref SystemState state)
    {
        if (m_waypoints.IsCreated)
        {
            foreach (var kvp in m_waypoints)
            {
                kvp.Value.Dispose();
            }
            m_waypoints.Dispose();
        }
    }
}

[BurstCompile]
public partial struct MoveAgentAStarJob : IJobEntity
{
    [ReadOnly] public NativeParallelHashMap<int, NativeArray<float3>> Waypoints;
    [ReadOnly] public float DeltaTime;

    public void Execute(ref LocalTransform transform, ref PathfindingAgent agent)
    {
        if (agent.UseFlowField) return;
        if (agent.IsArrived) return;

        float3 currTarget = Waypoints[agent.id][agent.CurrentWaypointIndex];
        float dist = math.distancesq(currTarget, transform.Position);
        if (dist <= 1f)
        {
            if (currTarget.Equals(agent.TargetPosition))
            {
                agent.IsArrived = true;
                return;
            }
            
            agent.CurrentWaypointIndex++;
        }
        
        float3 dir = math.normalize(currTarget - transform.Position);
        transform.Position += dir * agent.Speed * DeltaTime;
    }
}

[BurstCompile]
public partial struct MoveAgentFFJob : IJobEntity
{
    [ReadOnly] public GridData GridData;
    [ReadOnly] public FlowFieldData FlowField;
    [ReadOnly] public float DeltaTime;
    
    public EntityCommandBuffer.ParallelWriter Ecb;
    
    public void Execute(
        Entity entity, [ChunkIndexInQuery] int chunkIndex, ref PhysicsVelocity velocity, ref LocalTransform transform, ref PathfindingAgent agent)
    {
        if (agent.IsArrived) return;
        if (GridHelper.TryWorldToGrid(transform.Position, GridData, out int2 gridPos))
        {
            if (!GridHelper.IsInsideGrid(gridPos, GridData.GridSize)) return;
            if (gridPos.Equals(FlowField.Origin))
            {
                Ecb.DestroyEntity(chunkIndex, entity);
            }
            
            agent.CurrentGridPosition = gridPos;
            
            if (!agent.IsAligned)
            {
                transform.Position = GridHelper.GridToWorld(gridPos, GridData);
                agent.IsAligned = true;
            }
            
            float3 desired = FlowField.Flow.SafeRead(gridPos) * agent.Speed;
            float3 steerForce = math.normalize(desired - agent.Velocity) * agent.SteeringForce;
            float3 newVelocity = agent.Velocity + steerForce * DeltaTime;

            velocity.Linear = newVelocity;
            agent.Velocity = newVelocity;
        }
        
    }
}

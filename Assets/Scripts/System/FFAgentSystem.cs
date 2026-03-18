using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Transforms;
using UnityEngine;
using IJobEntity = Unity.Entities.IJobEntity;

[BurstCompile]
partial struct FFAgentSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GridData>();
        state.RequireForUpdate<FlowFieldData>();
        state.RequireForUpdate<BeginSimulationEntityCommandBufferSystem.Singleton>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        GridData data = SystemAPI.GetSingleton<GridData>();
        FlowFieldData flowField = SystemAPI.GetSingleton<FlowFieldData>();

        var ecb = SystemAPI.GetSingleton<BeginSimulationEntityCommandBufferSystem.Singleton>()
            .CreateCommandBuffer(state.WorldUnmanaged);

        new MoveAgentFFJob()
        {
            GridData = data,
            FlowField = flowField,
            DeltaTime = Time.deltaTime,
            Ecb = ecb.AsParallelWriter()
        }.ScheduleParallel(state.Dependency).Complete();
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
        Entity entity, [ChunkIndexInQuery] int chunkIndex, ref PhysicsVelocity velocity, ref LocalTransform transform, ref FFAgent agent)
    {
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

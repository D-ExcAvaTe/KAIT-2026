using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using IJobEntity = Unity.Entities.IJobEntity;

[BurstCompile]
partial struct PathfindingSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GridData>();
        state.RequireForUpdate<FlowFieldData>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        GridData data = SystemAPI.GetSingleton<GridData>();
        FlowFieldData flowField = SystemAPI.GetSingleton<FlowFieldData>();
        
        new MoveAgentJob()
        {
            GridData = data,
            FlowField = flowField,
            DeltaTime = Time.deltaTime
        }.ScheduleParallel();
    }
}


[BurstCompile]
public partial struct MoveAgentJob : IJobEntity
{
    [ReadOnly] public GridData GridData;
    [ReadOnly] public FlowFieldData FlowField;
    [ReadOnly] public float DeltaTime;
    
    public void Execute(ref LocalTransform transform, ref PathfindingAgent agent)
    {
        if (agent.IsArrived) return;
        if (GridHelper.TryWorldToGrid(transform.Position, GridData, out int2 gridPos))
        {
            if (!GridHelper.IsInsideGrid(gridPos, GridData.GridSize)) return;
            
            agent.CurrentGridPosition = gridPos;
            
            if (!agent.IsAligned)
            {
                transform.Position = GridHelper.GridToWorld(gridPos, GridData);
                agent.IsAligned = true;
            }
            
            float3 dir = FlowField.Flow.SafeRead(gridPos);
            if (dir.Equals(new float3(0, 0, 0)))
            {
                agent.IsArrived = true;
                transform.Position = GridHelper.GridToWorld(gridPos, GridData);
                return;
            }

            transform.Position += dir * agent.Speed * DeltaTime;
        }
        
    }
}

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
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GridSettings>();
        state.RequireForUpdate<GridData>();
    }

    public void OnUpdate(ref SystemState state)
    {
        GridData data = SystemAPI.GetSingleton<GridData>();
        GridSettings settings = SystemAPI.GetSingleton<GridSettings>();
        
        new MoveAgentJob()
        {
            GridData = data,
            GridSettings = settings
        }.ScheduleParallel();
    }

    public void OnDestroy(ref SystemState state)
    {
        
    }
}

public partial struct MoveAgentJob : IJobEntity
{
    [ReadOnly] public GridData GridData;
    [ReadOnly] public GridSettings GridSettings;
    
    public void Execute(ref LocalTransform transform, in PathfindingAgent agent)
    {
        if (GridHelper.TryWorldToGrid(transform.Position, GridSettings, out int2 gridPos))
        {
            if (!GridHelper.IsInsideGrid(gridPos, GridSettings)) return;
            
            GridTile currTile = new GridTile(gridPos);
            float3 dir = GridData.TileToNode[currTile].FlowDir;

            transform.Position += dir * agent.Speed;
        }
        
    }
}

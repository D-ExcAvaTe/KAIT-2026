using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Physics.Systems;
using UnityEngine;

[BurstCompile]
[UpdateInGroup(typeof(FixedStepSimulationSystemGroup))]
[UpdateAfter(typeof(BeginFixedStepSimulationEntityCommandBufferSystem))]
partial struct FlowFieldSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GridData>();
        state.RequireForUpdate<TargetData>();
        state.RequireForUpdate<PhysicsWorldSingleton>();
    }
    
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        if (SystemAPI.TryGetSingletonRW(out RefRW<BenchmarkConfig> config))
        {
            if (config.ValueRO.ShouldGenerateFlowField)
            {
                GenerateFlowField(ref state);
                config.ValueRW.ShouldGenerateFlowField = false;
            }
        }
    }

    public void OnDestroy(ref SystemState state)
    {
        if (SystemAPI.TryGetSingleton(out FlowFieldData flowFieldData))
        {
            flowFieldData.Dispose();
        }
    }

    [BurstCompile]
    private void GenerateFlowField(ref SystemState state)
    {
        GridData gridData = SystemAPI.GetSingleton<GridData>();
        TargetData target = SystemAPI.GetSingleton<TargetData>();
        PhysicsWorldSingleton physicsWorld = SystemAPI.GetSingleton<PhysicsWorldSingleton>();
        
        if (GridHelper.TryWorldToGrid(target.Position, gridData, out int2 gridPos))
        {
            NativeArray<bool> isObstructed = new NativeArray<bool>(gridData.TileCount, Allocator.TempJob);
            var checkObstacleJob = new CheckObstacleJob()
            {
                PhysicsWorld = physicsWorld,
                GridPositions = gridData.GridPos,
                GridData = gridData,
                IsObstructed = isObstructed,
            }.Schedule(isObstructed.Length, 64);
            
            FlowFieldData flowField = new FlowFieldData(gridData.TileCount);
            var createFlowFieldJob = new CreateFlowFieldJob()
            {
                GridData = gridData,
                TargetPos = gridPos,
                FlowField = flowField,
                IsObstructed = isObstructed,
            }.Schedule(checkObstacleJob);
            
            createFlowFieldJob.Complete();
            isObstructed.Dispose();

            if (!SystemAPI.HasSingleton<FlowFieldData>())
            {
                state.EntityManager.CreateSingleton(flowField);
                return;
            }
            SystemAPI.SetSingleton(flowField);
        }
    }
}

[BurstCompile]
public struct CheckObstacleJob : IJobParallelFor
{
    [ReadOnly] public PhysicsWorldSingleton PhysicsWorld;
    [ReadOnly] public NativeArray<int2> GridPositions;
    [ReadOnly] public GridData GridData;
    
    public NativeArray<bool> IsObstructed;
    
    public void Execute(int index)
    {
        float tileSize = GridData.TileSize;

        bool isObstructed = PhysicsWorld.BoxCast(
            center: GridHelper.GridToWorld(GridPositions[index], GridData),
            orientation: quaternion.identity,
            halfExtents: new float3(tileSize / 2f, tileSize / 2f, tileSize / 2f),
            direction: new float3(0, 0, 0),
            maxDistance: 0,
            filter: new CollisionFilter()
            {
                BelongsTo = ~0u,
                CollidesWith = 1u << GridData.ObstacleLayer,
            }); 
        
        IsObstructed[index] = isObstructed;
    }
}

[BurstCompile]
public struct CreateFlowFieldJob : IJob
{
    [ReadOnly] public int2 TargetPos;
    [ReadOnly] public GridData GridData;
    [ReadOnly] public NativeArray<bool> IsObstructed;
    
    public FlowFieldData FlowField;
    
    [BurstCompile]
    public void Execute()
    {
        CreateCostField();
        CreateIntegrationField();
        CreateFlowField();
    }
    
    [BurstCompile]
    private void CreateCostField()
    {
        for (int i = 0; i < GridData.GridPos.Length; i++)
        {
            int2 currPos = GridData.GridPos[i];
            if (TargetPos.Equals(currPos))
            {
                FlowField.Cost.SafeAdd(currPos, (byte)0);
                FlowField.BestCost.SafeAdd(currPos, (Int16)0);
                continue;
            }
            
            byte cost = IsObstructed[i] ? (byte)255 : (byte)1;
            FlowField.Cost.SafeAdd(currPos, cost);
            FlowField.BestCost.SafeAdd(currPos, Int16.MaxValue);
        }
    }
    

    [BurstCompile]
    private void CreateIntegrationField()
    {
        var neighbors = new NativeArray<int2>(4, Allocator.Temp);
        
        NativeQueue<int2> open = new NativeQueue<int2>(Allocator.Temp);
        open.Enqueue(TargetPos);
        
        while (open.Count > 0)
        {
            int2 currPos = open.Dequeue();
            GridHelper.GetCardinalNeighbors(currPos, GridData.GridSize, ref neighbors);
            
            for (int i = 0; i < neighbors.Length; i++)
            {
                int2 neighborPos = neighbors[i];

                int currBest = FlowField.BestCost.SafeRead(currPos);
                int neighborCost = FlowField.Cost.SafeRead(neighborPos);
                int neighborBest = FlowField.BestCost.SafeRead(neighborPos);
                
                if (neighborCost >= byte.MaxValue) continue;
                    
                int bestCost = currBest + neighborCost;
                if (bestCost < neighborBest)
                {
                    FlowField.BestCost.SafeUpdate(neighborPos, (Int16)bestCost);
                    open.Enqueue(neighbors[i]);
                }
            }
        }
    }

    [BurstCompile]
    private void CreateFlowField()
    {
        NativeArray<int2> neighbors = new NativeArray<int2>(4, Allocator.Temp);

        for (int i = 0; i < GridData.TileCount; i++)
        {
            int2 currPos = GridData.GridPos[i];

            if (FlowField.BestCost[currPos] == 0)
            {
                FlowField.Flow.SafeAdd(currPos, new float3(0, 0, 0));
                continue;
            }
            
            GridHelper.GetCardinalNeighbors(currPos, GridData.GridSize, ref neighbors);
            Int16 min = Int16.MaxValue;
            int2 minPos = neighbors[0];
            
            foreach (var neighbor in neighbors)
            {
                Int16 neighborBest = FlowField.BestCost.SafeRead(neighbor);
                if (neighborBest < min)
                {
                    minPos = neighbor;
                    min = neighborBest;
                }
            }

            float3 dir = GetDirection(currPos, minPos);
            FlowField.Flow.SafeAdd(currPos, dir);
        }
    }
    
    [BurstCompile]
    private float3 GetDirection(int2 from, int2 to)
    {
        int2 dir = to - from;
        float3 result = new float3(dir.x, 0, dir.y);
        return result;
    }
}
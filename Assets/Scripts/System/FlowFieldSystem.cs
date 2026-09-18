using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Physics;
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

        state.RequireForUpdate<FrameData>();
    }


    private double lastRuntime;
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        // if (state.WorldUnmanaged.Time.ElapsedTime - lastRuntime >= 1f)
        // {
        //     lastRuntime = state.WorldUnmanaged.Time.ElapsedTime;
        //     GenerateFlowField(ref state);
        // }
        foreach (var (_, entity) in SystemAPI.Query<RefRO<FlowFieldGeneratorComponent>>().WithEntityAccess())
        {
            FrameData frameData = SystemAPI.GetSingleton<FrameData>();
            Entity frameDataEntity = SystemAPI.GetSingletonEntity<FrameData>();

            var flowFieldBuffer = SystemAPI.GetBuffer<FlowFieldExecutionTimeBuffer>(frameDataEntity);

            double startTime = Time.realtimeSinceStartupAsDouble;
            
            GenerateFlowField(ref state);
            SystemAPI.SetComponentEnabled<FlowFieldGeneratorComponent>(entity, frameData.ShouldRecordFlowField);
            
            double time = (Time.realtimeSinceStartupAsDouble - startTime) * 1000f;
            Debug.Log($"<color=cyan>FlowField Generated in {time} ms</color>");

            if (frameData.ShouldRecordFlowField)
            {
                flowFieldBuffer.Add(new FlowFieldExecutionTimeBuffer(time));
                frameData.FlowFieldSampleCount++;

                frameData.FlowFieldExecutionTime += time;
                frameData.FlowFieldElapsedTime += SystemAPI.Time.DeltaTime;

                SystemAPI.SetSingleton(frameData);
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
            FlowFieldData flowField = new FlowFieldData(gridData.TileCount, origin: gridPos);
            var createCostFieldJob = new CreateCostFieldJob()
            {
                PhysicsWorld = physicsWorld,
                GridPositions = gridData.GridPos,
                GridData = gridData,
                TargetPos = gridPos,
                Cost = flowField.Cost.AsParallelWriter(),
                BestCost = flowField.BestCost.AsParallelWriter()
            }.Schedule(gridData.TileCount, 64);

            // wait for the job to complete
            createCostFieldJob.Complete();
            
            CreateIntegrationField(gridData, gridPos, ref flowField);
            
            var createFlowFieldJob = new CreateFlowFieldJob()
            {
                GridData = gridData,
                BestCost = flowField.BestCost,
                Flow = flowField.Flow.AsParallelWriter()
            }.Schedule(gridData.TileCount, 64);
            
            createFlowFieldJob.Complete();

            if (SystemAPI.TryGetSingleton(out FlowFieldData oldData))
            {
                oldData.Dispose();
                SystemAPI.SetSingleton(flowField);
                return;
            }
            state.EntityManager.CreateSingleton(flowField);
        }
    }
    
    [BurstCompile]
    private void CreateIntegrationField(GridData gridData, int2 target, ref FlowFieldData flowField)
    {
        var neighbors = new NativeArray<int2>(4, Allocator.Temp);
        
        NativeQueue<int2> open = new NativeQueue<int2>(Allocator.Temp);
        open.Enqueue(target);
        
        while (open.Count > 0)
        {
            int2 currPos = open.Dequeue();
            GetCardinalNeighbors(currPos, gridData.GridSize, ref neighbors);
            
            for (int i = 0; i < neighbors.Length; i++)
            {
                // neighbor is outside of grid
                if (neighbors[i].Equals(new int2(-1, -1))) continue;
                
                int2 neighborPos = neighbors[i];

                int currBest = flowField.BestCost.SafeRead(currPos);
                int neighborCost = flowField.Cost.SafeRead(neighborPos);
                int neighborBest = flowField.BestCost.SafeRead(neighborPos);
                
                if (neighborCost >= byte.MaxValue) continue;
                    
                int bestCost = currBest + neighborCost;
                if (bestCost < neighborBest)
                {
                    flowField.BestCost.SafeUpdate(neighborPos, (Int16)bestCost);
                    open.Enqueue(neighbors[i]);
                }
            }
        }
    }
    
    [BurstCompile]
    private void GetCardinalNeighbors(int2 gridPos, int2 gridSize, ref NativeArray<int2> neighbors)
    {
        var north = gridPos + new int2(0, 1);
        var south = gridPos + new int2(0, -1);
        var east = gridPos + new int2(1, 0);
        var west = gridPos + new int2(-1, 0);

        neighbors[0] = GridHelper.IsInsideGrid(north, gridSize) ? north : new int2(-1, -1);
        neighbors[1] = GridHelper.IsInsideGrid(south, gridSize) ? south : new int2(-1, -1);
        neighbors[2] = GridHelper.IsInsideGrid(east, gridSize) ? east : new int2(-1, -1);
        neighbors[3] = GridHelper.IsInsideGrid(west, gridSize) ? west : new int2(-1, -1);
    }
}

[BurstCompile]
public struct CreateCostFieldJob : IJobParallelFor
{
    [ReadOnly] public PhysicsWorldSingleton PhysicsWorld;
    [ReadOnly] public NativeArray<int2> GridPositions;
    [ReadOnly] public GridData GridData;
    [ReadOnly] public int2 TargetPos;
    
    // public FlowFieldData FlowField;
    public NativeParallelHashMap<int2, Int16>.ParallelWriter BestCost;
    public NativeParallelHashMap<int2, byte>.ParallelWriter Cost;
    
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
        
        int2 currPos = GridData.GridPos[index];
        if (TargetPos.Equals(currPos))
        {
            Cost.TryAdd(currPos, 0);
            BestCost.TryAdd(currPos, 0);
            return;
        }
        
        byte cost = isObstructed ? (byte)255 : (byte)1;
        Cost.TryAdd(currPos, cost);
        BestCost.TryAdd(currPos, Int16.MaxValue);
    }
}

[BurstCompile]
public struct CreateFlowFieldJob : IJobParallelFor
{
    [ReadOnly] public GridData GridData;
    [ReadOnly] public NativeParallelHashMap<int2, Int16> BestCost;
    
    public NativeParallelHashMap<int2, float3>.ParallelWriter Flow;
    
    [BurstCompile]
    public void Execute(int index)
    {
        NativeArray<int2> neighbors = new NativeArray<int2>(8, Allocator.Temp);
        int2 currPos = GridData.GridPos[index];

        if (BestCost[currPos] == 0)
        {
            Flow.TryAdd(currPos, new float3(0, 0, 0));
            return;
        }
        
        GetAllNeighbors(currPos, GridData.GridSize, ref neighbors);
        Int16 min = Int16.MaxValue;
        int2 minPos = neighbors[0];
        
        foreach (var neighbor in neighbors)
        {
            // neighbor is outside of grid
            if (neighbor.Equals(new int2(-1, -1))) continue;
            
            Int16 neighborBest = BestCost.SafeRead(neighbor);
            if (neighborBest < min)
            {
                minPos = neighbor;
                min = neighborBest;
            }
        }

        float3 dir = GetDirection(currPos, minPos);
        Flow.TryAdd(currPos, dir);
    }
    
    [BurstCompile]
    private float3 GetDirection(int2 from, int2 to)
    {
        int2 dir = to - from;
        float3 result = new float3(dir.x, 0, dir.y);
        return result;
    }
    
    [BurstCompile]
    private void GetAllNeighbors(int2 gridPos, int2 gridSize, ref NativeArray<int2> neighbors)
    {
        var north = gridPos + new int2(0, 1);
        var south = gridPos + new int2(0, -1);
        var east = gridPos + new int2(1, 0);
        var west = gridPos + new int2(-1, 0);
        
        var ne = gridPos + new int2(1, 1);
        var nw = gridPos + new int2(-1, 1);
        var se = gridPos + new int2(1, -1);
        var sw = gridPos + new int2(-1, -1);

        neighbors[0] = GridHelper.IsInsideGrid(north, gridSize) ? north : new int2(-1, -1);
        neighbors[1] = GridHelper.IsInsideGrid(south, gridSize) ? south : new int2(-1, -1);
        neighbors[2] = GridHelper.IsInsideGrid(east, gridSize) ? east : new int2(-1, -1);
        neighbors[3] = GridHelper.IsInsideGrid(west, gridSize) ? west : new int2(-1, -1);
        
        neighbors[4] = GridHelper.IsInsideGrid(ne, gridSize) ? ne : new int2(-1, -1);
        neighbors[5] = GridHelper.IsInsideGrid(nw, gridSize) ? nw : new int2(-1, -1);
        neighbors[6] = GridHelper.IsInsideGrid(se, gridSize) ? se : new int2(-1, -1);
        neighbors[7] = GridHelper.IsInsideGrid(sw, gridSize) ? sw : new int2(-1, -1);
    }
}
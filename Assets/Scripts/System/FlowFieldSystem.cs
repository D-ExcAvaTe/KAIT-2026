using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;

[BurstCompile]
partial struct FlowFieldSystem : ISystem
{
    private NativeQueue<int2> m_openQueue;
    
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GridData>();
        state.RequireForUpdate<TargetData>();
        state.RequireForUpdate<PhysicsWorldSingleton>();
        state.RequireForUpdate<FlowFieldTrigger>();
        
        m_openQueue = new NativeQueue<int2>(Allocator.Persistent);
    }
    
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        if (SystemAPI.TryGetSingleton(out BenchmarkConfig config))
        {
            if (config.ShouldGenerateFlowField)
            {
                GenerateFlowField(ref state);
                config.ShouldGenerateFlowField = false;
            }
        }
    }

    public void OnDestroy(ref SystemState state)
    {
        m_openQueue.Dispose();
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

        FlowFieldData flowField = new FlowFieldData(gridData.TileCount);
        
        if (GridHelper.TryWorldToGrid(target.Position, gridData, out int2 gridPos))
        {
            FlowFieldContext ctx = new FlowFieldContext()
            {
                GridData = gridData,
                TargetPos = gridPos
            };
            
            CreateCostField(ctx, ref flowField);
            CreateIntegrationField(ctx, ref flowField);
            CreateFlowField(ctx, ref flowField);

            if (!SystemAPI.HasSingleton<FlowFieldData>())
            {
                state.EntityManager.CreateSingleton(flowField);
                return;
            }
            SystemAPI.SetSingleton(flowField);
        }
    }
    
    [BurstCompile]
    private void CreateCostField(FlowFieldContext ctx, ref FlowFieldData flowField)
    {
        for (int i = 0; i < ctx.GridData.GridPos.Length; i++)
        {
            int2 currPos = ctx.GridData.GridPos[i];
            if (ctx.TargetPos.Equals(currPos))
            {
                flowField.Cost.SafeAdd(currPos, (byte)0);
                flowField.BestCost.SafeAdd(currPos, (Int16)0);
                continue;
            }
            
            byte cost = IsObstructed(currPos, ctx.GridData) ? (byte)255 : (byte)1;
            flowField.Cost.SafeAdd(currPos, cost);
            flowField.BestCost.SafeAdd(currPos, Int16.MaxValue);
        }
    }
    

    [BurstCompile]
    private void CreateIntegrationField(FlowFieldContext ctx, ref FlowFieldData flowField)
    {
        m_openQueue.Clear();
        m_openQueue.Enqueue(ctx.TargetPos);
        
        var neighbors = new NativeArray<int2>(4, Allocator.Persistent);
        
        while (m_openQueue.Count > 0)
        {
            int2 currPos = m_openQueue.Dequeue();
            GridHelper.GetCardinalNeighbors(currPos, ctx.GridData.GridSize, ref neighbors);
            
            for (int i = 0; i < neighbors.Length; i++)
            {
                int2 neighborPos = neighbors[i];

                int currBest = flowField.BestCost.SafeRead(currPos);
                int neighborCost = flowField.Cost.SafeRead(neighborPos);
                int neighborBest = flowField.BestCost.SafeRead(neighborPos);
                
                if (neighborCost >= byte.MaxValue) continue;
                    
                int bestCost = currBest + neighborCost;
                if (bestCost < neighborBest)
                {
                    flowField.BestCost.SafeUpdate(neighborPos, (Int16)bestCost);
                    m_openQueue.Enqueue(neighbors[i]);
                }
            }
        }
        neighbors.Dispose();
    }

    [BurstCompile]
    private void CreateFlowField(FlowFieldContext ctx, ref FlowFieldData flowField)
    {
        GridData gridData = ctx.GridData;
        NativeArray<int2> neighbors = new NativeArray<int2>(4, Allocator.Persistent);

        for (int i = 0; i < gridData.TileCount; i++)
        {
            int2 currPos = gridData.GridPos[i];

            if (flowField.BestCost[currPos] == 0)
            {
                flowField.Flow.SafeAdd(currPos, new float3(0, 0, 0));
                continue;
            }
            
            GridHelper.GetCardinalNeighbors(currPos, ctx.GridData.GridSize, ref neighbors);
            Int16 min = Int16.MaxValue;
            int2 minPos = neighbors[0];
            
            foreach (var neighbor in neighbors)
            {
                Int16 neighborBest = flowField.BestCost.SafeRead(neighbor);
                if (neighborBest < min)
                {
                    minPos = neighbor;
                    min = neighborBest;
                }
            }

            float3 dir = GetDirection(currPos, minPos);
            flowField.Flow.SafeAdd(currPos, dir);
        }
        neighbors.Dispose();
    }
    
    private bool IsObstructed(int2 pos, GridData gridData)
    {
        var collWorld = SystemAPI.GetSingleton<PhysicsWorldSingleton>().CollisionWorld;
        float tileSize = gridData.TileSize;

        bool isObstructed = collWorld.BoxCast(
            center: GridHelper.GridToWorld(pos, gridData),
            orientation: quaternion.identity,
            halfExtents: new float3(tileSize / 2f, tileSize / 2f, tileSize / 2f),
            direction: new float3(0, 0, 0),
            maxDistance: 0,
            filter: new CollisionFilter()
            {
                BelongsTo = ~0u,
                CollidesWith = 1u << gridData.ObstacleLayer,
            }); 
        
        return isObstructed;
    }

    private float3 GetDirection(int2 from, int2 to)
    {
        int2 dir = to - from;
        float3 result = new float3(dir.x, 0, dir.y);
        return result;
        // Debug.Log($"{to} - {from} = {dir}");
        // return math.normalize(new float3(dir.x, 0f, dir.y));
    }

    private struct FlowFieldContext
    {
        public int2 TargetPos;
        public GridData GridData;
    }
}
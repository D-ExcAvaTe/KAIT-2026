using System;
using Unity.Burst;
using Unity.Collections;
using Unity.DebugDisplay;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Physics.Authoring;
using UnityEngine;

[BurstCompile]
partial struct FlowFieldSystem : ISystem
{
    private NativeQueue<GridTile> m_openQueue;
    
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GridData>();
        state.RequireForUpdate<GridSettings>();
        state.RequireForUpdate<TargetData>();
        state.RequireForUpdate<PhysicsWorldSingleton>();
        
        m_openQueue = new NativeQueue<GridTile>(Allocator.Persistent);
    }
    
    public void OnUpdate(ref SystemState state)
    {
        if (EventFlags.TargetUpdated.IsRaised)
        {
            GenerateFlowField();
        }
    }

    public void OnDestroy(ref SystemState state)
    {
        m_openQueue.Dispose();
    }

    [BurstCompile]
    private void GenerateFlowField()
    {
        RefRW<GridData> gridData = SystemAPI.GetSingletonRW<GridData>();
        GridSettings gridSettings = SystemAPI.GetSingleton<GridSettings>();
        TargetData target = SystemAPI.GetSingleton<TargetData>();
        
        
        if (GridHelper.TryWorldToGrid(target.Position, gridSettings, out int2 gridPos))
        {
            FlowFieldContext ctx = new FlowFieldContext()
            {
                GridDataRef = gridData,
                GridData = gridData.ValueRO,
                GridSettings = gridSettings,
                TargetTile = new GridTile(gridPos)
            };
            
            CreateCostField(ctx);
            CreateIntegrationField(ctx);
            CreateFlowField(ctx);
            
            EventFlags.FlowFieldCreated.RaiseOneFrame();
        }
    }
    
    [BurstCompile]
    private void CreateCostField(FlowFieldContext ctx)
    {
        GridData gridData = ctx.GridData;
        GridTile target = ctx.TargetTile;
        GridSettings gridSettings = ctx.GridSettings;
        
        for (int i = 0; i < gridData.Tiles.Length; i++)
        {
            GridTile currTile = gridData.Tiles[i];
            
            if (currTile.Equals(target))
            {
                Node node = gridData.TileToNode[currTile];
                node.Cost = 0;
                node.BestCost = 0;
                gridData.TileToNode[currTile] = node;
                continue;
            }
            
            Node temp = gridData.GridPosToNode[currTile.GridPos];
            temp.Cost = IsObstructed(currTile, gridSettings) ? (byte)255 : (byte)1;
            temp.BestCost = Int16.MaxValue;
            gridData.TileToNode[currTile] = temp;
        }

        ctx.GridDataRef.ValueRW.TileToNode = gridData.TileToNode;
    }
    

    [BurstCompile]
    private void CreateIntegrationField(FlowFieldContext ctx)
    {
        m_openQueue.Clear();
        m_openQueue.Enqueue(ctx.TargetTile);
        
        while (m_openQueue.Count > 0)
        {
            GridTile targetTile = m_openQueue.Dequeue();
            // NativeArray<GridTile> neighbors = GridHelper.GetAllNeighbors(targetTile, ctx.GridSettings);
            NativeArray<GridTile> neighbors = GridHelper.GetCardinalNeighbors(targetTile, ctx.GridSettings);
            Node targetNode = ctx.GridData.TileToNode[targetTile];
            
            for (int i = 0; i < neighbors.Length; i++)
            {
                if (!neighbors[i].IsValid) return;
                if (!ctx.GridData.TileToNode.ContainsKey(neighbors[i])) continue;
                
                Node currNode = ctx.GridData.TileToNode[neighbors[i]];
                if (currNode.Cost >= byte.MaxValue) continue;
                    
                int bestCost = targetNode.BestCost + currNode.Cost;

                if (bestCost < currNode.BestCost)
                {
                    currNode.BestCost = (Int16)bestCost;
                    ctx.GridDataRef.ValueRW.TileToNode[neighbors[i]] = currNode;
                    m_openQueue.Enqueue(neighbors[i]);
                }
            }

            neighbors.Dispose();
        }
    }

    [BurstCompile]
    private void CreateFlowField(FlowFieldContext ctx)
    {
        GridData gridData = ctx.GridData;

        for (int i = 0; i < gridData.Tiles.Length; i++)
        {
            // NativeArray<GridTile> neighbors = GridHelper.GetAllNeighbors(target, ctx.GridSettings);
            NativeArray<GridTile> neighbors = GridHelper.GetCardinalNeighbors(gridData.Tiles[i], ctx.GridSettings);
            Int16 min = Int16.MaxValue;
            GridTile lowestCostTile = new GridTile();
            
            foreach (var neighbor in neighbors)
            {
                if (!neighbor.IsValid) continue;

                if (gridData.TileToNode.TryGetValue(neighbor, out Node currNode))
                {
                    if (currNode.BestCost < min) lowestCostTile = neighbor;
                }
            }

            if (lowestCostTile.IsValid)
            {
                float3 dir = GetDirection(gridData.Tiles[i], lowestCostTile);
                
                GridTile currTile = gridData.Tiles[i];
                Node currNode = gridData.TileToNode[currTile];
                currNode.FlowDir = dir;
                
                ctx.GridDataRef.ValueRW.TileToNode[currTile] = currNode;
            }
        }
    }
    
    private bool IsObstructed(GridTile tile, GridSettings settings)
    {
        var collWorld = SystemAPI.GetSingleton<PhysicsWorldSingleton>().CollisionWorld;
        float tileSize = settings.TileSize;

        bool isObstructed = collWorld.BoxCast(
            center: GridHelper.GridToWorld(tile.GridPos, settings),
            orientation: quaternion.identity,
            halfExtents: new float3(tileSize / 2f, tileSize / 2f, tileSize / 2f),
            direction: new float3(0, 0, 0),
            maxDistance: 0,
            filter: new CollisionFilter()
            {
                BelongsTo = ~0u,
                CollidesWith = 1u << settings.ObstacleLayer,
            }); 
        
        return isObstructed;
    }

    private float3 GetDirection(GridTile from, GridTile to)
    {
        int2 dir = to.GridPos - from.GridPos;
        // Debug.Log($"{to.GridPos} - {from.GridPos} = {dir}");
        return math.normalize(new float3(dir.x, 0f, dir.y));
    }

    private struct FlowFieldContext
    {
        public GridTile TargetTile;
        public GridData GridData;
        public RefRW<GridData> GridDataRef;
        public GridSettings GridSettings;
    }
}
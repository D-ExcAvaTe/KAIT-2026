using System.Drawing;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;

partial struct GridSystem : ISystem
{
    [ReadOnly] public NativeHashMap<GridTile, Node> Nodes;
    [ReadOnly] public NativeArray<GridTile> Tiles;

    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GridEntity>();
        state.RequireForUpdate<GridSettings>();
        state.RequireForUpdate<PhysicsWorldSingleton>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        RefRW<GridEntity> grid = SystemAPI.GetSingletonRW<GridEntity>();
        
        if (grid.ValueRO.IsGenerated) return;

        var settings = SystemAPI.GetSingleton<GridSettings>();
        
        Nodes = CreateNodes(settings);

        #if UNITY_EDITOR
        if (settings.ShowGrid) ShowGrid(Nodes, settings);
        #endif
        
        grid.ValueRW.IsGenerated = true;
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
        Nodes.Dispose();
        Tiles.Dispose();
    }

    private NativeHashMap<GridTile, Node> CreateNodes(GridSettings settings)
    {
        int w = settings.Size.x;
        int l = settings.Size.y;

        NativeHashMap<GridTile, Node> nodes = new NativeHashMap<GridTile, Node>(w * l, Allocator.Persistent);
        for (int y = 0; y < l; y++)
        {
            for (int x = 0; x < w; x++)
            {
                GridTile tile = new GridTile() { GridPos = new int2(x, y) };
                int cost = IsObstructed(tile, settings) ? 255 : 1;
                int index = w * y + x;
                
                tile.Cost = (byte)cost;
                tile.GridPos = new int2(x, y);
                
                nodes[tile] = new Node()
                {
                    ID = index,
                    GridPos = tile.GridPos
                };
            }
        }

        return nodes;
    }

    private bool IsObstructed(GridTile tile, GridSettings settings)
    {
        var collWorld = SystemAPI.GetSingleton<PhysicsWorldSingleton>().CollisionWorld;
        int tileSize = settings.TileSize;

        bool isObstructed = collWorld.BoxCast(
            center: GridToWorld(tile, settings),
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

    private float3 GridToWorld(GridTile tile, GridSettings settings)
    {
        float3 worldPos = new float3(
            tile.GridPos.x * settings.TileSize,
            1,
            tile.GridPos.y * settings.TileSize
        );
        return worldPos;
    }

    #if UNITY_EDITOR
    private void ShowGrid(NativeHashMap<GridTile, Node> nodes, GridSettings settings)
    {
        GridVisualizer gv = GridVisualizer.Instance;
        if (!gv) return;

        gv.gridPos = new NativeArray<float3>(nodes.Count, Allocator.Persistent);
        gv.obstacle = new NativeArray<bool>(nodes.Count, Allocator.Persistent);
        gv.tileSize = settings.TileSize;

        var tiles = nodes.GetKeyArray(Allocator.Temp);
        
        for (int i = 0; i < nodes.Count; ++i)
        {
            gv.gridPos[i] = GridToWorld(tiles[i], settings);
            gv.obstacle[i] = tiles[i].Cost == 255;
        }

        gv.Draw();
    }
    #endif

}

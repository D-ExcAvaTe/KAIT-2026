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
    [ReadOnly] public NativeArray<Cluster> Clusters;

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
        Clusters = CreateClusters(settings);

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

        foreach (var c in Clusters)
        {
            c.Dispose();
        }
        Clusters.Dispose();
    }

    private NativeArray<Cluster> CreateClusters(GridSettings settings)
    {
        int clusterWidth = (int)math.ceil(settings.Size.x / (float)settings.ClusterFactor);
        int clusterHeight = (int)math.ceil(settings.Size.y / (float)settings.ClusterFactor);
        NativeArray<Cluster> clusters = new NativeArray<Cluster>(clusterWidth * clusterHeight, Allocator.Persistent);
        
        for (int y = 0; y < clusterHeight; y++)
        {
            for (int x = 0; x < clusterWidth; x++)
            {
                int index = x + y * clusterWidth;
                Boundaries bounds = new Boundaries()
                {
                    BottomLeftTile = new int2(x * settings.ClusterFactor, y * settings.ClusterFactor),
                    TopRightTile = new int2((x + 1) * settings.ClusterFactor - 1, (y + 1) * settings.ClusterFactor - 1),
                };
                
                var cluster = new Cluster(index, settings.ClusterArea, bounds);
                clusters[index] = cluster;
            }
        }

        for (int c = 0; c < clusters.Length; c++)
        {
            for (int y = clusters[c].Bounds.BottomLeftTile.y; y <= clusters[c].Bounds.TopRightTile.y; y++)
            {
                for (int x = clusters[c].Bounds.BottomLeftTile.x; x <= clusters[c].Bounds.TopRightTile.x; x++)
                {
                    GridTile tile = new GridTile(x, y);
                    clusters[c].Nodes.Add(tile, Nodes[tile]);
                }
            }
        }

        return clusters;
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
                
                tile.GridPos = new int2(x, y);
                
                nodes[tile] = new Node()
                {
                    ID = index,
                    GridPos = tile.GridPos,
                    Cost = (byte)cost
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
            center: GridToWorld(tile.GridPos, settings),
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

    private float3 GridToWorld(int2 gridPos, GridSettings settings)
    {
        float3 worldPos = new float3(
            gridPos.x * settings.TileSize - (settings.Size.x / 2f),
            1,
            gridPos.y * settings.TileSize - (settings.Size.y / 2f)
        );
        return worldPos;
    }

    #if UNITY_EDITOR
    private void ShowGrid(NativeHashMap<GridTile, Node> nodes, GridSettings settings)
    {
        GridVisualizer gv = GridVisualizer.Instance;
        if (!gv) return;

        gv.gridToWorldPos = GridToWorld;
        gv.gridPos = new NativeArray<float3>(nodes.Count, Allocator.Persistent);
        gv.obstacle = new NativeArray<bool>(nodes.Count, Allocator.Persistent);
        gv.clusters = Clusters;
        gv.settings = settings;

        var tiles = nodes.GetKeyArray(Allocator.Temp);
        
        for (int i = 0; i < nodes.Count; ++i)
        {
            gv.gridPos[i] = GridToWorld(tiles[i].GridPos, settings);
            gv.obstacle[i] = Nodes[tiles[i]].Cost == 255;
        }

        gv.Draw();
    }
    #endif

}

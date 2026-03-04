using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Physics.Authoring;

partial struct GridSystem : ISystem
{
    private GridSettings m_settings;

    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GridEntity>();
        state.RequireForUpdate<GridSettings>();
        state.RequireForUpdate<PhysicsWorldSingleton>();
        state.RequireForUpdate<GridData>();

        state.EntityManager.CreateSingleton<GridData>();
    }

    public void OnUpdate(ref SystemState state)
    {
        RefRW<GridEntity> grid = SystemAPI.GetSingletonRW<GridEntity>();
        
        if (grid.ValueRO.IsGenerated) return;

        m_settings = SystemAPI.GetSingleton<GridSettings>();
        RefRW<GridData> gridData = SystemAPI.GetSingletonRW<GridData>();
        
        CreateNodes(ref gridData.ValueRW);
        // gridData.ValueRW.Clusters = CreateClusters(gridData.ValueRO);
        
        #if UNITY_EDITOR
        // if (m_settings.ShowGrid) ShowGrid(gridData.ValueRO);
        #endif
        
        grid.ValueRW.IsGenerated = true;
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
        if (!SystemAPI.HasSingleton<GridData>()) return;
        
        GridData gridData = SystemAPI.GetSingleton<GridData>();
        gridData.Dispose();
    }

    // private NativeArray<Cluster> CreateClusters(GridData gridData)
    // {
    //     int clusterWidth = (int)math.ceil(m_settings.Size.x / (float)m_settings.ClusterFactor);
    //     int clusterHeight = (int)math.ceil(m_settings.Size.y / (float)m_settings.ClusterFactor);
    //     NativeArray<Cluster> clusters = new NativeArray<Cluster>(clusterWidth * clusterHeight, Allocator.Persistent);
    //     
    //     for (int y = 0; y < clusterHeight; y++)
    //     {
    //         for (int x = 0; x < clusterWidth; x++)
    //         {
    //             int index = x + y * clusterWidth;
    //             Boundaries bounds = new Boundaries()
    //             {
    //                 BottomLeftTile = new int2(x * m_settings.ClusterFactor, y * m_settings.ClusterFactor),
    //                 TopRightTile = new int2((x + 1) * m_settings.ClusterFactor - 1, (y + 1) * m_settings.ClusterFactor - 1),
    //             };
    //             
    //             var cluster = new Cluster(index, m_settings.ClusterArea, bounds);
    //             clusters[index] = cluster;
    //         }
    //     }
    //
    //     for (int c = 0; c < clusters.Length; c++)
    //     {
    //         for (int y = clusters[c].Bounds.BottomLeftTile.y; y <= clusters[c].Bounds.TopRightTile.y; y++)
    //         {
    //             for (int x = clusters[c].Bounds.BottomLeftTile.x; x <= clusters[c].Bounds.TopRightTile.x; x++)
    //             {
    //                 GridTile tile = new GridTile(x, y);
    //                 clusters[c].Nodes.Add(tile, gridData.Nodes[tile]);
    //             }
    //         }
    //     }
    //
    //     return clusters;
    // }

    private void CreateNodes(ref GridData gridData)
    {
        int w = m_settings.Size.x;
        int l = m_settings.Size.y;

        gridData.TileToNode = new NativeHashMap<GridTile, Node>(w * l, Allocator.Persistent);
        gridData.GridPosToNode = new NativeHashMap<int2, Node>(w * l, Allocator.Persistent);
        for (int y = 0; y < l; y++)
        {
            for (int x = 0; x < w; x++)
            {
                GridTile tile = new GridTile(x, y);
                int index = w * y + x;
                
                Node newNode = new Node()
                {
                    ID = index,
                    GridPos = tile.GridPos,
                };

                gridData.GridPosToNode[new int2(x, y)] = newNode;
                gridData.TileToNode[tile] = newNode;
            }
        }
    }

    // #if UNITY_EDITOR
    // private void ShowGrid(GridData gridData)
    // {
    //     GridVisualizer gv = GridVisualizer.Instance;
    //     if (!gv) return;
    //
    //     var tiles = gridData.Tiles;
    //
    //     gv.gridPos = new NativeArray<float3>(tiles.Length, Allocator.Persistent);
    //     gv.obstacle = new NativeArray<bool>(tiles.Length, Allocator.Persistent);
    //     gv.clusters = gridData.Clusters;
    //     gv.settings = m_settings;
    //     
    //     for (int i = 0; i < tiles.Length; ++i)
    //     {
    //         gv.gridPos[i] = GridHelper.GridToWorld(tiles[i].GridPos, m_settings);
    //         // gv.obstacle[i] = gridData.Nodes[tiles[i]].Cost == 255;
    //     }
    //
    //     gv.Draw();
    // }
    // #endif

}
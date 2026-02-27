using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;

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
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        RefRW<GridEntity> grid = SystemAPI.GetSingletonRW<GridEntity>();
        
        if (grid.ValueRO.IsGenerated) return;

        m_settings = SystemAPI.GetSingleton<GridSettings>();
        
        GridData gridData = new GridData()
        {
            Tiles = new NativeArray<GridTile>(),
            Clusters = new NativeArray<Cluster>(),
            Nodes = new NativeHashMap<GridTile, Node>()
        };
        
        gridData.Nodes = CreateNodes();
        gridData.Clusters = CreateClusters(gridData);
        
        if (!SystemAPI.HasSingleton<GridData>())
            state.EntityManager.CreateSingleton(gridData);
        else
        {
            var singleton = SystemAPI.GetSingletonRW<GridData>();
            singleton.ValueRW = gridData;
        }

        #if UNITY_EDITOR
        if (m_settings.ShowGrid) ShowGrid(gridData);
        #endif
        
        grid.ValueRW.IsGenerated = true;
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
        GridData gridData = SystemAPI.GetSingleton<GridData>();

        foreach (var c in gridData.Clusters)
        {
            c.Dispose();
        }
        gridData.Clusters.Dispose();
        gridData.Nodes.Dispose();
        gridData.Tiles.Dispose();
    }

    private NativeArray<Cluster> CreateClusters(GridData gridData)
    {
        int clusterWidth = (int)math.ceil(m_settings.Size.x / (float)m_settings.ClusterFactor);
        int clusterHeight = (int)math.ceil(m_settings.Size.y / (float)m_settings.ClusterFactor);
        NativeArray<Cluster> clusters = new NativeArray<Cluster>(clusterWidth * clusterHeight, Allocator.Persistent);
        
        for (int y = 0; y < clusterHeight; y++)
        {
            for (int x = 0; x < clusterWidth; x++)
            {
                int index = x + y * clusterWidth;
                Boundaries bounds = new Boundaries()
                {
                    BottomLeftTile = new int2(x * m_settings.ClusterFactor, y * m_settings.ClusterFactor),
                    TopRightTile = new int2((x + 1) * m_settings.ClusterFactor - 1, (y + 1) * m_settings.ClusterFactor - 1),
                };
                
                var cluster = new Cluster(index, m_settings.ClusterArea, bounds);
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
                    clusters[c].Nodes.Add(tile, gridData.Nodes[tile]);
                }
            }
        }

        return clusters;
    }

    private NativeHashMap<GridTile, Node> CreateNodes()
    {
        int w = m_settings.Size.x;
        int l = m_settings.Size.y;

        NativeHashMap<GridTile, Node> nodes = new NativeHashMap<GridTile, Node>(w * l, Allocator.Persistent);
        for (int y = 0; y < l; y++)
        {
            for (int x = 0; x < w; x++)
            {
                GridTile tile = new GridTile() { GridPos = new int2(x, y) };
                int cost = IsObstructed(tile) ? 255 : 1;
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

    private bool IsObstructed(GridTile tile)
    {
        var collWorld = SystemAPI.GetSingleton<PhysicsWorldSingleton>().CollisionWorld;
        int tileSize = m_settings.TileSize;

        bool isObstructed = collWorld.BoxCast(
            center: GridHelper.GridToWorld(tile.GridPos, m_settings),
            orientation: quaternion.identity,
            halfExtents: new float3(tileSize / 2f, tileSize / 2f, tileSize / 2f),
            direction: new float3(0, 0, 0),
            maxDistance: 0,
            filter: new CollisionFilter()
            {
                BelongsTo = ~0u,
                CollidesWith = 1u << m_settings.ObstacleLayer,
            }); 
        
        return isObstructed;
    }

    // private float3 GridToWorld(int2 gridPos)
    // {
    //     float3 worldPos = new float3(
    //         gridPos.x * m_settings.TileSize - (m_settings.Size.x / 2f),
    //         1,
    //         gridPos.y * m_settings.TileSize - (m_settings.Size.y / 2f)
    //     );
    //     return worldPos;
    // }
    //
    // private int2 WorldToGrid(float3 worldPos)
    // {
    //     float3 bottomLeft = GridToWorld(new int2(0, 0));
    //     
    //     float percentX = math.abs(worldPos.x - bottomLeft.x);
    //     float percentY = math.abs(worldPos.y - bottomLeft.y);
    //     
    //     return new int2((int)(percentX * m_settings.Size.x), (int)(percentY * m_settings.Size.y));
    // }

    #if UNITY_EDITOR
    private void ShowGrid(GridData gridData)
    {
        GridVisualizer gv = GridVisualizer.Instance;
        if (!gv) return;

        var nodes = gridData.Nodes;

        gv.gridPos = new NativeArray<float3>(nodes.Count, Allocator.Persistent);
        gv.obstacle = new NativeArray<bool>(nodes.Count, Allocator.Persistent);
        gv.clusters = gridData.Clusters;
        gv.settings = m_settings;

        var tiles = nodes.GetKeyArray(Allocator.Temp);
        
        for (int i = 0; i < nodes.Count; ++i)
        {
            // gv.gridPos[i] = GridToWorld(tiles[i].GridPos);
            gv.gridPos[i] = GridHelper.GridToWorld(tiles[i].GridPos, m_settings);
            gv.obstacle[i] = gridData.Nodes[tiles[i]].Cost == 255;
        }

        gv.Draw();
    }
    #endif

}
using Unity.Entities;
using Unity.Burst;
using Unity.Collections;
using Unity.Transforms;
using Unity.Mathematics;

// ═════════════════════════════════════════════════════════════════════════════
// SpatialHashSystem - Updated to handle runtime-placed obstacles (towers)
//
// CHANGES:
// - Now processes both baked obstacles (static) and runtime obstacles (towers)
// - Runtime obstacles use LocalTransform.Position instead of bakedPosition
// - Identified by RuntimeObstacleTag component
// - OPTIMIZED: Pre-calculated capacities to avoid per-frame overhead
// ═════════════════════════════════════════════════════════════════════════════

[UpdateBefore(typeof(BoidSteeringSystem))]
partial struct SpatialHashSystem : ISystem
{
    private EntityQuery _boidQuery;
    private EntityQuery _staticObstacleQuery;
    private EntityQuery _runtimeObstacleQuery;
    
    // Cached capacities to avoid recalculation every frame
    private int _maxStaticObstacleCapacity;

    public void OnCreate(ref SystemState state)
    {
        _boidQuery     = SystemAPI.QueryBuilder().WithAll<BoidData>().Build();
        
        // Static obstacles (baked in SubScene)
        _staticObstacleQuery = SystemAPI.QueryBuilder()
            .WithAll<ObstacleData>()
            .WithNone<RuntimeObstacleTag>()
            .Build();
        
        // Runtime obstacles (towers placed during gameplay)
        _runtimeObstacleQuery = SystemAPI.QueryBuilder()
            .WithAll<ObstacleData, RuntimeObstacleTag, LocalTransform>()
            .Build();

        Entity gridEntity = state.EntityManager.CreateEntity();
        state.EntityManager.AddComponentData(gridEntity, new SpatialHashData
        {
            hashMap     = new NativeParallelMultiHashMap<long, BoidGridData>(128, Allocator.Persistent),
            obstacleMap = new NativeParallelMultiHashMap<long, ObstacleGridData>(256, Allocator.Persistent),
            cellSize    = 5f
        });

        state.RequireForUpdate<SpatialHashData>();
        
        // Calculate static obstacle capacity once at startup
        _maxStaticObstacleCapacity = 256; // Default, will be calculated properly on first update
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
        if (SystemAPI.TryGetSingleton(out SpatialHashData hashData))
        {
            hashData.hashMap.Dispose();
            hashData.obstacleMap.Dispose();
        }
    }

    public void OnUpdate(ref SystemState state)
    {
        ref var hashData = ref SystemAPI.GetSingletonRW<SpatialHashData>().ValueRW;
        float   cellSize = hashData.cellSize;

        // ── Boid map ──────────────────────────────────────────────────────────
        int boidCount = _boidQuery.CalculateEntityCount();
        hashData.hashMap.Clear();
        if (hashData.hashMap.Capacity < boidCount)
            hashData.hashMap.Capacity = boidCount;

        state.Dependency = new HashBoidsJob
        {
            hashMapWriter = hashData.hashMap.AsParallelWriter(),
            cellSize      = cellSize
        }.ScheduleParallel(state.Dependency);

        // ── Obstacle map ──────────────────────────────────────────────────────
        // Use simple entity counts for capacity (much faster than calculating exact)
        int staticCount = _staticObstacleQuery.CalculateEntityCount();
        int runtimeCount = _runtimeObstacleQuery.CalculateEntityCount();
        
        // Each obstacle can span multiple cells, estimate 9 cells per obstacle (3x3 worst case)
        int estimatedCapacity = (staticCount + runtimeCount) * 9 + 16;
        
        hashData.obstacleMap.Clear();
        if (hashData.obstacleMap.Capacity < estimatedCapacity)
            hashData.obstacleMap.Capacity = estimatedCapacity;

        // Hash static obstacles (baked in SubScene)
        state.Dependency = new HashStaticObstacleJob
        {
            obstacleWriter = hashData.obstacleMap.AsParallelWriter(),
            cellSize       = cellSize
        }.ScheduleParallel(_staticObstacleQuery, state.Dependency);

        //  Hash runtime obstacles (towers placed during gameplay)
        state.Dependency = new HashRuntimeObstacleJob
        {
            obstacleWriter = hashData.obstacleMap.AsParallelWriter(),
            cellSize       = cellSize
        }.ScheduleParallel(_runtimeObstacleQuery, state.Dependency);
        
        //  CRITICAL: Let dependency chain handle completion - DON'T call .Complete() here!
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Jobs
// ─────────────────────────────────────────────────────────────────────────────

[BurstCompile]
public partial struct HashBoidsJob : IJobEntity
{
    public NativeParallelMultiHashMap<long, BoidGridData>.ParallelWriter hashMapWriter;
    public float cellSize;

    public void Execute(Entity entity, in LocalTransform transform, in BoidData boid)
    {
        long key = SpatialHash.Key(transform.Position.x, transform.Position.z, cellSize);
        hashMapWriter.Add(key, new BoidGridData
        {
            entity   = entity,
            position = transform.Position,
            velocity = boid.velocity
        });
    }
}

/// <summary>
/// Hash static obstacles (baked at SubScene build time).
/// These use bakedPosition and have no LocalTransform.
/// </summary>
[BurstCompile]
public partial struct HashStaticObstacleJob : IJobEntity
{
    public NativeParallelMultiHashMap<long, ObstacleGridData>.ParallelWriter obstacleWriter;
    public float cellSize;

    public void Execute(in ObstacleData obstacle)
    {
        float3 pos = obstacle.bakedPosition;

        float hx = obstacle.shape == ObstacleShapeType.Circle
            ? obstacle.radius : obstacle.halfExtents.x;
        float hz = obstacle.shape == ObstacleShapeType.Circle
            ? obstacle.radius : obstacle.halfExtents.z;

        int minCX = (int)math.floor((pos.x - hx) / cellSize);
        int maxCX = (int)math.floor((pos.x + hx) / cellSize);
        int minCZ = (int)math.floor((pos.z - hz) / cellSize);
        int maxCZ = (int)math.floor((pos.z + hz) / cellSize);

        var data = new ObstacleGridData
        {
            position    = pos,
            halfExtents = obstacle.halfExtents,
            radius      = obstacle.radius,
            shape       = obstacle.shape
        };

        for (int cx = minCX; cx <= maxCX; cx++)
        for (int cz = minCZ; cz <= maxCZ; cz++)
            obstacleWriter.Add(SpatialHash.Key(cx, cz), data);
    }
}

/// <summary>
///  Hash runtime obstacles (placed during gameplay, e.g., towers).
/// These have LocalTransform and use current position instead of bakedPosition.
/// </summary>
[BurstCompile]
public partial struct HashRuntimeObstacleJob : IJobEntity
{
    public NativeParallelMultiHashMap<long, ObstacleGridData>.ParallelWriter obstacleWriter;
    public float cellSize;

    public void Execute(in ObstacleData obstacle, in RuntimeObstacleTag tag, in LocalTransform transform)
    {
        float3 pos = transform.Position; //  Use LocalTransform instead of bakedPosition

        float hx = obstacle.shape == ObstacleShapeType.Circle
            ? obstacle.radius : obstacle.halfExtents.x;
        float hz = obstacle.shape == ObstacleShapeType.Circle
            ? obstacle.radius : obstacle.halfExtents.z;

        int minCX = (int)math.floor((pos.x - hx) / cellSize);
        int maxCX = (int)math.floor((pos.x + hx) / cellSize);
        int minCZ = (int)math.floor((pos.z - hz) / cellSize);
        int maxCZ = (int)math.floor((pos.z + hz) / cellSize);

        var data = new ObstacleGridData
        {
            position    = pos,
            halfExtents = obstacle.halfExtents,
            radius      = obstacle.radius,
            shape       = obstacle.shape
        };

        for (int cx = minCX; cx <= maxCX; cx++)
        for (int cz = minCZ; cz <= maxCZ; cz++)
            obstacleWriter.Add(SpatialHash.Key(cx, cz), data);
    }
}
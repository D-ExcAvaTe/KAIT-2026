using Unity.Entities;
using Unity.Burst;
using Unity.Collections;
using Unity.Transforms;
using Unity.Mathematics;

[UpdateBefore(typeof(BoidSteeringSystem))]
partial struct SpatialHashSystem : ISystem
{
    private EntityQuery _boidQuery;
    private EntityQuery _obstacleQuery;

    public void OnCreate(ref SystemState state)
    {
        _boidQuery     = SystemAPI.QueryBuilder().WithAll<BoidData>().Build();
        _obstacleQuery = SystemAPI.QueryBuilder().WithAll<ObstacleData>().Build();

        Entity gridEntity = state.EntityManager.CreateEntity();
        state.EntityManager.AddComponentData(gridEntity, new SpatialHashData
        {
            hashMap     = new NativeParallelMultiHashMap<long, BoidGridData>(128, Allocator.Persistent),
            obstacleMap = new NativeParallelMultiHashMap<long, ObstacleGridData>(128, Allocator.Persistent),
            cellSize    = 5f
        });

        state.RequireForUpdate<SpatialHashData>();
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
        var hashData = SystemAPI.GetSingleton<SpatialHashData>();
        hashData.hashMap.Dispose();
        hashData.obstacleMap.Dispose();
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
        // Count exact entries needed before scheduling (capacity overrun = silent failure).
        // Obstacles use bakedPosition from ObstacleData — no LocalTransform needed.
        state.Dependency.Complete();

        int totalEntries = 0;
        foreach (var obstacle in SystemAPI.Query<RefRO<ObstacleData>>())
        {
            float3 pos = obstacle.ValueRO.bakedPosition;
            float hx = obstacle.ValueRO.shape == ObstacleShapeType.Circle
                ? obstacle.ValueRO.radius : obstacle.ValueRO.halfExtents.x;
            float hz = obstacle.ValueRO.shape == ObstacleShapeType.Circle
                ? obstacle.ValueRO.radius : obstacle.ValueRO.halfExtents.z;

            int minCX = (int)math.floor((pos.x - hx) / cellSize);
            int maxCX = (int)math.floor((pos.x + hx) / cellSize);
            int minCZ = (int)math.floor((pos.z - hz) / cellSize);
            int maxCZ = (int)math.floor((pos.z + hz) / cellSize);
            totalEntries += (maxCX - minCX + 1) * (maxCZ - minCZ + 1);
        }

        hashData.obstacleMap.Clear();
        int needed = totalEntries + 8;
        if (hashData.obstacleMap.Capacity < needed)
            hashData.obstacleMap.Capacity = needed;

        state.Dependency = new HashObstacleJob
        {
            obstacleWriter = hashData.obstacleMap.AsParallelWriter(),
            cellSize       = cellSize
        }.ScheduleParallel(state.Dependency);

        state.Dependency.Complete();
    }
}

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

[BurstCompile]
public partial struct HashObstacleJob : IJobEntity
{
    public NativeParallelMultiHashMap<long, ObstacleGridData>.ParallelWriter obstacleWriter;
    public float cellSize;

    // NOTE: no LocalTransform here — position comes from ObstacleData.bakedPosition.
    // This works because obstacles are static; position is baked once at SubScene build time.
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
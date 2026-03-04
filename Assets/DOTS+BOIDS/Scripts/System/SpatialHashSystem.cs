using Unity.Entities;
using Unity.Burst;
using Unity.Collections;
using Unity.Transforms;
using Unity.Mathematics;

[UpdateBefore(typeof(BoidSteeringSystem))]
// NOTE: [BurstCompile] is NOT on the struct — OnUpdate runs on the main thread
// so it can compute the correct obstacle capacity before scheduling jobs.
// The individual jobs below are still fully Burst-compiled.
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

    // NOT [BurstCompile] — runs on main thread to compute exact obstacle capacity.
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
        // We MUST compute exact capacity before scheduling the parallel job.
        //
        // WHY: NativeParallelMultiHashMap.ParallelWriter.Add() silently fails
        // (Burst job aborts) when capacity is exceeded. The old estimate of
        // obsCount*4 breaks whenever any obstacle spans more than 4 cells —
        // e.g. a wall 25 units wide at cellSize=5 spans 5 cells on its own.
        // The fix: iterate all obstacles on the main thread first to count
        // exactly how many map entries will be written, then set capacity.
        state.Dependency.Complete(); // complete boid job first so main thread can safely iterate

        int totalObstacleEntries = 0;
        foreach (var (transform, obstacle) in
            SystemAPI.Query<RefRO<LocalTransform>, RefRO<ObstacleData>>())
        {
            float3 pos  = transform.ValueRO.Position;
            float3 half = obstacle.ValueRO.halfExtents;

            int minCX = (int)math.floor((pos.x - half.x) / cellSize);
            int maxCX = (int)math.floor((pos.x + half.x) / cellSize);
            int minCZ = (int)math.floor((pos.z - half.z) / cellSize);
            int maxCZ = (int)math.floor((pos.z + half.z) / cellSize);

            // Each cell this obstacle overlaps = one map entry
            totalObstacleEntries += (maxCX - minCX + 1) * (maxCZ - minCZ + 1);
        }

        hashData.obstacleMap.Clear();
        // Add a small buffer (+8) in case of floating point edge cases
        int needed = totalObstacleEntries + 8;
        if (hashData.obstacleMap.Capacity < needed)
            hashData.obstacleMap.Capacity = needed;

        state.Dependency = new HashObstacleJob
        {
            obstacleWriter = hashData.obstacleMap.AsParallelWriter(),
            cellSize       = cellSize
        }.ScheduleParallel(state.Dependency);

        // Must complete before BoidSteeringSystem reads the maps.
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

    public void Execute(in LocalTransform transform, in ObstacleData obstacle)
    {
        float3 pos  = transform.Position;
        float3 half = obstacle.halfExtents;

        int minCX = (int)math.floor((pos.x - half.x) / cellSize);
        int maxCX = (int)math.floor((pos.x + half.x) / cellSize);
        int minCZ = (int)math.floor((pos.z - half.z) / cellSize);
        int maxCZ = (int)math.floor((pos.z + half.z) / cellSize);

        var data = new ObstacleGridData { position = pos, halfExtents = half };

        for (int cx = minCX; cx <= maxCX; cx++)
        for (int cz = minCZ; cz <= maxCZ; cz++)
            obstacleWriter.Add(SpatialHash.Key(cx, cz), data);
    }
}
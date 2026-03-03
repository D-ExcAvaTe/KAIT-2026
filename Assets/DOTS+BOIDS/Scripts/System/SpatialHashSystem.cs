using Unity.Entities;
using Unity.Burst;
using Unity.Collections;
using Unity.Transforms;
using Unity.Mathematics;

[UpdateBefore(typeof(BoidSteeringSystem))]
[BurstCompile]
partial struct SpatialHashSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        Entity gridEntity = state.EntityManager.CreateEntity();
        state.EntityManager.AddComponentData(gridEntity, new SpatialHashData
        {
            hashMap     = new NativeParallelMultiHashMap<long, BoidGridData>(128, Allocator.Persistent),
            obstacleMap = new NativeParallelMultiHashMap<long, ObstacleGridData>(32,  Allocator.Persistent),
            // cellSize must be >= largest perception radius in BoidSettings (flockingRadius = 5f)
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

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        ref var hashData = ref SystemAPI.GetSingletonRW<SpatialHashData>().ValueRW;

        int boidCount = SystemAPI.QueryBuilder().WithAll<BoidData>().Build().CalculateEntityCount();
        hashData.hashMap.Clear();
        if (hashData.hashMap.Capacity < boidCount)
            hashData.hashMap.Capacity = boidCount;

        state.Dependency = new HashBoidsJob
        {
            hashMapWriter = hashData.hashMap.AsParallelWriter(),
            cellSize      = hashData.cellSize
        }.ScheduleParallel(state.Dependency);

        int obsCount = SystemAPI.QueryBuilder().WithAll<ObstacleData>().Build().CalculateEntityCount();
        hashData.obstacleMap.Clear();
        if (hashData.obstacleMap.Capacity < obsCount)
            hashData.obstacleMap.Capacity = obsCount;

        state.Dependency = new HashObstacleJob
        {
            obstacleWriter = hashData.obstacleMap.AsParallelWriter(),
            cellSize       = hashData.cellSize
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

    public void Execute(in LocalTransform transform, in ObstacleData obstacle)
    {
        long key = SpatialHash.Key(transform.Position.x, transform.Position.z, cellSize);
        obstacleWriter.Add(key, new ObstacleGridData
        {
            position    = transform.Position,
            halfExtents = obstacle.halfExtents
        });
    }
}

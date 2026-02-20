using Unity.Entities;
using Unity.Burst;
using Unity.Collections;
using Unity.Transforms;
using Unity.Mathematics;

[UpdateBefore(typeof(BoidSteeringSystem))]
[BurstCompile]
partial struct SpatialHashSystem : ISystem
{
    //[BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<SpatialHashData>();

        Entity gridEntity = state.EntityManager.CreateEntity();

        state.EntityManager.SetName(gridEntity, "SpatialHash_Singleton");

        state.EntityManager.AddComponentData(gridEntity, new SpatialHashData
        {
            hashMap = new NativeParallelMultiHashMap<int, BoidGridData>(0, Allocator.Persistent),
            obstacleMap = new NativeParallelMultiHashMap<int, ObstacleGridData>(0, Allocator.Persistent),
            cellSize = 2
        });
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

        int entityCount = SystemAPI.QueryBuilder().WithAll<BoidData>().Build().CalculateEntityCount();
        hashData.hashMap.Clear();

        if (hashData.hashMap.Capacity < entityCount) hashData.hashMap.Capacity = entityCount;

        new HashBoidsJob
        {
            hashMapWriter = hashData.hashMap.AsParallelWriter(),
            cellSize = hashData.cellSize
        }.ScheduleParallel();

        int obsCount = SystemAPI.QueryBuilder().WithAll<ObstacleData>().Build().CalculateEntityCount();
        hashData.obstacleMap.Clear();
        if (hashData.obstacleMap.Capacity < obsCount) hashData.obstacleMap.Capacity = obsCount;

        new HashObstacleJob
        {
            obstacleWriter = hashData.obstacleMap.AsParallelWriter(),
            cellSize = hashData.cellSize
        }.ScheduleParallel();
    }

}

[BurstCompile]
public partial struct HashBoidsJob : IJobEntity
{
    public NativeParallelMultiHashMap<int, BoidGridData>.ParallelWriter hashMapWriter;
    public float cellSize;

    public void Execute(Entity entity, in LocalTransform transform, in BoidData boid)
    {
        int cellX = (int)math.floor(transform.Position.x / cellSize);
        int cellZ = (int)math.floor(transform.Position.z / cellSize);

        int hashID = (cellX * 73856093) ^ (cellZ * 83492791);

        hashMapWriter.Add(hashID, new BoidGridData
        {
            entity = entity,
            position = transform.Position,
            velocity = boid.velocity
        });
    }
}


[BurstCompile]
public partial struct HashObstacleJob : IJobEntity
{
    public NativeParallelMultiHashMap<int, ObstacleGridData>.ParallelWriter obstacleWriter;
    public float cellSize;

    public void Execute(LocalTransform transform, in ObstacleData obstacle)
    {
        int cellX = (int)math.floor(transform.Position.x / cellSize);
        int cellZ = (int)math.floor(transform.Position.z / cellSize);

        int hashID = (cellX * 73856093) ^ (cellZ * 83492791);

        obstacleWriter.Add(hashID, new ObstacleGridData
        {
            position = transform.Position,
            radius = obstacle.radius
        });
    }
}

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public struct BoidGridData
{
    public Entity entity;
    public float3 position;
    public float3 velocity;
}

public struct ObstacleGridData
{
    public float3 position;
    public float radius;
}

public struct SpatialHashData : IComponentData
{
    public NativeParallelMultiHashMap<int, BoidGridData> hashMap;
    public NativeParallelMultiHashMap<int, ObstacleGridData> obstacleMap;
    public float cellSize;
}

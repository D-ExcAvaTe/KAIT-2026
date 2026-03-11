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
    public float3            position;
    public float3            halfExtents; // Rectangle Obstacle
    public float             radius;      // Circle Obstacle
    public ObstacleShapeType shape;
}

public struct SpatialHashData : IComponentData
{
    public NativeParallelMultiHashMap<long, BoidGridData>     hashMap;
    public NativeParallelMultiHashMap<long, ObstacleGridData> obstacleMap;
    public float cellSize;
}

public static class SpatialHash
{
    public static long Key(int cellX, int cellZ)
        => ((long)cellX << 32) | (uint)cellZ;

    public static long Key(float x, float z, float cellSize)
        => Key((int)math.floor(x / cellSize), (int)math.floor(z / cellSize));
}

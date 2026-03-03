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
    public float3 halfExtents;
}

public struct SpatialHashData : IComponentData
{
    // Key is long, not int.
    // We bit-pack cellX into the top 32 bits and cellZ into the bottom 32 bits:
    //   key = ((long)cellX << 32) | (uint)cellZ
    // This makes every cell's key globally unique — zero hash collisions possible.
    public NativeParallelMultiHashMap<long, BoidGridData> hashMap;
    public NativeParallelMultiHashMap<long, ObstacleGridData> obstacleMap;
    public float cellSize;
}

// Shared utility so the same key formula is used identically everywhere.
public static class SpatialHash
{
    public static long Key(int cellX, int cellZ)
    {
        // Shift cellX into the upper 32 bits, cellZ into the lower 32 bits.
        // (uint)cellZ handles negative Z correctly via two's complement.
        return ((long)cellX << 32) | (uint)cellZ;
    }

    public static long Key(float x, float z, float cellSize)
    {
        int cx = (int)math.floor(x / cellSize);
        int cz = (int)math.floor(z / cellSize);
        return Key(cx, cz);
    }
}

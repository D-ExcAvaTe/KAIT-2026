using System;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public struct GridData : IComponentData, IDisposable
{
    public NativeArray<int2> GridPos;
    public float TileSize;
    public int2 GridSize;
    public byte ObstacleLayer;

    public int TileCount => GridPos.Length;
    
    public void Dispose()
    {
        GridPos.Dispose();
    }
}
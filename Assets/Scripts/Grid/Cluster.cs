using System;
using Unity.Collections;
using Unity.Mathematics;

public struct Cluster : IDisposable
{
    public int ID;
    public NativeArray<GridTile> Tiles;
    public NativeParallelHashMap<GridTile, Node> Nodes;
    public Boundaries Bounds;

    public Cluster(int id, int tileCount, Boundaries bounds)
    {
        ID = id;
        Bounds = bounds;
        Tiles = new NativeArray<GridTile>(tileCount, Allocator.Persistent);
        Nodes = new NativeParallelHashMap<GridTile, Node>(tileCount, Allocator.Persistent);
    }

    public int2 Center()
    {
        return new int2(Bounds.TopRightTile.x / 2, Bounds.TopRightTile.y / 2);
    }

    public void Dispose()
    {
        Tiles.Dispose();
        Nodes.Dispose();
    }
}

public struct Boundaries
{
    public int2 BottomLeftTile;
    public int2 TopRightTile;

    public bool Contains(int2 point)
    {
        return point.x >= BottomLeftTile.x && point.x <= TopRightTile.x 
            && point.y >= BottomLeftTile.y && point.y <= TopRightTile.y;
    }

    public bool Contains(GridTile tile)
    {
        return Contains(tile.GridPos);
    }
}
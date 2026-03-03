using System;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public struct GridData : IComponentData, IDisposable
{
    public NativeArray<GridTile> Tiles;
    public NativeHashMap<GridTile, Node> TileToNode;
    public NativeArray<Cluster> Clusters;
    public NativeArray<Node> Nodes => TileToNode.GetValueArray(Allocator.Temp);
    
    public void Dispose()
    {
        Tiles.Dispose();
        TileToNode.Dispose();
        Clusters.Dispose();
    }
}

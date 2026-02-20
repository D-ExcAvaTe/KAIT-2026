using System;
using Unity.Collections;
using Unity.Entities;

public struct GridData : IComponentData, IDisposable
{
    public NativeHashMap<GridTile, Node> Nodes;
    public NativeArray<GridTile> Tiles;
    public NativeArray<Cluster> Clusters;
    
    public void Dispose()
    {
        Nodes.Dispose();
        Tiles.Dispose();
        Clusters.Dispose();
    }
}
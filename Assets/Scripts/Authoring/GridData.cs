using System;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

public struct GridData : IComponentData, IDisposable
{
    public NativeHashMap<GridTile, Node> TileToNode;
    public NativeHashMap<int2, Node> GridPosToNode;
    // public NativeArray<Cluster> Clusters;
    
    public NativeArray<GridTile> Tiles => TileToNode.GetKeyArray(Allocator.Temp);
    public NativeArray<Node> Nodes => TileToNode.GetValueArray(Allocator.Temp);
    
    public void Dispose()
    {
        TileToNode.Dispose();
        // Clusters.Dispose();
    }
}

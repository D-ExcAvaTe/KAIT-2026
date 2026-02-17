using Unity.Collections;

public struct Cluster
{
    public int ID;
    public NativeArray<GridTile> Tiles;
    public NativeParallelHashMap<GridTile, Node> Nodes;
}
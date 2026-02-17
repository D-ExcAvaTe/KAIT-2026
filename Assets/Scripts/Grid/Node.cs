using Unity.Collections;

public struct Node
{
    public int ID;
    public GridTile Pos;
    public NativeArray<Link> Links;
    public int ChildNodeID;
}
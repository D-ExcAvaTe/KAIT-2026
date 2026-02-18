using Unity.Collections;
using Unity.Mathematics;

public struct Node
{
    public int ID;
    public byte Cost;
    public int2 GridPos;
    public NativeArray<Link> Links;
    public int ChildNodeID;
}
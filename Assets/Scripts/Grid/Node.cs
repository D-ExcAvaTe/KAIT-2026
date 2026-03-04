using System;
using Unity.Collections;
using Unity.Mathematics;

public struct Node
{
    public int ID;
    public byte Cost;
    public Int16 BestCost;
    public float3 FlowDir;
    public int2 GridPos;
    public int ChildNodeID;
}
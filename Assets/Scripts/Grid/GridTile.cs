using System;
using Unity.Mathematics;

public struct GridTile : IEquatable<GridTile>
{
    public int2 GridPos;
    public bool IsValid;

    public GridTile(int2 gridPos)
    {
        GridPos = gridPos;
        IsValid = true;
    }

    public GridTile(int x, int y)
    {
        GridPos = new int2(x, y);
        IsValid = true;
    }

    public bool Equals(GridTile other)
    {
        return GridPos.Equals(other.GridPos);
    }
    
    // public override bool Equals(object obj)
    // {
    //     return obj is GridTile other && Equals(other);
    // }

    public override int GetHashCode()
    {
        return HashCode.Combine(GridPos);
    }
}
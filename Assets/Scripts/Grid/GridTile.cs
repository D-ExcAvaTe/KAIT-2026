using System;
using Unity.Mathematics;

public struct GridTile : IEquatable<GridTile>
{
    public int2 GridPos;
    public byte Cost;

    public bool Equals(GridTile other)
    {
        return GridPos.Equals(other.GridPos) && Cost == other.Cost;
    }

    public override bool Equals(object obj)
    {
        return obj is GridTile other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(GridPos, Cost);
    }
}
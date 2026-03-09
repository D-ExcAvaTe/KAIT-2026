public struct Link
{
    public Node Start;
    public Node End;
    public LinkType Type;
    public float Weight;
}

public enum LinkType
{
    INTRA,
    INTER
}

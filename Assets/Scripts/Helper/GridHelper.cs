using Unity.Mathematics;

public static class GridHelper
{
    public static float3 GridToWorld(int2 gridPos, int tileSize, int2 gridSize)
    {
        float3 worldPos = new float3(
            gridPos.x * tileSize - (gridSize.x / 2f),
            1,
            gridPos.y * tileSize - (gridSize.y / 2f)
        );
        return worldPos;
    }

    public static int2 WorldToGrid(float3 worldPos, int tileSize, int2 gridSize)
    {
        float3 bottomLeft = GridToWorld(new int2(0, 0), tileSize, gridSize);
        
        float percentX = math.abs(worldPos.x - bottomLeft.x);
        float percentY = math.abs(worldPos.y - bottomLeft.y);
        
        return new int2((int)(percentX * gridSize.x), (int)(percentY * gridSize.y));
    }
    
}
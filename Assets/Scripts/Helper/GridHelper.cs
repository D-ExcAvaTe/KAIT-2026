using Unity.Mathematics;
using UnityEngine;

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
        float3 topRight = GridToWorld(new int2(gridSize.x, gridSize.y), tileSize, gridSize);
        
        float spanX = topRight.x - bottomLeft.x;
        float spanY = topRight.y - bottomLeft.y;
        
        float percentX = math.abs(worldPos.x - bottomLeft.x) / spanX;
        float percentY = math.abs(worldPos.y - bottomLeft.y) / spanY;
        
        return new int2((int)(percentX * gridSize.x), (int)(percentY * gridSize.y));
    }
    
}
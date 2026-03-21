using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;


public static class GridHelper
{
    public static float3 GridToWorld(int2 gridPos, GridData gridData)
    {
        float tileSize = gridData.TileSize;
        int2 gridSize = gridData.GridSize;
        
        float3 worldPos = new float3(
            gridPos.x * tileSize - (gridSize.x * tileSize / 2f),
            1,
            gridPos.y * tileSize - (gridSize.y * tileSize / 2f)
        );
        return worldPos;
    }
    
    public static float3 GridToWorld(int2 gridPos, GridSettingsSO settings)
    {
        GridData data = new GridData()
        {
            TileSize = settings.TileSize,
            GridSize = settings.Size,
        };
        return GridToWorld(gridPos, data);
    }
    
    public static float3 GridToWorld(Vector2Int gridPos, GridSettingsSO settings)
    {
        return GridToWorld(new int2(gridPos.x, gridPos.y), settings);
    }

    public static float3 GridToWorld(Vector2Int gridPos, float tileSize, Vector2Int gridSize)
    {
        GridData data = new GridData()
        {
            TileSize = tileSize,
            GridSize = new int2(gridSize.x, gridSize.y),
        };
        
        int2 grid = new int2(gridPos.x, gridPos.y);
        
        return GridToWorld(grid, data);
    }
    
    public static float3 GridToWorld(Vector2 gridPos, GridSettingsSO settings)
    {
        return GridToWorld(new int2((int)gridPos.x, (int)gridPos.y), settings);
    }

    public static bool TryWorldToGrid(float3 worldPos, GridData gridData, out int2 gridPos)
    {
        gridPos = new int2();
        
        int2 gridSize = gridData.GridSize;
        
        float3 bottomLeft = GridToWorld(new int2(0, 0), gridData);
        float3 topRight = GridToWorld(new int2(gridSize.x, gridSize.y), gridData);
        
        float spanX = topRight.x - bottomLeft.x;
        float spanY = topRight.z - bottomLeft.z;
        
        float percentX = math.abs(worldPos.x - bottomLeft.x) / spanX;
        float percentY = math.abs(worldPos.z - bottomLeft.z) / spanY;

        if (percentX > 1f && percentY > 1f) return false;
        
        gridPos = new int2((int)math.round(percentX * gridSize.x), (int)math.round(percentY * gridSize.y)); 
        return true;
    }

    public static bool IsInsideGrid(int2 gridPos, int2 gridSize)
    {
        return gridPos.x >= 0 && gridPos.x < gridSize.x &&
               gridPos.y >= 0 && gridPos.y < gridSize.y;
    }
}
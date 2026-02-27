using Unity.Mathematics;


public static class GridHelper
{
    public static float3 GridToWorld(int2 gridPos, GridSettings gridSettings)
    {
        int tileSize = gridSettings.TileSize;
        int2 gridSize = gridSettings.Size;
        
        float3 worldPos = new float3(
            gridPos.x * tileSize - (gridSize.x / 2f),
            1,
            gridPos.y * tileSize - (gridSize.y / 2f)
        );
        return worldPos;
    }

    public static bool TryWorldToGrid(float3 worldPos, GridSettings settings, out int2 gridPos)
    {
        int tileSize = settings.TileSize;
        int2 gridSize = settings.Size;
        gridPos = new int2();
        
        float3 bottomLeft = GridToWorld(new int2(0, 0), settings);
        float3 topRight = GridToWorld(new int2(gridSize.x, gridSize.y), settings);
        
        float spanX = topRight.x - bottomLeft.x;
        float spanY = topRight.z - bottomLeft.z;
        
        float percentX = math.abs(worldPos.x - bottomLeft.x) / spanX;
        float percentY = math.abs(worldPos.z - bottomLeft.z) / spanY;

        if (percentX > 1f && percentY > 1f) return false;
        
        gridPos = new int2((int)(percentX * gridSize.x), (int)(percentY * gridSize.y)); 
        return true;
    }
    
}
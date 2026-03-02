using Unity.Collections;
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

    public static bool IsInsideGrid(int2 gridPos, GridSettings gridSettings)
    {
        return gridPos.x >= 0 && gridPos.x <= gridSettings.Size.x &&
               gridPos.y >= 0 && gridPos.y <= gridSettings.Size.y;
    }

    public static NativeArray<GridTile> GetAllNeighbors(GridTile tile, GridSettings gridSettings)
    {
        int index = 0;
        NativeArray<GridTile> neighbors = new NativeArray<GridTile>(8, Allocator.Persistent);
        for (int y = -1; y <= 1; y++)
        {
            for (int x = -1; x <= 1; x++)
            {
                if (x == 0 && y == 0) continue;
                int2 gridPos = new int2(x + tile.GridPos.x, y + tile.GridPos.y);

                if (!IsInsideGrid(gridPos, gridSettings))
                {
                    index++;
                    continue;
                }
                neighbors[index] = new GridTile(gridPos);
                index++;
            }
        }

        return neighbors;
    }
}
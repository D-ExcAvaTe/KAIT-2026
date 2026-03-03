using Unity.Collections;
using Unity.Mathematics;


public static class GridHelper
{
    private static readonly int2 North = new int2(0, 1);
    private static readonly int2 East = new int2(1, 0);
    private static readonly int2 South = new int2(0, -1);
    private static readonly int2 West = new int2(-1, 0);

    private static readonly NativeList<int2> CARDINALS = new NativeList<int2>(4, Allocator.Persistent)
    {
        new int2(0, 1),
        new int2(1, 0),
        new int2(0, -1),
        new int2(-1, 0),
    };

    public static void Dispose()
    {
        CARDINALS.Dispose();
    }
    
    public static float3 GridToWorld(int2 gridPos, GridSettings gridSettings)
    {
        float tileSize = gridSettings.TileSize;
        int2 gridSize = gridSettings.Size;
        
        float3 worldPos = new float3(
            gridPos.x * tileSize - (gridSize.x * tileSize / 2f),
            1,
            gridPos.y * tileSize - (gridSize.y * tileSize / 2f)
        );
        return worldPos;
    }

    public static bool TryWorldToGrid(float3 worldPos, GridSettings settings, out int2 gridPos)
    {
        float tileSize = settings.TileSize;
        int2 gridSize = settings.Size;
        gridPos = new int2();
        
        float3 bottomLeft = GridToWorld(new int2(0, 0), settings);
        float3 topRight = GridToWorld(new int2(gridSize.x, gridSize.y), settings);
        
        float spanX = topRight.x - bottomLeft.x;
        float spanY = topRight.z - bottomLeft.z;
        
        float percentX = math.abs(worldPos.x - bottomLeft.x) / spanX;
        float percentY = math.abs(worldPos.z - bottomLeft.z) / spanY;

        if (percentX > 1f && percentY > 1f) return false;
        
        gridPos = new int2((int)math.floor(percentX * gridSize.x), (int)math.floor(percentY * gridSize.y)); 
        return true;
    }

    private static bool IsInsideGrid(int2 gridPos, GridSettings gridSettings)
    {
        return gridPos.x >= 0 && gridPos.x <= gridSettings.Size.x &&
               gridPos.y >= 0 && gridPos.y <= gridSettings.Size.y;
    }
    
    public static NativeArray<GridTile> GetCardinalNeighbors(GridTile tile, GridSettings gridSettings)
    {
        NativeArray<GridTile> neighbors = new NativeArray<GridTile>(4, Allocator.Persistent);

        for (int i = 0; i < CARDINALS.Length; i++)
        {
            int2 gridPos = tile.GridPos + CARDINALS[i];
            if (IsInsideGrid(gridPos, gridSettings))
            {
                neighbors[i] = new GridTile(gridPos);
            }
        }
        
        return neighbors;
        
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
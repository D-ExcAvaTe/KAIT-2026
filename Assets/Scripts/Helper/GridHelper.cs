using Unity.Burst;
using Unity.Collections;
using Unity.Mathematics;


[BurstCompile]
public static class GridHelper
{
    private static readonly int2[] CARDINALS_DIR = new int2[]
    {
        new int2(0, 1),
        new int2(1, 0),
        new int2(0, -1),
        new int2(-1, 0),
    };
    
    [BurstCompile]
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

    [BurstCompile]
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

    [BurstCompile]
    public static bool IsInsideGrid(int2 gridPos, int2 gridSize)
    {
        return gridPos.x >= 0 && gridPos.x < gridSize.x &&
               gridPos.y >= 0 && gridPos.y < gridSize.y;
    }
    
    public static void GetCardinalNeighbors(int2 gridPos, int2 gridSize, ref NativeArray<int2> neighbors)
    {
        for (int i = 0; i < CARDINALS_DIR.Length; i++)
        {
            int2 neighborPos = gridPos + CARDINALS_DIR[i];
            if (IsInsideGrid(neighborPos, gridSize))
            {
                neighbors[i] = neighborPos;
            }
        }
    }
}
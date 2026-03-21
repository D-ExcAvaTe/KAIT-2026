using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using Unity.Physics.Authoring;
using UnityEngine;

partial struct GridSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GridEntity>();
        state.RequireForUpdate<GridSettings>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        RefRW<GridEntity> grid = SystemAPI.GetSingletonRW<GridEntity>();
        
        if (grid.ValueRO.IsGenerated) return;

        GridSettings settings = SystemAPI.GetSingleton<GridSettings>();
        GridData gridData = GenerateGrid(in settings);

        if (SystemAPI.HasSingleton<GridData>())
        {
            SystemAPI.SetSingleton(gridData);
        }
        else
        {
            state.EntityManager.CreateSingleton(gridData);
        }
        
        grid.ValueRW.IsGenerated = true;
        Debug.Log("Grid Created");
    }

    [BurstCompile]
    public void OnDestroy(ref SystemState state)
    {
        if (!SystemAPI.HasSingleton<GridData>()) return;
        
        GridData gridData = SystemAPI.GetSingleton<GridData>();
        gridData.Dispose();
    }

    [BurstCompile]
    private GridData GenerateGrid(in GridSettings settings)
    {
        int w = settings.Size.x;
        int l = settings.Size.y;

        GridData gridData = new GridData()
        {
            GridPos = new NativeArray<int2>(w * l, Allocator.Persistent),
            GridSize = new int2(w, l),
            TileSize = settings.TileSize,
            ObstacleLayer =  settings.ObstacleLayer,
        };
        
        for (int y = 0; y < l; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int2 pos = new int2(x, y);
                int index = w * y + x;
                
                gridData.GridPos[index] = pos;
            }
        }

        return gridData;
    }
}
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

class GridDataSingleton : MonoBehaviour
{
    // Grid Settings
    public int2 Size;
    public float TileSize;
    public LayerMask ObstacleLayer;
    public bool ShowGrid;
}

class GridDataSingletonBaker : Baker<GridDataSingleton>
{
    public override void Bake(GridDataSingleton authoring)
    {
        Entity e = GetEntity(TransformUsageFlags.Renderable);

        AddComponent(e, new GridEntity()
        {
            IsGenerated = false
        });
        
        AddComponent(e, new GridSettings()
        {
            Size = authoring.Size,
            TileSize = authoring.TileSize,
            ObstacleLayer = (byte)math.round(math.log2(authoring.ObstacleLayer.value)),
            ShowGrid = authoring.ShowGrid,
        });
        
        AddComponent(e, new FlowFieldTrigger());
    }
}

public struct GridEntity : IComponentData
{
    public bool IsGenerated;
}

public struct GridSettings : IComponentData
{
    public int2 Size;
    public float TileSize;
    public byte ObstacleLayer;
    public bool ShowGrid;
}

public struct FlowFieldTrigger : IComponentData, IEnableableComponent { }

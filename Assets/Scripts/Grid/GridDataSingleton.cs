using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Serialization;

class GridDataSingleton : MonoBehaviour
{
    // Grid Settings
    public float2 Size;
    public int TileSize;
    public float ClusterFactor;
    public int ObstacleLayer;
}

class GridDataSingletonBaker : Baker<GridDataSingleton>
{
    public override void Bake(GridDataSingleton authoring)
    {
        Entity e = GetEntity(TransformUsageFlags.Renderable);

        AddComponent(e, new GridEntity());
        
        AddComponent(e, new GridSettings()
        {
            Size = authoring.Size,
            TileSize = authoring.TileSize,
            ClusterFactor = authoring.ClusterFactor,
            ObstacleLayer = authoring.ObstacleLayer,
        });
    }
}

// Tag component
public struct GridEntity : IComponentData {}

public struct GridSettings : IComponentData
{
    public float2 Size;
    public int TileSize;
    public float ClusterFactor;
    public int ObstacleLayer;
}



using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

class GridDataSingleton : MonoBehaviour
{
    // Grid Settings
    public float2 Size;
    public int TileSize;
    public float SectorFactor;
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
            SectorFactor = authoring.SectorFactor,
            ObstacleLayer = authoring.ObstacleLayer,
        });
        
        AddComponent(e, new GridData()
        {
            Clusters = new NativeArray<Cluster>(),
            Nodes = new NativeParallelHashMap<GridTile, Node>()
        });
    }
}

// Tag component
public struct GridEntity : IComponentData {}

public struct GridSettings : IComponentData
{
    public float2 Size;
    public int TileSize;
    public float SectorFactor;
    public int ObstacleLayer;
}

public struct GridData : IComponentData
{
    public NativeParallelHashMap<GridTile, Node> Nodes;
    public NativeArray<Cluster> Clusters;
}



using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

class GridDataSingleton : MonoBehaviour
{
    public GridSettingsSO SettingsSO;
    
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
                Size = authoring.SettingsSO.Size,
                TileSize = authoring.SettingsSO.TileSize,
                ObstacleLayer = (byte)math.round(math.log2(authoring.SettingsSO.ObstacleLayer.value)),
            });
        }
    }
}

public struct GridSettings : IComponentData
{
    public int2 Size;
    public float TileSize;
    public byte ObstacleLayer;
}

public struct GridEntity : IComponentData
{
    public bool IsGenerated;
}
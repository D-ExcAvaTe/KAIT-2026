using Unity.Entities;
using UnityEngine;

public class ObstacleAuthoring : MonoBehaviour
{
    public float obstacleRadius = 1f;

    public class Baker : Baker<ObstacleAuthoring>
    {
        public override void Bake(ObstacleAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.Dynamic);

            AddComponent(entity, new ObstacleData
            {
                radius = authoring.obstacleRadius
            });
        }
    }
}

public struct ObstacleData : IComponentData
{
    public float radius;
}
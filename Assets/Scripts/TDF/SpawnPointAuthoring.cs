using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class SpawnPointAuthoring : MonoBehaviour
{
    class Baker : Baker<SpawnPointAuthoring>
    {
        public override void Bake(SpawnPointAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.None);
            AddComponent(entity, new SpawnPoint
            {
                Position = authoring.transform.position,
            });
        }
    }
}

public struct SpawnPoint : IComponentData
{
    public float3 Position;
}

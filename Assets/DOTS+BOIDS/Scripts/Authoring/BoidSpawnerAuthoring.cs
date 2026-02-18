using Unity.Entities;
using UnityEngine;

public class BoidSpawnerAuthoring : MonoBehaviour
{
    public GameObject boidPrefab;
    public float spawnInterval;


    public class Baker : Baker<BoidSpawnerAuthoring>
    {

        public override void Bake(BoidSpawnerAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(entity, new BoidSpawner
            {
                prefab = GetEntity(authoring.boidPrefab, TransformUsageFlags.Dynamic),
                timerMax = authoring.spawnInterval,
                timer = 0
            });
        }
    }

}


public struct BoidSpawner : IComponentData
{
    public Entity prefab;
    public float timer;
    public float timerMax;

}
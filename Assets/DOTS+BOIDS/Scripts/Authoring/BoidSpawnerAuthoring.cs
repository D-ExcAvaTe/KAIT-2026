using Unity.Entities;
using UnityEngine;

public class BoidSpawnerAuthoring : MonoBehaviour
{
    public GameObject boidPrefab;

    public BoidSpawnerSettings settings;

    public class Baker : Baker<BoidSpawnerAuthoring>
    {

        public override void Bake(BoidSpawnerAuthoring authoring)
        {
            if (authoring == null) return;
            
            Entity entity = GetEntity(TransformUsageFlags.Dynamic);
            
            AddComponent(entity, new BoidSpawner
            {
                prefab = GetEntity(authoring.boidPrefab, TransformUsageFlags.Dynamic),

                timerMax = authoring.settings.spawnInterval,
                timer = authoring.settings.spawnInterval,

                spawnRadius = authoring.settings.spawnRadius,
                spawnCountMin = authoring.settings.spawnCountMin,
                spawnCountMax = authoring.settings.spawnCountMax,

                randomYaw = authoring.settings.randomYaw,
                fixedYawAngle = authoring.settings.fixedYawAngle,
                randomYawMin = authoring.settings.randomYawMin,
                randomYawMax = authoring.settings.randomYawMax
            });

        }
    }

}


public struct BoidSpawner : IComponentData
{
    public Entity prefab;

    public float timer;
    public float timerMax;

    public float spawnRadius;
    public int spawnCountMin;
    public int spawnCountMax;

    public bool randomYaw;
    public float fixedYawAngle;
    public float randomYawMin;
    public float randomYawMax;
    
    
}
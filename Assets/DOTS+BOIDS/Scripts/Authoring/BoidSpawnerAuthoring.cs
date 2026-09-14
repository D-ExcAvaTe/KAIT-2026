using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class BoidSpawnerAuthoring : MonoBehaviour
{
    public GameObject boidPrefab;
    public BoidSpawnerSettings settings;

    public class Baker : Baker<BoidSpawnerAuthoring>
    {
        public override void Bake(BoidSpawnerAuthoring authoring)
        {
            if (authoring.boidPrefab == null || authoring.settings == null) return;

            Entity entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(entity, new BoidSpawner
            {
                prefab      = GetEntity(authoring.boidPrefab, TransformUsageFlags.Dynamic),
                spawnCount  = authoring.settings.spawnCount,
                spawnRadius = authoring.settings.spawnRadius,
                fixedYaw    = authoring.settings.fixedYaw,
                yawMin      = authoring.settings.yawMin,
                yawMax      = authoring.settings.yawMax,
                randomSeed  = 12345u,
                hasSpawned  = false
            });
        }
    }
}

public struct BoidSpawner : IComponentData
{
    public Entity prefab;
    public int    spawnCount;
    public float  spawnRadius; // 0 = all spawn at exact spawner position
    public bool   fixedYaw;
    public float  yawMin;
    public float  yawMax;
    public uint   randomSeed;
    public bool   hasSpawned;  // flips to true after first frame, never spawns again
}

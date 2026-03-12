using Unity.Burst;
using Unity.Entities;
using Unity.Transforms;
using Unity.Mathematics;

// Runs once per spawner: spawns all boids in one frame then never runs again.
[BurstCompile]
partial struct BoidSpawnerSystem : ISystem
{
    private Random _random;

    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        _random = Random.CreateFromIndex(12345u);
        state.RequireForUpdate<BoidSpawner>();
        state.RequireForUpdate<BoidConfig>();

        CreateConfigSingleton(ref state);
    }

    [BurstCompile]
    private void CreateConfigSingleton(ref SystemState state)
    {
        var ecb = new EntityCommandBuffer();
        foreach (var (config, entity) in SystemAPI.Query<RefRO<BoidConfig>>().WithEntityAccess())
        {
            if (SystemAPI.HasSingleton<BoidConfig>())
            {
                ecb.DestroyEntity(entity);
                continue;
            }
            
            state.EntityManager.CreateSingleton(config.ValueRO);
        }
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        foreach (var (spawner, transform)
            in SystemAPI.Query<RefRW<BoidSpawner>, RefRO<LocalTransform>>())
        {
            // One-shot: skip if already spawned
            if (spawner.ValueRO.hasSpawned) continue;
            spawner.ValueRW.hasSpawned = true;

            float3 origin = transform.ValueRO.Position;

            for (int i = 0; i < spawner.ValueRO.spawnCount; i++)
            {
                // Random position within circle of spawnRadius.
                // If spawnRadius == 0, all boids spawn at origin.
                float3 spawnPos = origin;
                if (spawner.ValueRO.spawnRadius > 0f)
                {
                    float2 circle = _random.NextFloat2Direction()
                                  * _random.NextFloat(0f, spawner.ValueRO.spawnRadius);
                    spawnPos += new float3(circle.x, 0f, circle.y);
                }

                // Facing direction
                float yaw = spawner.ValueRO.fixedYaw
                    ? spawner.ValueRO.yawMin  // yawMin doubles as the fixed angle
                    : _random.NextFloat(spawner.ValueRO.yawMin, spawner.ValueRO.yawMax);

                Entity boid = state.EntityManager.Instantiate(spawner.ValueRO.prefab);
                SystemAPI.GetComponentRW<LocalTransform>(boid).ValueRW = LocalTransform.FromPositionRotation(
                    spawnPos,
                    quaternion.RotateY(math.radians(yaw))
                );
            }
        }
    }
}

using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using Unity.Mathematics;

// Runs once per spawner: spawns all boids in one frame then never runs again.
[BurstCompile]
[UpdateAfter(typeof(BoidsExperimentRunnerSystem))]
partial struct BoidSpawnerSystem : ISystem
{
    private Random _random;

    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        _random = Random.CreateFromIndex(12345u);
        state.RequireForUpdate<BoidSpawner>();
        state.RequireForUpdate<BoidConfig>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        bool experimentWorld = SystemAPI.HasSingleton<BoidsExperimentRunState>();
        EntityCommandBuffer ecb = new EntityCommandBuffer(Allocator.Temp);
        foreach (var (spawner, transform)
            in SystemAPI.Query<RefRW<BoidSpawner>, RefRO<LocalTransform>>())
        {
            // One-shot: skip if already spawned
            if (spawner.ValueRO.hasSpawned) continue;
            spawner.ValueRW.hasSpawned = true;

            // The experiment runner replaces this seed before every trial.
            // Resetting the local PRNG here makes spawn positions and yaw values
            // identical for every configuration sharing a run index.
            _random = Random.CreateFromIndex(spawner.ValueRO.randomSeed == 0
                ? 12345u
                : spawner.ValueRO.randomSeed);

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

                Entity boid = ecb.Instantiate(spawner.ValueRO.prefab);
                ecb.SetComponent(boid, LocalTransform.FromPositionRotation(
                    spawnPos,
                    quaternion.RotateY(math.radians(yaw))
                ));

                // This tag is inert during normal gameplay and gives the
                // experiment reset system an exact ownership boundary.
                if (experimentWorld)
                    ecb.AddComponent<BoidsExperimentAgentTag>(boid);
            }
        }

        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }
}

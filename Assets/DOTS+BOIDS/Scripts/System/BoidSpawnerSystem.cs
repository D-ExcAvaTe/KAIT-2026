using Unity.Burst;
using Unity.Entities;
using Unity.Transforms;
using Unity.Mathematics;

[BurstCompile]
partial struct BoidSpawnerSystem : ISystem
{
    private Unity.Mathematics.Random _random;

    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        _random = Unity.Mathematics.Random.CreateFromIndex(1);
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        float deltaTime = SystemAPI.Time.DeltaTime;

        foreach (var (spawner, transform)
                 in SystemAPI.Query<RefRW<BoidSpawner>, RefRO<LocalTransform>>())
        {
            spawner.ValueRW.timer -= deltaTime;

            if (spawner.ValueRO.timer <= 0f)
            {
                spawner.ValueRW.timer = spawner.ValueRO.timerMax;

                int spawnCount = _random.NextInt(
                    spawner.ValueRO.spawnCountMin,
                    spawner.ValueRO.spawnCountMax + 1);

                for (int i = 0; i < spawnCount; i++)
                {
                    float2 circle = _random.NextFloat2Direction() *
                                    _random.NextFloat(0f, spawner.ValueRO.spawnRadius);

                    float3 spawnPos = transform.ValueRO.Position +
                                      new float3(circle.x, 0f, circle.y);

                    Entity newBoid = state.EntityManager.Instantiate(spawner.ValueRO.prefab);

                    ref var boidTransform =
                        ref SystemAPI.GetComponentRW<LocalTransform>(newBoid).ValueRW;

                    boidTransform.Position = spawnPos;

                    float yaw;

                    if (spawner.ValueRO.randomYaw)
                    {
                        yaw = _random.NextFloat(
                            spawner.ValueRO.randomYawMin,
                            spawner.ValueRO.randomYawMax);
                    }
                    else
                    {
                        yaw = spawner.ValueRO.fixedYawAngle;
                    }

                    boidTransform.Rotation =
                        quaternion.Euler(0f, math.radians(yaw), 0f);

                }
            }
        }
    }
}


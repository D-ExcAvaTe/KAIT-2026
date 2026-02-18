using Unity.Burst;
using Unity.Entities;
using Unity.Transforms;

partial struct BoidSpawnerSystem : ISystem
{
    // [BurstCompile]
    // public void OnCreate(ref SystemState state)
    // {

    // }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        foreach (var (spawner, localTransform) in SystemAPI.Query<RefRW<BoidSpawner>, RefRO<LocalTransform>>())
        {
            spawner.ValueRW.timer -= SystemAPI.Time.DeltaTime;

            if (spawner.ValueRO.timer <= 0f)
            {
                spawner.ValueRW.timer = spawner.ValueRO.timerMax;
                Entity newBoid = state.EntityManager.Instantiate(spawner.ValueRO.prefab);
                SystemAPI.SetComponent(newBoid, LocalTransform.FromPosition(localTransform.ValueRO.Position));
            }
        }
    }

    // [BurstCompile]
    // public void OnDestroy(ref SystemState state)
    // {

    // }
}

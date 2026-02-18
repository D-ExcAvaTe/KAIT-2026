using Unity.Burst;
using Unity.Entities;
using Unity.Transforms;
using Unity.Mathematics;

partial struct BoidSteeringSystem : ISystem
{

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        // Schedule the Burst job to run on all cores
        new BoidMoveJob
        {
            deltaTime = SystemAPI.Time.DeltaTime
        }.ScheduleParallel();
    }
}

[BurstCompile]
public partial struct BoidMoveJob : IJobEntity
{

    public float deltaTime;

    // This loops through every entity that has a LocalTransform and BoidData
    public void Execute(ref LocalTransform localTransform, in BoidData boidData)
    {

        // 1. Force Y to 0 for 2.5D logic
        float3 flatVelocity = new float3(boidData.velocity.x, 0, boidData.velocity.z);

        // 2. Move the Entity
        localTransform.Position += flatVelocity * deltaTime;

        // 3. Rotate the Entity to face where it is going
        if (math.lengthsq(flatVelocity) > 0.001f)
        {
            localTransform.Rotation = math.slerp(
                localTransform.Rotation,
                quaternion.LookRotationSafe(flatVelocity, math.up()),
                deltaTime * boidData.rotationSpeed
            );
        }
    }
}
using Unity.Burst;
using Unity.Entities;
using Unity.Transforms;
using Unity.Mathematics;
using Unity.Collections;

partial struct BoidSteeringSystem : ISystem
{

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        if (!SystemAPI.TryGetSingleton<SpatialHashData>(out SpatialHashData hashData))
            return;

        new BoidMoveJob
        {
            deltaTime = SystemAPI.Time.DeltaTime,
            hashMap = hashData.hashMap,
            obstacleMap = hashData.obstacleMap,
            cellSize = hashData.cellSize
        }.ScheduleParallel();
    }

}

[BurstCompile]
public partial struct BoidMoveJob : IJobEntity
{
    public float deltaTime;
    [Unity.Collections.ReadOnly] public NativeParallelMultiHashMap<int, BoidGridData> hashMap;
    [Unity.Collections.ReadOnly] public NativeParallelMultiHashMap<int, ObstacleGridData> obstacleMap;
    public float cellSize;

    public void Execute(Entity entity, ref LocalTransform localTransform, ref BoidData boidData)
    {
        float3 myPos = localTransform.Position;
        float3 separationForce = float3.zero;
        int neighborCount = 0;

        float mySpeedLimit = boidData.moveSpeed;

        float3 myForward = float3.zero;
        if (math.lengthsq(boidData.velocity) > 0.001f)
            myForward = math.normalize(boidData.velocity);
        else
            myForward = math.forward(localTransform.Rotation);

        int cellX = (int)math.floor(myPos.x / cellSize);
        int cellY = (int)math.floor(myPos.z / cellSize);

        for (int i = -1; i <= 1; i++)
        {
            for (int j = -1; j <= 1; j++)
            {
                int hashID = ((cellX + i) * 73856093) ^ ((cellY + j) * 83492791);

                //Separation rules
                if (hashMap.TryGetFirstValue(hashID, out BoidGridData otherBoid, out var iterator))
                {
                    do
                    {
                        if (otherBoid.entity != entity)
                        {
                            float3 toNeighbor = myPos - otherBoid.position;
                            toNeighbor.y = 0;

                            float distanceSq = math.lengthsq(toNeighbor);

                            if (distanceSq < (boidData.perceptionRadius * boidData.perceptionRadius) && distanceSq > 0)
                            {
                                float distance = math.sqrt(distanceSq);
                                float3 toNeighborNorm = toNeighbor / distance;
                                separationForce += (toNeighbor / distance) / distance;
                                neighborCount++;

                                float forwardDot = math.dot(myForward, toNeighborNorm);
                                if (forwardDot > 0.5f)
                                {
                                    float neighborSpeed = math.length(otherBoid.velocity);

                                    if (neighborSpeed < mySpeedLimit) mySpeedLimit = neighborSpeed;
                                }
                            }
                        }

                    } while (hashMap.TryGetNextValue(out otherBoid, ref iterator));
                }
                //Avoidance rules
                if (obstacleMap.TryGetFirstValue(hashID, out ObstacleGridData obstacle, out var obsIterator))
                {
                    do
                    {
                        float3 obsOffset = myPos - obstacle.position;
                        obsOffset.y = 0;
                        float obsDistanceSq = math.lengthsq(obsOffset);

                        float safeDistance = 0.5f + obstacle.radius; //0.5 = boids radius for now

                        if (obsDistanceSq < (safeDistance * safeDistance) && obsDistanceSq > 0)
                        {
                            float distance = math.sqrt(obsDistanceSq);
                            float overlap = safeDistance - distance;

                            localTransform.Position += (obsOffset / distance) * overlap;
                        }
                    } while (obstacleMap.TryGetNextValue(out obstacle, ref obsIterator));
                }
            }

            if (neighborCount > 0) separationForce /= neighborCount;

            float3 desiredVelocity = boidData.velocity + (separationForce * boidData.separationWeight);
            desiredVelocity.y = 0; //no y

            if (math.lengthsq(desiredVelocity) > (boidData.moveSpeed * boidData.moveSpeed))
                desiredVelocity = math.normalize(desiredVelocity) * boidData.moveSpeed;

            localTransform.Position += desiredVelocity * deltaTime;

            if (math.lengthsq(desiredVelocity) > 0.001f)
            {
                localTransform.Rotation = math.slerp(
                    localTransform.Rotation,
                    quaternion.LookRotationSafe(desiredVelocity, math.up()),
                    deltaTime * boidData.rotationSpeed);
            }
        }
    }
}
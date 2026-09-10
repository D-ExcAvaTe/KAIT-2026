using System.Numerics;
using Unity.Burst;
using Unity.Entities;
using Unity.Transforms;
using Unity.Mathematics;
using Unity.Collections;
using UnityEngine;

[BurstCompile]
partial struct BoidSteeringSystem : ISystem
{
    [BurstCompile]
    public void OnCreate( ref SystemState state)
    {
        state.RequireForUpdate<GridData>();
        state.RequireForUpdate<FlowFieldData>();
        state.RequireForUpdate<BoidConfig>();

        state.RequireForUpdate<FrameData>();
    }
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        if (!SystemAPI.TryGetSingleton(out SpatialHashData hashData))
            return;
        
        //ff thing
        GridData data = SystemAPI.GetSingleton<GridData>();
        FlowFieldData flowField = SystemAPI.GetSingleton<FlowFieldData>();
        BoidConfig boidConfig = SystemAPI.GetSingleton<BoidConfig>();

        FrameData frameData = SystemAPI.GetSingleton<FrameData>();
        Entity frameDataEntity = SystemAPI.GetSingletonEntity<FrameData>();

        double startTime = Time.realtimeSinceStartupAsDouble;
        
        new BoidMoveJob
        {
            hashMap     = hashData.hashMap,
            obstacleMap = hashData.obstacleMap,
            FlowField   = flowField,
            GridData    = data,
            Config      = boidConfig,
            deltaTime   = SystemAPI.Time.DeltaTime,
            cellSize    = hashData.cellSize,
        }.ScheduleParallel(state.Dependency).Complete();
        
        double time = (Time.realtimeSinceStartupAsDouble - startTime) * 1000f;
        // Debug.Log($"<color=cyan>BoidMoveJob completed in {time} ms</color>");

        if (frameData.ShouldRecordBoid)
        {
            SystemAPI.GetBuffer<BoidExecutionTimeBuffer>(frameDataEntity).Add(new BoidExecutionTimeBuffer(time));
            frameData.BoidExecutionTime += time;

            frameData.BoidFrameCount++;
            frameData.BoidElapsedTime += SystemAPI.Time.DeltaTime;

            SystemAPI.SetSingleton(frameData);
        }
    }
}

// ============================================================
// RESULT STRUCTS
// ============================================================

public struct FlockingResult
{
    public float3 separation;
    public float3 alignment;
    public float3 cohesion;
    public bool   hasNeighbors; // false = no neighbors found, skip SteerTowards entirely
}

public struct ObstacleResult
{
    public float3 hardClampOffset; // instant position fix when physically inside an obstacle
    public float3 avoidanceForce;  // proactive steering force to steer around ahead obstacles
}

public struct FlowFieldResult
{
    public float3 direction;
}

// ============================================================
// MAIN JOB
// ============================================================

[BurstCompile]
public unsafe partial struct BoidMoveJob : IJobEntity
{
    [ReadOnly] public NativeParallelMultiHashMap<long, BoidGridData> hashMap;
    [ReadOnly] public NativeParallelMultiHashMap<long, ObstacleGridData> obstacleMap;
    
    [ReadOnly] public GridData GridData;
    [ReadOnly] public FlowFieldData FlowField;
    [ReadOnly] public BoidConfig Config;
    
    public float cellSize;
    public float deltaTime;
    
    public void Execute(Entity entity, ref LocalTransform localTransform, ref BoidData boidData)
    {
        float3 myPos = localTransform.Position;

        float3 myForward = math.lengthsq(boidData.velocity) > 0.001f
            ? math.normalize(boidData.velocity)
            : math.forward(localTransform.Rotation);

        // ── Step 1: Query neighbors & obstacles ───────────────────────────
        FlockingResult flocking = CalculateFlockingForces(entity, myPos, myForward, boidData);
        ObstacleResult obsResult = CalculateObstacleInteractions(myPos, myForward, boidData);
        FlowFieldResult ffResult = CalculateFlowFieldDirection(myPos, myForward);
        // ── Step 2: Hard collision resolution ────────────────────────────
        if (math.lengthsq(obsResult.hardClampOffset) > 0.001f)
        {
            localTransform.Position += obsResult.hardClampOffset;
            float3 pushDir = math.normalize(obsResult.hardClampOffset);
            float velIntoWall = math.dot(boidData.velocity, pushDir);
            if (velIntoWall < 0f)
                boidData.velocity -= pushDir * velIntoWall;
        }

        // ── Step 3: Steering forces via SteerTowards ──────────────────────
        // THIS IS THE KEY FIX vs the original broken version.
        //
        // SteerTowards(desiredDir) = normalize(desiredDir) * maxSpeed - currentVelocity
        //   clamped to maxSteerForce
        //
        // Why this matters:
        //   - All 3 forces (sep/align/cohesion) end up in the SAME unit (bounded acceleration)
        //   - A boid already moving the right way gets near-zero force (no overcorrection)
        //   - maxSteerForce prevents any single force from ever dominating wildly
        //   - Weights 1,1,1 on all three actually MEANS equal priority now
        //
        // This matches exactly how the reference OOP implementation works.
        float3 acceleration = float3.zero;

        if (flocking.hasNeighbors)
        {
            acceleration += SteerTowards(flocking.separation, boidData) * Config.separationWeight;
            acceleration += SteerTowards(flocking.alignment, boidData) * Config.alignmentWeight;
            acceleration += SteerTowards(flocking.cohesion, boidData) * Config.cohesionWeight;
        }

        acceleration += SteerTowards(ffResult.direction, boidData) * Config.flowFieldWeight;

        if (math.lengthsq(obsResult.avoidanceForce) > 0.001f)
        {
            // avoidanceForce = pushDir * repelStrength (see CalculateObstacleInteractions).
            // SteerTowards would normalize and discard the repelStrength magnitude.
            // Instead: extract direction and strength separately, apply strength as a multiplier.
            float avoidMag = math.length(obsResult.avoidanceForce);
            float3 avoidDir = obsResult.avoidanceForce / avoidMag;
            // Clamp to 1 so multiple nearby walls don't stack beyond full strength
            float avoidStrength = math.min(avoidMag, 1f);
            acceleration += SteerTowards(avoidDir, boidData) * Config.avoidanceWeight * avoidStrength;
        }

        acceleration.y = 0f;

        // ── Step 4: Integrate ─────────────────────────────────────────────
        float3 newVelocity = boidData.velocity + acceleration * deltaTime;
        newVelocity.y = 0f;

        // ── Step 5: Speed clamp — min AND max ─────────────────────────────
        // Reference clamps between minSpeed and maxSpeed.
        // minSpeed means boids NEVER stall — they always keep moving.
        // This alone fixes most "stuck boid" and "group splitting" cases.
        float speed = math.length(newVelocity);
        if (speed < 0.001f)
        {
            // Truly zero velocity — just push forward at minSpeed
            newVelocity = myForward * Config.minSpeed;
        }
        else
        {
            float3 dir = newVelocity / speed;
            speed = math.clamp(speed, Config.minSpeed, Config.maxSpeed);
            newVelocity = dir * speed;
        }

        // ── Step 6: Move & rotate ─────────────────────────────────────────
        boidData.velocity = newVelocity;
        localTransform.Position += newVelocity * deltaTime;

        if (math.lengthsq(newVelocity) > 0.001f)
        {
            localTransform.Rotation = math.slerp(
                localTransform.Rotation,
                quaternion.LookRotationSafe(newVelocity, math.up()),
                deltaTime * Config.rotationSpeed);
        }
    }

    // SteerTowards: Craig Reynolds' steering formula.
    // Converts a desired direction into a bounded acceleration vector.
    //   desired velocity  = normalize(direction) * maxSpeed
    //   steering force    = desired velocity - current velocity
    //   clamped           to maxSteerForce so no force can be infinite
    private float3 SteerTowards(float3 direction, in BoidData boidData)
    {
        if (math.lengthsq(direction) < 0.001f) return float3.zero;
        float3 desired = math.normalize(direction) * Config.maxSpeed;
        float3 steer = desired - boidData.velocity;
        return math.normalizesafe(steer) * math.min(math.length(steer), Config.maxSteerForce);
    }

    // ============================================================
    // HELPER 1: FLOCKING FORCES (Separation, Alignment, Cohesion)
    // Matches the reference OOP implementation's accumulation pattern.
    // All output vectors are passed through SteerTowards in Execute,
    // so they just need to point in the right direction — magnitude is handled there.
    // ============================================================
    private FlockingResult CalculateFlockingForces(
        Entity entity, float3 myPos, float3 myForward, in BoidData boidConfig)
    {
        FlockingResult result = new FlockingResult();

        int separationCount = 0;
        int flockCount = 0;
        float3 centerOfMass = float3.zero;

        float sepRadiusSq = Config.separationRadius * Config.separationRadius;
        float flockRadiusSq = Config.flockingRadius * Config.flockingRadius;
        float fovThreshold = Config.flockingFOVThreshold;

        int cellX = (int)math.floor(myPos.x / cellSize);
        int cellZ = (int)math.floor(myPos.z / cellSize);

        for (int i = -1; i <= 1; i++)
        {
            for (int j = -1; j <= 1; j++)
            {
                long hashID = SpatialHash.Key(cellX + i, cellZ + j);

                if (!hashMap.TryGetFirstValue(hashID, out BoidGridData otherBoid, out var iterator))
                    continue;

                do
                {
                    if (otherBoid.entity == entity) continue;

                    float dx = otherBoid.position.x - myPos.x;
                    float dz = otherBoid.position.z - myPos.z;
                    float distanceSq = dx * dx + dz * dz;

                    if (distanceSq <= 0f || distanceSq >= flockRadiusSq) continue;

                    bool inSepZone = distanceSq < sepRadiusSq;
                    
                    float distanceInv = math.rsqrt(distanceSq);        // finds 1 / distance
                    float ndx = distanceInv * dx;                      // finds normalized x
                    float ndz = distanceInv * dz;                      // finds normalized z

                    if (inSepZone)
                    {
                        result.separation.x -= ndx;
                        result.separation.z -= ndz;
                        separationCount++;
                    }
                    
                    float forwardDot = myForward.x * ndx + myForward.z * ndz;
                    if (forwardDot > fovThreshold)
                    {
                        result.alignment += otherBoid.velocity;
                        centerOfMass += otherBoid.position;
                        flockCount++;
                    }

                } while (hashMap.TryGetNextValue(out otherBoid, ref iterator));
            }
        }

        // Average separation direction
        if (separationCount > 0)
        {
            float invSep = 1f / separationCount;
            result.separation.x *= invSep;         // same thing as separation /= separationCount
            result.separation.z *= invSep;         // but slightly faster
        }

        // Average alignment heading and cohesion pull
        if (flockCount > 0)
        {
            float invFlock = 1f / flockCount;
            result.alignment *= invFlock;
            centerOfMass *= invFlock;
            
            result.cohesion.x = centerOfMass.x - myPos.x;
            result.cohesion.z = centerOfMass.z - myPos.z;
        }

        result.hasNeighbors = (separationCount > 0 || flockCount > 0);
        return result;
    }

    // ============================================================
    // ============================================================
    // HELPER 2: OBSTACLE INTERACTIONS (Hard Clamp + Proactive Steering) — AABB
    //
    // Core trick: closest point on AABB = math.clamp(myPos, boxMin, boxMax)
    // Everything works off distance to THAT point, not the box center.
    //
    // Tier 1 — Hard clamp: instant position snap when physically inside the wall.
    // Tier 2 — Proactive steering: smooth push-away before contact.
    // ============================================================
    private ObstacleResult CalculateObstacleInteractions(
        float3 myPos, float3 myForward, in BoidData boidConfig)
    {
        ObstacleResult result = new ObstacleResult();
        float3 myPosFlat = new float3(myPos.x, 0f, myPos.z);

        int cellX = (int)math.floor(myPos.x / cellSize);
        int cellZ = (int)math.floor(myPos.z / cellSize);

        // Dedup: large obstacles span multiple cells — without this they apply force N times.
        const int MAX_UNIQUE = 16;
        unsafe
        {
            float3* seen = stackalloc float3[MAX_UNIQUE];
            int seenCount = 0;

            for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
            {
                long hashID = SpatialHash.Key(cellX + i, cellZ + j);
                if (!obstacleMap.TryGetFirstValue(hashID, out ObstacleGridData obstacle, out var it))
                    continue;

                do
                {
                    bool skip = false;
                    for (int s = 0; s < seenCount; s++)
                        if (math.all(seen[s] == obstacle.position))
                        {
                            skip = true;
                            break;
                        }

                    if (skip) continue;
                    if (seenCount < MAX_UNIQUE) seen[seenCount++] = obstacle.position;

                    float3 obsCenter = new float3(obstacle.position.x, 0f, obstacle.position.z);
                    const float boidRadius = 0.5f;

                    // ── Compute surface distance + push direction ─────────────────
                    // Both shapes produce the same two values:
                    //   surfaceDist: signed distance from boid to obstacle surface
                    //                negative = boid is inside the obstacle
                    //   pushDir:     unit vector pointing AWAY from the obstacle surface
                    float surfaceDist;
                    float3 pushDir;

                    if (obstacle.shape == ObstacleShapeType.Circle)
                    {
                        // Circle: surface is a uniform ring at distance 'radius' from center.
                        // surfaceDist = distToCenter - radius
                        //   > 0: outside    = 0: on surface    < 0: inside
                        float3 toCenter = myPosFlat - obsCenter;
                        float distToCenter = math.length(toCenter);

                        if (distToCenter < 0.001f)
                        {
                            // Boid is exactly at circle center — push in any direction
                            pushDir = new float3(1f, 0f, 0f);
                            surfaceDist = -obstacle.radius;
                        }
                        else
                        {
                            pushDir = toCenter / distToCenter; // outward unit vec
                            surfaceDist = distToCenter - obstacle.radius;
                        }
                    }
                    else // Rectangle
                    {
                        // AABB: closest point on box surface, awayVec from that point.
                        // surfaceDist is negative when boid is inside the box.
                        float3 halfExt = new float3(obstacle.halfExtents.x, 0f, obstacle.halfExtents.z);
                        float3 closest = math.clamp(myPosFlat, obsCenter - halfExt, obsCenter + halfExt);
                        float3 awayVec = myPosFlat - closest;
                        float distSq = math.lengthsq(awayVec);

                        if (distSq < 0.0001f)
                        {
                            // Inside the box — eject via minimum penetration axis
                            float penX = halfExt.x - math.abs(myPosFlat.x - obsCenter.x);
                            float penZ = halfExt.z - math.abs(myPosFlat.z - obsCenter.z);
                            if (penX <= penZ)
                            {
                                float sx = myPosFlat.x >= obsCenter.x ? 1f : -1f;
                                pushDir = new float3(sx, 0f, 0f);
                                surfaceDist = -penX;
                            }
                            else
                            {
                                float sz = myPosFlat.z >= obsCenter.z ? 1f : -1f;
                                pushDir = new float3(0f, 0f, sz);
                                surfaceDist = -penZ;
                            }
                        }
                        else
                        {
                            float dist = math.sqrt(distSq);
                            pushDir = awayVec / dist;
                            surfaceDist = dist; // outside: positive distance to surface
                        }
                    }

                    // ── TIER 1: HARD CLAMP ────────────────────────────────────────
                    // Fires when boid is inside or within boidRadius of the surface.
                    if (surfaceDist < boidRadius)
                    {
                        float overlap = boidRadius - surfaceDist;
                        result.hardClampOffset += pushDir * overlap;
                    }

                    // ── TIER 2: PROACTIVE STEERING ────────────────────────────────
                    // Smooth push-away that ramps from 0 (far) to 1 (touching surface).
                    // Always fires in range — no "facing" gate (that caused oscillation).
                    float avoidDist = boidRadius + Config.obstaclePerceptionRadius;

                    if (surfaceDist < avoidDist)
                    {
                        float clampedDist = math.max(surfaceDist, 0f);
                        float repelStrength = 1f - (clampedDist / avoidDist);
                        result.avoidanceForce += pushDir * repelStrength;
                    }

                } while (obstacleMap.TryGetNextValue(out obstacle, ref it));
            }

        } // end unsafe

        return result;
    }

    private FlowFieldResult CalculateFlowFieldDirection(float3 myPos, float3 myForward)
    {
        if (GridHelper.TryWorldToGrid(myPos, GridData, out int2 gridPos))
        {
            if (!GridHelper.IsInsideGrid(gridPos, GridData.GridSize))
                return new FlowFieldResult { direction = new float3(-1, -1, -1) };


            float3 dir = FlowField.Flow.SafeRead(gridPos);
            return new FlowFieldResult { direction = dir };
        }
        return new FlowFieldResult { direction = new float3(-1, -1, -1) };
    }
}

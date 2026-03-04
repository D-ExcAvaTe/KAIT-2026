using Unity.Burst;
using Unity.Entities;
using Unity.Transforms;
using Unity.Mathematics;
using Unity.Collections;

[BurstCompile]
partial struct BoidSteeringSystem : ISystem
{
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        if (!SystemAPI.TryGetSingleton<SpatialHashData>(out SpatialHashData hashData))
            return;

        state.Dependency = new BoidMoveJob
        {
            deltaTime   = SystemAPI.Time.DeltaTime,
            hashMap     = hashData.hashMap,
            obstacleMap = hashData.obstacleMap,
            cellSize    = hashData.cellSize
        }.ScheduleParallel(state.Dependency);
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

// ============================================================
// MAIN JOB
// ============================================================

[BurstCompile]
public unsafe partial struct BoidMoveJob : IJobEntity
{
    public float deltaTime;
    [ReadOnly] public NativeParallelMultiHashMap<long, BoidGridData> hashMap;
    [ReadOnly] public NativeParallelMultiHashMap<long, ObstacleGridData> obstacleMap;
    public float cellSize;

    public void Execute(Entity entity, ref LocalTransform localTransform, ref BoidData boidData)
    {
        float3 myPos = localTransform.Position;

        float3 myForward = math.lengthsq(boidData.velocity) > 0.001f
            ? math.normalize(boidData.velocity)
            : math.forward(localTransform.Rotation);

        // ── Step 1: Query neighbors & obstacles ───────────────────────────
        FlockingResult flocking = CalculateFlockingForces(entity, myPos, myForward, boidData);
        ObstacleResult obsResult = CalculateObstacleInteractions(myPos, myForward, boidData);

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
            acceleration += SteerTowards(flocking.separation, boidData) * boidData.separationWeight;
            acceleration += SteerTowards(flocking.alignment, boidData) * boidData.alignmentWeight;
            acceleration += SteerTowards(flocking.cohesion, boidData) * boidData.cohesionWeight;
        }

        if (math.lengthsq(obsResult.avoidanceForce) > 0.001f)
        {
            // avoidanceForce = pushDir * repelStrength (see CalculateObstacleInteractions).
            // SteerTowards would normalize and discard the repelStrength magnitude.
            // Instead: extract direction and strength separately, apply strength as a multiplier.
            float avoidMag = math.length(obsResult.avoidanceForce);
            float3 avoidDir = obsResult.avoidanceForce / avoidMag;
            // Clamp to 1 so multiple nearby walls don't stack beyond full strength
            float avoidStrength = math.min(avoidMag, 1f);
            acceleration += SteerTowards(avoidDir, boidData) * boidData.avoidanceWeight * avoidStrength;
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
            newVelocity = myForward * boidData.minSpeed;
        }
        else
        {
            float3 dir = newVelocity / speed;
            speed = math.clamp(speed, boidData.minSpeed, boidData.maxSpeed);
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
                deltaTime * boidData.rotationSpeed);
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
        float3 desired = math.normalize(direction) * boidData.maxSpeed;
        float3 steer = desired - boidData.velocity;
        return math.normalizesafe(steer) * math.min(math.length(steer), boidData.maxSteerForce);
    }

    // ============================================================
    // HELPER 1: FLOCKING FORCES (Separation, Alignment, Cohesion)
    // Matches the reference OOP implementation's accumulation pattern.
    // All output vectors are passed through SteerTowards in Execute,
    // so they just need to point in the right direction — magnitude is handled there.
    // ============================================================
    private FlockingResult CalculateFlockingForces(
        Entity entity, float3 myPos, float3 myForward, in BoidData boidData)
    {
        FlockingResult result = new FlockingResult();

        int separationCount = 0;
        int flockCount = 0;
        float3 centerOfMass = float3.zero;

        float sepRadiusSq = boidData.separationRadius * boidData.separationRadius;
        float flockRadiusSq = boidData.flockingRadius * boidData.flockingRadius;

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

                    float3 toNeighbor = otherBoid.position - myPos;
                    toNeighbor.y = 0f;
                    float distanceSq = math.lengthsq(toNeighbor);

                    if (distanceSq <= 0f || distanceSq >= flockRadiusSq) continue;

                    float distance = math.sqrt(distanceSq);
                    float3 toNeighborNorm = toNeighbor / distance;
                    float forwardDot = math.dot(myForward, toNeighborNorm);

                    // ZONE 1: SEPARATION — 360°, close range only
                    // Accumulate normalized away-vectors (matching reference's avgAvoidanceHeading).
                    // SteerTowards will normalize the sum, so we just want direction not magnitude.
                    if (distanceSq < sepRadiusSq)
                    {
                        result.separation += -toNeighborNorm; // point away from neighbor
                        separationCount++;
                    }

                    // ZONE 2: ALIGNMENT & COHESION — FOV cone, medium range
                    // Alignment: accumulate velocities → average = avg flock heading
                    // Cohesion:  accumulate positions → average = centre of flockmates
                    // Both match the reference's compute shader accumulation exactly.
                    if (forwardDot > boidData.flockingFOVThreshold)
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
            result.separation /= separationCount;

        // Average alignment heading and cohesion pull
        if (flockCount > 0)
        {
            result.alignment /= flockCount;
            // Cohesion = vector from me to average flock position (matching reference)
            centerOfMass /= flockCount;
            result.cohesion = centerOfMass - myPos;
            result.cohesion.y = 0f;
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
        float3 myPos, float3 myForward, in BoidData boidData)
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
                    float3 halfExt = new float3(obstacle.halfExtents.x, 0f, obstacle.halfExtents.z);

                    float3 closest = math.clamp(myPosFlat, obsCenter - halfExt, obsCenter + halfExt);
                    float3 awayVec = myPosFlat - closest;
                    float distSq = math.lengthsq(awayVec);

                    const float boidRadius = 0.5f;

                    // ── TIER 1: HARD CLAMP ────────────────────────────────────────
                    if (distSq < boidRadius * boidRadius)
                    {
                        float3 pushDir;
                        float overlap;

                        if (distSq < 0.0001f)
                        {
                            // Boid is inside or exactly on the wall center.
                            // Find minimum penetration axis and eject that way.
                            // penX = how far inside on X = halfExt.x - |boid.x - center.x|
                            float penX = halfExt.x - math.abs(myPosFlat.x - obsCenter.x);
                            float penZ = halfExt.z - math.abs(myPosFlat.z - obsCenter.z);
                            if (penX <= penZ)
                            {
                                // X axis is shallower — escape through X face
                                // If boid is left of center, push left; right → push right.
                                // Default to +1 if exactly centered (avoids sign(0)=0 bug).
                                float sx = myPosFlat.x >= obsCenter.x ? 1f : -1f;
                                pushDir = new float3(sx, 0f, 0f);
                                overlap = penX + boidRadius;
                            }
                            else
                            {
                                float sz = myPosFlat.z >= obsCenter.z ? 1f : -1f;
                                pushDir = new float3(0f, 0f, sz);
                                overlap = penZ + boidRadius;
                            }
                        }
                        else
                        {
                            float dist = math.sqrt(distSq);
                            pushDir = awayVec / dist;
                            overlap = boidRadius - dist;
                        }

                        result.hardClampOffset += pushDir * overlap;
                    }

                    // ── TIER 2: PROACTIVE STEERING ────────────────────────────────
                    // REMOVED: "wall must be in front" gate (dot > 0 check).
                    //   That gate caused oscillation: after hard-clamp snaps boid out,
                    //   forward points AWAY from wall → gate=false → no avoidance →
                    //   boid drifts back → clamp again → teleport flicker.
                    //   Fix: always apply avoidance when within range.
                    //
                    // REMOVED: slip direction (pushDir + slipDir * 1.5f).
                    //   Slip was chosen from myForward, which spins rapidly at corners,
                    //   making slipDir flip every frame → left-right oscillation.
                    //   Fix: push directly away. The boid's own momentum naturally
                    //   carries it along the wall without needing a lateral nudge.
                    //
                    // repelStrength stored as MAGNITUDE on avoidanceForce (not baked into
                    // direction) so Execute can recover it after SteerTowards normalizes.
                    float avoidDist = boidRadius + boidData.obstaclePerceptionRadius;
                    float avoidDistSq = avoidDist * avoidDist;

                    if (distSq < avoidDistSq)
                    {
                        float3 pushDir2;
                        float dist2;

                        if (distSq < 0.0001f)
                        {
                            pushDir2 = myForward;
                            dist2 = 0f;
                        }
                        else
                        {
                            dist2 = math.sqrt(distSq);
                            pushDir2 = awayVec / dist2;
                        }

                        // 0 at perception edge, 1 at wall surface — smooth ramp
                        float repelStrength = 1f - (dist2 / avoidDist);
                        result.avoidanceForce += pushDir2 * repelStrength;
                    }

                } while (obstacleMap.TryGetNextValue(out obstacle, ref it));
            }

        } // end unsafe

        return result;
    }
}
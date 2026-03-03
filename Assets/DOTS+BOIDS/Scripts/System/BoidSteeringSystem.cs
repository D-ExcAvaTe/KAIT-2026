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

        new BoidMoveJob
        {
            deltaTime   = SystemAPI.Time.DeltaTime,
            hashMap     = hashData.hashMap,
            obstacleMap = hashData.obstacleMap,
            cellSize    = hashData.cellSize
        }.ScheduleParallel();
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
public partial struct BoidMoveJob : IJobEntity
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
            acceleration += SteerTowards(obsResult.avoidanceForce, boidData) * boidData.avoidanceWeight;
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
    // HELPER 2: OBSTACLE INTERACTIONS (Clamping + Steering) — AABB VERSION
    //
    // Instead of treating every obstacle as a circle, we treat it as a box.
    // The core trick is "closest point on AABB":
    //   clamp(myPos, boxMin, boxMax)
    // This gives us the single point on the box surface nearest to the boid.
    // Then all the distance/avoidance math works off THAT point instead of the center.
    //
    // Why this is better for walls:
    //   Circle: boid gets pushed sideways even when approaching a flat face head-on
    //   AABB:   boid gets pushed straight back from the face, sideways from corners
    //           — matches what you'd actually expect visually
    // ============================================================
    private ObstacleResult CalculateObstacleInteractions(
        float3 myPos, float3 myForward, in BoidData boidData)
    {
        ObstacleResult result = new ObstacleResult();

        // We only work in XZ — flatten boid position for all 2D checks
        float3 myPosFlat = new float3(myPos.x, 0f, myPos.z);

        int cellX = (int)math.floor(myPos.x / cellSize);
        int cellZ = (int)math.floor(myPos.z / cellSize);

        for (int i = -1; i <= 1; i++)
        {
            for (int j = -1; j <= 1; j++)
            {
                long hashID = SpatialHash.Key(cellX + i, cellZ + j);

                if (!obstacleMap.TryGetFirstValue(hashID, out ObstacleGridData obstacle, out var obsIterator))
                    continue;

                do
                {
                    float3 obsCenter = new float3(obstacle.position.x, 0f, obstacle.position.z);
                    float3 halfExt = new float3(obstacle.halfExtents.x, 0f, obstacle.halfExtents.z);

                    // ── CLOSEST POINT ON AABB ─────────────────────────────────────────
                    // math.clamp on a float3 clamps each axis independently.
                    // Result: the nearest point on the box surface (or interior) to myPos.
                    // If boid is outside the box → point is on the surface.
                    // If boid is inside the box → point equals myPos (we handle this below).
                    float3 closestPoint = math.clamp(myPosFlat, obsCenter - halfExt, obsCenter + halfExt);

                    // Vector from closest box point TO the boid (pointing away from wall)
                    float3 awayVec = myPosFlat - closestPoint;
                    float distSq = math.lengthsq(awayVec);

                    // ── TIER 1: HARD CLAMPING ─────────────────────────────────────────
                    // boidRadius = 0.5f (half a unit, the boid's own body size at scale 1,1,1)
                    const float boidRadius = 0.5f;
                    float safeDistSq = boidRadius * boidRadius;

                    if (distSq < safeDistSq)
                    {
                        float3 pushDir;
                        float overlap;

                        if (distSq < 0.0001f)
                        {
                            // Boid is exactly on or inside the box.
                            // Can't normalize a zero vector, so eject toward the nearest face.
                            // Find which axis has the smallest distance to the box edge and push that way.
                            float3 toMin = (obsCenter - halfExt) - myPosFlat; // distances to each min face
                            float3 toMax = myPosFlat - (obsCenter + halfExt); // distances to each max face
                            // Pick the axis with the smallest penetration depth
                            float3 pen = math.max(toMin, toMax);
                            // Smallest penetration axis = safest eject direction
                            if (pen.x <= pen.z)
                                pushDir = new float3(math.sign((myPosFlat - obsCenter).x), 0f, 0f);
                            else
                                pushDir = new float3(0f, 0f, math.sign((myPosFlat - obsCenter).z));
                            overlap = boidRadius;
                        }
                        else
                        {
                            float dist = math.sqrt(distSq);
                            pushDir = awayVec / dist;
                            overlap = boidRadius - dist;
                        }

                        result.hardClampOffset += pushDir * overlap;
                    }

                    // ── TIER 2: PROACTIVE STEERING ────────────────────────────────────
                    // Same idea: use distance-to-closest-AABB-point instead of distance-to-center.
                    // This means a boid heading straight at a flat wall gets pushed straight back,
                    // and one clipping a corner gets the correct diagonal nudge.
                    float avoidDist = boidRadius + boidData.obstaclePerceptionRadius;
                    float avoidDistSq = avoidDist * avoidDist;

                    if (distSq < avoidDistSq)
                    {
                        float3 pushDir;
                        float dist;

                        if (distSq < 0.0001f)
                        {
                            // Inside the wall — just push forward out
                            pushDir = myForward;
                            dist = 0f;
                        }
                        else
                        {
                            dist = math.sqrt(distSq);
                            pushDir = awayVec / dist; // unit vec pointing AWAY from nearest box point
                        }

                        // Is the wall surface generally in front of us?
                        // We check against pushDir (away from wall) flipped = toward wall.
                        // If dot(myForward, toward wall) > 0 → wall is ahead.
                        if (math.dot(myForward, -pushDir) > 0f)
                        {
                            // Strength ramps from 0 (at perception edge) to 1 (touching surface)
                            float repelStrength = 1f - (dist / avoidDist);

                            // Slip sideways around the wall (same logic as before, now off AABB normal)
                            float3 slipRight = new float3(pushDir.z, 0f, -pushDir.x);
                            float3 slipDir = math.dot(myForward, slipRight) > 0f ? slipRight : -slipRight;

                            float3 avoidDir = math.normalize(pushDir + slipDir * 1.5f);
                            result.avoidanceForce += avoidDir * repelStrength;
                        }
                    }

                } while (obstacleMap.TryGetNextValue(out obstacle, ref obsIterator));
            }
        }

        return result;
    }
}

using Unity.Entities;
using UnityEngine;

// ═════════════════════════════════════════════════════════════════════════════
// BoidOOP - GameObject OOP version matching ECS BoidSteeringSystem exactly
//
// This is a 1:1 translation of the ECS system for performance comparison
// All logic, formulas, and constants match exactly
// ═════════════════════════════════════════════════════════════════════════════

public class BoidOOP : MonoBehaviour
{
    // ─── State (matches BoidData in ECS) ─────────────────────────────────────
    [HideInInspector] public Vector3 velocity = Vector3.zero;
    
    // ─── References ──────────────────────────────────────────────────────────
    private BoidManagerOOP _manager;
    private BoidSettings _config;
    
    // ─── Cached ──────────────────────────────────────────────────────────────
    private Transform _transform;
    
    // ─────────────────────────────────────────────────────────────────────────
    
    private void Awake()
    {
        _transform = transform;
    }
    
    public void Initialize(BoidManagerOOP manager, BoidSettings config)
    {
        _manager = manager;
        _config = config;
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Main Update - Called by BoidManagerOOP
    // ─────────────────────────────────────────────────────────────────────────
    
    public void UpdateBoid(float deltaTime)
    {
        Vector3 myPos = _transform.position;
        
        Vector3 myForward = velocity.sqrMagnitude > 0.001f
            ? velocity.normalized
            : _transform.forward;
        
        // ── Step 1: Query neighbors & obstacles ───────────────────────────────
        FlockingResult flocking = CalculateFlockingForces(myPos, myForward);
        ObstacleResult obsResult = CalculateObstacleInteractions(myPos, myForward);
        FlowFieldResult ffResult = CalculateFlowFieldDirection(myPos, myForward);
        
        // ── Step 2: Hard collision resolution ────────────────────────────────
        if (obsResult.hardClampOffset.sqrMagnitude > 0.001f)
        {
            _transform.position += obsResult.hardClampOffset;
            myPos = _transform.position;
            
            Vector3 pushDir = obsResult.hardClampOffset.normalized;
            float velIntoWall = Vector3.Dot(velocity, pushDir);
            if (velIntoWall < 0f)
                velocity -= pushDir * velIntoWall;
        }
        
        // ── Step 3: Steering forces via SteerTowards ──────────────────────────
        Vector3 acceleration = Vector3.zero;
        
        if (flocking.hasNeighbors)
        {
            acceleration += SteerTowards(flocking.separation) * _config.separationWeight;
            acceleration += SteerTowards(flocking.alignment) * _config.alignmentWeight;
            acceleration += SteerTowards(flocking.cohesion) * _config.cohesionWeight;
        }
        
        acceleration += SteerTowards(ffResult.direction) * _config.flowFieldWeight;
        
        if (obsResult.avoidanceForce.sqrMagnitude > 0.001f)
        {
            float avoidMag = obsResult.avoidanceForce.magnitude;
            Vector3 avoidDir = obsResult.avoidanceForce / avoidMag;
            float avoidStrength = Mathf.Min(avoidMag, 1f);
            acceleration += SteerTowards(avoidDir) * _config.avoidanceWeight * avoidStrength;
        }
        
        acceleration.y = 0f;
        
        // ── Step 4: Integrate ─────────────────────────────────────────────────
        Vector3 newVelocity = velocity + acceleration * deltaTime;
        newVelocity.y = 0f;
        
        // ── Step 5: Speed clamp — min AND max ─────────────────────────────────
        float speed = newVelocity.magnitude;
        if (speed < 0.001f)
        {
            newVelocity = myForward * _config.minSpeed;
        }
        else
        {
            Vector3 dir = newVelocity / speed;
            speed = Mathf.Clamp(speed, _config.minSpeed, _config.maxSpeed);
            newVelocity = dir * speed;
        }
        
        // ── Step 6: Move & rotate ─────────────────────────────────────────────
        velocity = newVelocity;
        _transform.position += newVelocity * deltaTime;
        
        if (newVelocity.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(newVelocity, Vector3.up);
            _transform.rotation = Quaternion.Slerp(
                _transform.rotation,
                targetRot,
                deltaTime * _config.rotationSpeed);
        }
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // SteerTowards - Craig Reynolds steering formula
    // ─────────────────────────────────────────────────────────────────────────
    
    private Vector3 SteerTowards(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.001f) return Vector3.zero;
        
        Vector3 desired = direction.normalized * _config.maxSpeed;
        Vector3 steer = desired - velocity;
        float steerMag = steer.magnitude;
        
        return steer.normalized * Mathf.Min(steerMag, _config.maxSteerForce);
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // HELPER 1: FLOCKING FORCES
    // ─────────────────────────────────────────────────────────────────────────
    
    private FlockingResult CalculateFlockingForces(Vector3 myPos, Vector3 myForward)
    {
        FlockingResult result = new FlockingResult();
        
        int separationCount = 0;
        int flockCount = 0;
        Vector3 centerOfMass = Vector3.zero;
        
        float sepRadiusSq = _config.separationRadius * _config.separationRadius;
        float flockRadiusSq = _config.flockingRadius * _config.flockingRadius;
        float fovThreshold = Mathf.Cos(_config.flockingFieldOfView * 0.5f * Mathf.Deg2Rad);
        
        // Query nearby boids from spatial hash
        var nearby = _manager.QueryNearbyBoids(myPos, _config.flockingRadius);
        
        foreach (var otherBoid in nearby)
        {
            if (otherBoid == this) continue;
            
            Vector3 otherPos = otherBoid.transform.position;
            float dx = otherPos.x - myPos.x;
            float dz = otherPos.z - myPos.z;
            float distanceSq = dx * dx + dz * dz;
            
            if (distanceSq <= 0f || distanceSq >= flockRadiusSq) continue;
            
            bool inSepZone = distanceSq < sepRadiusSq;
            
            float distanceInv = 1f / Mathf.Sqrt(distanceSq);
            float ndx = distanceInv * dx;
            float ndz = distanceInv * dz;
            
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
                centerOfMass += otherPos;
                flockCount++;
            }
        }
        
        // Average separation direction
        if (separationCount > 0)
        {
            float invSep = 1f / separationCount;
            result.separation.x *= invSep;
            result.separation.z *= invSep;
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
    
    // ─────────────────────────────────────────────────────────────────────────
    // HELPER 2: OBSTACLE INTERACTIONS
    // ─────────────────────────────────────────────────────────────────────────
    
    private ObstacleResult CalculateObstacleInteractions(Vector3 myPos, Vector3 myForward)
    {
        ObstacleResult result = new ObstacleResult();
        Vector3 myPosFlat = new Vector3(myPos.x, 0f, myPos.z);
        
        const float boidRadius = 0.5f;
        
        var obstacles = _manager.GetObstacles();
        
        foreach (var obstacle in obstacles)
        {
            Vector3 obsCenter = new Vector3(obstacle.position.x, 0f, obstacle.position.z);
            
            // ── Compute surface distance + push direction ─────────────────────
            float surfaceDist;
            Vector3 pushDir;
            
            if (obstacle.isCircle)
            {
                // Circle obstacle
                Vector3 toCenter = myPosFlat - obsCenter;
                float distToCenter = toCenter.magnitude;
                
                if (distToCenter < 0.001f)
                {
                    pushDir = new Vector3(1f, 0f, 0f);
                    surfaceDist = -obstacle.radius;
                }
                else
                {
                    pushDir = toCenter / distToCenter;
                    surfaceDist = distToCenter - obstacle.radius;
                }
            }
            else
            {
                // Rectangle (AABB) obstacle
                Vector3 halfExt = new Vector3(obstacle.halfExtents.x, 0f, obstacle.halfExtents.y);
                Vector3 closest = Vector3.Max(
                    Vector3.Min(myPosFlat, obsCenter + halfExt),
                    obsCenter - halfExt);
                
                Vector3 awayVec = myPosFlat - closest;
                float distSq = awayVec.sqrMagnitude;
                
                if (distSq < 0.0001f)
                {
                    // Inside the box — eject via minimum penetration axis
                    float penX = halfExt.x - Mathf.Abs(myPosFlat.x - obsCenter.x);
                    float penZ = halfExt.z - Mathf.Abs(myPosFlat.z - obsCenter.z);
                    
                    if (penX <= penZ)
                    {
                        float sx = myPosFlat.x >= obsCenter.x ? 1f : -1f;
                        pushDir = new Vector3(sx, 0f, 0f);
                        surfaceDist = -penX;
                    }
                    else
                    {
                        float sz = myPosFlat.z >= obsCenter.z ? 1f : -1f;
                        pushDir = new Vector3(0f, 0f, sz);
                        surfaceDist = -penZ;
                    }
                }
                else
                {
                    float dist = Mathf.Sqrt(distSq);
                    pushDir = awayVec / dist;
                    surfaceDist = dist;
                }
            }
            
            // ── TIER 1: HARD CLAMP ────────────────────────────────────────────
            if (surfaceDist < boidRadius)
            {
                float overlap = boidRadius - surfaceDist;
                result.hardClampOffset += pushDir * overlap;
            }
            
            // ── TIER 2: PROACTIVE STEERING ────────────────────────────────────
            float avoidDist = boidRadius + _config.obstaclePerceptionRadius;
            
            if (surfaceDist < avoidDist)
            {
                float clampedDist = Mathf.Max(surfaceDist, 0f);
                float repelStrength = 1f - (clampedDist / avoidDist);
                result.avoidanceForce += pushDir * repelStrength;
            }
        }
        
        return result;
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // HELPER 3: FLOW FIELD
    // ─────────────────────────────────────────────────────────────────────────
    
    private FlowFieldResult CalculateFlowFieldDirection(Vector3 myPos, Vector3 myForward)
    {
        Vector3 direction = _manager.GetFlowFieldDirection(myPos);
        return new FlowFieldResult { direction = direction };
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Helper Structs (matching ECS)
    // ─────────────────────────────────────────────────────────────────────────
    
    private struct FlockingResult
    {
        public Vector3 separation;
        public Vector3 alignment;
        public Vector3 cohesion;
        public bool hasNeighbors;
    }
    
    private struct ObstacleResult
    {
        public Vector3 hardClampOffset;
        public Vector3 avoidanceForce;
    }
    
    private struct FlowFieldResult
    {
        public Vector3 direction;
    }
}

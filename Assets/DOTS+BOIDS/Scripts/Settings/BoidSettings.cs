using UnityEngine;

[CreateAssetMenu(menuName = "Boids/Boid Settings")]
public class BoidSettings : ScriptableObject
{
    [Header("Movement")]
    [Tooltip("Maximum speed. Boids are always clamped below this.")]
    public float maxSpeed     = 4f;
    [Tooltip("Minimum speed. Boids never stall — they always maintain at least this.")]
    public float minSpeed     = 2f;
    [Tooltip("How fast they physically turn. Higher = snappier rotation visually.")]
    public float rotationSpeed = 5f;
    [Tooltip("Max steering force per second. This is the KEY tuning lever — it limits how hard " +
             "any single force (separation, alignment, cohesion) can push per frame. " +
             "Low = gentle lazy flock. High = snappy reactive flock.")]
    public float maxSteerForce = 4f;

    [Header("Vision")]
    [Tooltip("How wide they can see flock-mates. 270 = see almost everything except directly behind.")]
    [Range(0f, 360f)] public float flockingFieldOfView = 270f;

    // -----------------------------------------------------------------------
    // HOW SteerTowards WORKS (why weights are now stable):
    //
    // Every force (separation, alignment, cohesion) goes through:
    //   SteerTowards(direction) = normalize(direction) * maxSpeed - currentVelocity
    //   then clamped to maxSteerForce
    //
    // This means ALL three forces are in the same unit (acceleration, capped at maxSteerForce).
    // So weight=1 for alignment and weight=1 for cohesion actually mean the same thing.
    // You can tune them relative to each other without one randomly dominating the others.
    // -----------------------------------------------------------------------

    [Header("Zone 0 — FlowField")]
    public float flowFieldWeight = 1f;
    
    [Header("Zone 1 — Separation (Close, 360°)")]
    public float separationRadius = 1.2f;
    public float separationWeight = 1.5f;

    [Header("Zone 2 — Flocking (Medium, uses FOV above)")]
    [Tooltip("Must match cellSize in SpatialHashSystem (currently 5).")]
    public float flockingRadius   = 5f;
    public float alignmentWeight  = 1f;
    public float cohesionWeight   = 1f;

    [Header("Zone 3 — Obstacle Avoidance (Front only)")]
    public float obstaclePerceptionRadius = 4f;
    [Tooltip("Keep this clearly higher than the flocking weights so walls always win.")]
    public float avoidanceWeight  = 3f;
}
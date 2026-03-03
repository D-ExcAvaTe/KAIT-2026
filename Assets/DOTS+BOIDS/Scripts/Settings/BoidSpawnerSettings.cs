using UnityEngine;

[CreateAssetMenu(menuName = "Boids/Spawner Settings")]
public class BoidSpawnerSettings : ScriptableObject
{
    [Header("Count")]
    [Tooltip("Exact number of boids to spawn. Spawns once at start, never again.")]
    public int spawnCount = 20;

    [Header("Radius")]
    [Tooltip("How far from the spawner position boids can appear. Set to 0 to spawn all at the exact same spot.")]
    public float spawnRadius = 3f;

    [Header("Facing Direction")]
    [Tooltip("If true, all boids face the same fixed yaw angle. If false, each gets a random yaw between yawMin and yawMax.")]
    public bool  fixedYaw = false;
    public float yawMin   = 0f;
    public float yawMax   = 360f;
}

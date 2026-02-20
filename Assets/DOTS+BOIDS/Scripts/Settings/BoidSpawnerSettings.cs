using UnityEngine;

[CreateAssetMenu(menuName = "Boids/Spawner Settings")]
public class BoidSpawnerSettings : ScriptableObject
{
    [Header("Spawn Area")]
    public float spawnRadius = 5f;

    [Header("Spawn Count")]
    public int spawnCountMin = 1;
    public int spawnCountMax = 5;

    [Header("Timing")]
    public float spawnInterval = 0.5f;

    [Header("Spawn Rotation")]
    public bool randomYaw = true;
    public float fixedYawAngle = 0f;      
    public float randomYawMin = 0f;      
    public float randomYawMax = 360f;
}
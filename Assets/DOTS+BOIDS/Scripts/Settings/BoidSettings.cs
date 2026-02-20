using UnityEngine;

[CreateAssetMenu(menuName = "Boids/Boid Settings")]
public class BoidSettings : ScriptableObject
{
    [Header("Movement")]
    public float moveSpeed = 4f;
    public float rotationSpeed = 4f;

    [Header("Separation")]
    public float perceptionRadius = 1.5f;
    public float separationWeight = 3f;
}
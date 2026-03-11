using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class BoidAuthoring : MonoBehaviour
{
    public BoidSettings settings;

    public class Baker : Baker<BoidAuthoring>
    {
        public override void Bake(BoidAuthoring authoring)
        {
            if (authoring.settings == null)
            {
                Debug.LogError("BoidSettings ScriptableObject not assigned on " + authoring.name);
                return;
            }

            Entity entity = GetEntity(TransformUsageFlags.Dynamic);

            AddComponent(entity, new BoidData
            {
                maxSpeed      = authoring.settings.maxSpeed,
                minSpeed      = authoring.settings.minSpeed,
                rotationSpeed = authoring.settings.rotationSpeed,
                maxSteerForce = authoring.settings.maxSteerForce,
                velocity      = new float3(0, 0, authoring.settings.maxSpeed),

                flowFieldWeight = authoring.settings.flowFieldWeight,
                
                separationRadius = authoring.settings.separationRadius,
                separationWeight = authoring.settings.separationWeight,

                flockingRadius   = authoring.settings.flockingRadius,
                alignmentWeight  = authoring.settings.alignmentWeight,
                cohesionWeight   = authoring.settings.cohesionWeight,

                flockingFOVThreshold = math.cos(math.radians(authoring.settings.flockingFieldOfView / 2f)),

                obstaclePerceptionRadius = authoring.settings.obstaclePerceptionRadius,
                avoidanceWeight          = authoring.settings.avoidanceWeight,
            });
        }
    }
}

public struct BoidData : IComponentData
{
    public float maxSpeed;
    public float minSpeed;
    public float rotationSpeed;
    public float maxSteerForce;   // caps how hard any single force can steer per frame
    public float3 velocity;

    public float flowFieldWeight;
    public float separationRadius;
    public float separationWeight;

    public float flockingRadius;
    public float alignmentWeight;
    public float cohesionWeight;

    public float flockingFOVThreshold;

    public float obstaclePerceptionRadius;
    public float avoidanceWeight;
}
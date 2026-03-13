using Unity.Entities;


// ─────────────────────────────────────────────────────────────────────────────
// ProjectilePrefabRegistryAuthoring
// Place ONE of these inside your SubScene.
// Stores the baked projectile entity so TowerTargetingSystem can instantiate it.
// ─────────────────────────────────────────────────────────────────────────────
public class ProjectilePrefabRegistryAuthoring : UnityEngine.MonoBehaviour
{
    [UnityEngine.Tooltip("The projectile prefab with ProjectileAuthoring on it")]
    public UnityEngine.GameObject ProjectilePrefab;

    class Baker : Baker<ProjectilePrefabRegistryAuthoring>
    {
        public override void Bake(ProjectilePrefabRegistryAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.None);
            AddComponent(entity, new ProjectilePrefabData
            {
                PrefabEntity = GetEntity(authoring.ProjectilePrefab, TransformUsageFlags.Dynamic),
            });
        }
    }
}

public struct ProjectilePrefabData : IComponentData
{
    public Entity PrefabEntity;
}
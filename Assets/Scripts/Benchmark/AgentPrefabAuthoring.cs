using Unity.Entities;
using UnityEngine;

public class AgentPrefabAuthoring : MonoBehaviour
{
    public GameObject AgentPrefab;
    
    class Baker : Baker<AgentPrefabAuthoring>
    {
        public override void Bake(AgentPrefabAuthoring authoring)
        {
            Entity e = GetEntity(TransformUsageFlags.None);
            AddComponent(e, new AgentPrefab()
            {
                Entity = GetEntity(authoring.AgentPrefab, TransformUsageFlags.Dynamic),
            });
        }
    }
}

public struct AgentPrefab : IComponentData, IEnableableComponent
{
    public Entity Entity;
}

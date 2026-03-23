using Unity.Entities;
using UnityEngine;

public class AgentPrefabAuthoring : MonoBehaviour
{
    public GameObject AgentPrefab;
    public AgentType AgentType;
    
    class Baker : Baker<AgentPrefabAuthoring>
    {
        public override void Bake(AgentPrefabAuthoring authoring)
        {
            Entity e = GetEntity(TransformUsageFlags.None);
            AddComponent(e, new AgentPrefab()
            {
                Entity = GetEntity(authoring.AgentPrefab, TransformUsageFlags.Dynamic),
                AgentType = authoring.AgentType,
            });
        }
    }
}

public enum AgentType : byte
{
    FlowField,
    AStar
}

public struct AgentPrefab : IComponentData
{
    public Entity Entity;
    public AgentType AgentType;
}

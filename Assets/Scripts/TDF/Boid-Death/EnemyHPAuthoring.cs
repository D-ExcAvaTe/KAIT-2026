using Unity.Entities;
using UnityEngine;

public class EnemyHPAuthoring : MonoBehaviour
{
    [Range(1, 10)] public int MaxHP = 1;

    class Baker : Baker<EnemyHPAuthoring>
    {
        public override void Bake(EnemyHPAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.Dynamic);
            AddComponent(entity, new EnemyHP
            {
                Current = authoring.MaxHP,
                Max = authoring.MaxHP,
            });
        }
    }
}

public struct EnemyHP : IComponentData
{
    public int Current;
    public int Max;
}

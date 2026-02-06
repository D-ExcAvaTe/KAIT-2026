using Unity.Entities;
using UnityEngine;

public class StatAuthoring : MonoBehaviour
{
    public float moveSpeed;
    public float hp;
    public float damage;

    public class Baker : Baker<StatAuthoring>
    {
        public override void Bake(StatAuthoring authoring)
        {
            Entity entity = GetEntity(authoring, TransformUsageFlags.Dynamic);
            AddComponent(entity, new Stat()
            {
                hp = authoring.hp,
                moveSpeed = authoring.moveSpeed,
                damage = authoring.damage,
            });
        }
    }
}

public struct Stat : IComponentData
{
    public float moveSpeed;
    public float hp;
    public float damage;
}


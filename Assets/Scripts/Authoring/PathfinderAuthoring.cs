using Unity.Entities;
using UnityEngine;

namespace Authoring
{
    public class PathfinderAuthoring : MonoBehaviour
    {
        public class PathfinderBaker : Baker<PathfinderAuthoring>
        {
            public override void Bake(PathfinderAuthoring authoring)
            {
                Entity entity = GetEntity(TransformUsageFlags.Dynamic);
                AddComponent(entity, new Pathfinder());
                SetComponentEnabled<Pathfinder>(entity, true);
            }
        }
    }
    
    public struct Pathfinder : IComponentData, IEnableableComponent {}
}
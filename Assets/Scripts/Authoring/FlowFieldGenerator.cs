using Unity.Entities;
using UnityEngine;

public class FlowFieldGenerator : MonoBehaviour
{
    class Baker : Baker<FlowFieldGenerator>
    {
        public override void Bake(FlowFieldGenerator authoring)
        {
            Entity e = GetEntity(TransformUsageFlags.None);
            AddComponent(e, new FlowFieldGeneratorComponent());
            AddComponent(e, new GeneratorMarker());
        }
    }
}

public struct FlowFieldGeneratorComponent : IComponentData, IEnableableComponent { }
public struct GeneratorMarker : IComponentData { }

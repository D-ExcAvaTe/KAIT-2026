using Unity.Entities;
using Unity.Rendering;
using UnityEngine;

// ── Generic tags ──────────────────────────────────────────────────────────────
// Any entity with VisualTag will be SHOWN when debug is OFF, HIDDEN when ON.
// Any entity with DebugTag  will be HIDDEN when debug is OFF, SHOWN when ON.
// Works on obstacles, enemies, boids, anything — just add the right child script.
public struct VisualTag : IComponentData { }
public struct DebugTag  : IComponentData { }

// ── Put this on the VISUAL child (your gameplay mesh) ────────────────────────
// Debug OFF → visible. Debug ON → hidden.
public class VisualChildAuthoring : MonoBehaviour
{
    public class Baker : Baker<VisualChildAuthoring>
    {
        public override void Bake(VisualChildAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.Renderable);
            AddComponent(entity, new VisualTag());
            // No DisableRendering = visible by default
        }
    }
}
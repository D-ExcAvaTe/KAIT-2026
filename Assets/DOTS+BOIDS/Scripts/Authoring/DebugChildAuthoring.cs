// ── DEBUG CHILD authoring — put this on [Debug OBJ] ──────────────────────────

using Unity.Entities;
using Unity.Rendering;
using UnityEngine;

public class DebugChildAuthoring : MonoBehaviour
{
    public class Baker : Baker<DebugChildAuthoring>
    {
        public override void Bake(DebugChildAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.Renderable);
            AddComponent(entity, new DebugTag());
            AddComponent(entity, new DisableRendering()); // hidden by default
        }
    }
}
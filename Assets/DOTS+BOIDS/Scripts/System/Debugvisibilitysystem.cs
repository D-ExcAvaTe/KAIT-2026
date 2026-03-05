using Unity.Burst;
using Unity.Entities;
using Unity.Rendering;

// Rename to DebugVisibilitySystem — now handles ALL VisualTag/DebugTag entities,
// not just obstacles. Enemies, boids, anything with these tags will toggle.
[BurstCompile]
partial struct DebugVisibilitySystem : ISystem
{
    private bool _lastKnownState;
    private bool _initialized;

    public void OnCreate(ref SystemState state)
    {
        Entity e = state.EntityManager.CreateEntity();
        state.EntityManager.AddComponentData(e, new DebugModeData { isDebugOn = false });
        state.RequireForUpdate<DebugModeData>();
    }

    public void OnUpdate(ref SystemState state)
    {
        bool debugOn = SystemAPI.GetSingleton<DebugModeData>().isDebugOn;
        if (_initialized && debugOn == _lastKnownState) return;
        _lastKnownState = debugOn;
        _initialized    = true;

        var ecb = new EntityCommandBuffer(Unity.Collections.Allocator.Temp);

        // VisualTag entities: visible when debug OFF, hidden when debug ON
        foreach (var (_, entity) in SystemAPI.Query<RefRO<VisualTag>>().WithEntityAccess())
        {
            bool disabled = state.EntityManager.HasComponent<DisableRendering>(entity);
            if ( debugOn && !disabled) ecb.AddComponent<DisableRendering>(entity);
            if (!debugOn &&  disabled) ecb.RemoveComponent<DisableRendering>(entity);
        }

        // DebugTag entities: hidden when debug OFF, visible when debug ON
        foreach (var (_, entity) in SystemAPI.Query<RefRO<DebugTag>>().WithEntityAccess())
        {
            bool disabled = state.EntityManager.HasComponent<DisableRendering>(entity);
            if (!debugOn && !disabled) ecb.AddComponent<DisableRendering>(entity);
            if ( debugOn &&  disabled) ecb.RemoveComponent<DisableRendering>(entity);
        }

        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }
}
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

// ═════════════════════════════════════════════════════════════════════════════
// VFXSystem - Auto-destroys VFX entities after lifetime
//
// Runs every frame, counts down VFXData.TimeRemaining
// Destroys entity when time reaches 0
// NO POOLING - destruction is instant and cheap in DOTS
// ═════════════════════════════════════════════════════════════════════════════

[BurstCompile]
partial struct VFXSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<VFXData>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        float dt = SystemAPI.Time.DeltaTime;
        var ecb = new EntityCommandBuffer(Allocator.Temp);

        foreach (var (vfx, entity) in 
            SystemAPI.Query<RefRW<VFXData>>().WithEntityAccess())
        {
            vfx.ValueRW.TimeRemaining -= dt;
            
            if (vfx.ValueRO.TimeRemaining <= 0f)
            {
                ecb.DestroyEntity(entity);
            }
        }

        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }
}

using Unity.Collections;
using Unity.Entities;

// ─────────────────────────────────────────────────────────────────────────────
// BoidDeathSystem
//
// The ONLY system that destroys boid entities.
// Runs after BoidSteeringSystem and BaseHitSystem so HP has already been
// written this frame before we check it.
//
// Any system that wants to kill a boid just sets EnemyHP.Current = 0.
// This system handles the cleanup uniformly:
//   → increments WaveTrackerData.EnemiesDefeated
//   → destroys the entity via ECB
//
// Keeping destruction in one place means we never double-count or leak entities
// when multiple damage sources (base touch, projectile, AOE) hit the same frame.
// ─────────────────────────────────────────────────────────────────────────────
[UpdateAfter(typeof(BaseHitSystem))]
partial struct BoidDeathSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<EnemyHP>();
    }

    public void OnUpdate(ref SystemState state)
    {
        var ecb   = new EntityCommandBuffer(Allocator.Temp);
        int deaths = 0;

        foreach (var (hp, entity) in
            SystemAPI.Query<RefRO<EnemyHP>>().WithEntityAccess())
        {
            if (hp.ValueRO.Current <= 0)
            {
                deaths++;
                ecb.DestroyEntity(entity);
            }
        }

        if (deaths > 0 && SystemAPI.HasSingleton<WaveTrackerData>())
        {
            var tracker = SystemAPI.GetSingleton<WaveTrackerData>();
            tracker.EnemiesDefeated += deaths;
            SystemAPI.SetSingleton(tracker);
        }

        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }
}

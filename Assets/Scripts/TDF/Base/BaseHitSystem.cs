using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

// ─────────────────────────────────────────────────────────────────────────────
// BaseHitSystem
//
// Detects boids that have reached the base.
// Base touch = instant kill regardless of HP (they breached the defenses).
//
// This system does NOT destroy entities directly.
// It sets EnemyHP.Current = 0 and deals damage to BaseData.HP.
// BoidDeathSystem (runs after this) handles actual entity destruction
// and WaveTrackerData.EnemiesDefeated increment — keeping that logic in one place.
// ─────────────────────────────────────────────────────────────────────────────
[UpdateAfter(typeof(BoidSteeringSystem))]
partial struct BaseHitSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<BaseData>();
        state.RequireForUpdate<EnemyHP>();
    }

    public void OnUpdate(ref SystemState state)
    {
        BaseData baseData    = SystemAPI.GetSingleton<BaseData>();
        float3   basePosFlat = new float3(baseData.Position.x, 0f, baseData.Position.z);
        float    hitRadiusSq = baseData.HitRadius * baseData.HitRadius;

        int hits = 0;

        foreach (var (transform, hp) in
            SystemAPI.Query<RefRO<LocalTransform>, RefRW<EnemyHP>>())
        {
            // Already dead this frame (killed by something else) — skip
            if (hp.ValueRO.Current <= 0) continue;

            float3 boidPosFlat = new float3(
                transform.ValueRO.Position.x, 0f, transform.ValueRO.Position.z);

            if (math.distancesq(boidPosFlat, basePosFlat) < hitRadiusSq)
            {
                // Instant kill — BoidDeathSystem will destroy + count this
                hp.ValueRW.Current = 0;
                hits++;
            }
        }

        if (hits > 0)
        {
            var updated = baseData;
            updated.HP = math.max(0, baseData.HP - hits);
            SystemAPI.SetSingleton(updated);
        }
    }
}
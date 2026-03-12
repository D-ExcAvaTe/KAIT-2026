using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

// ─────────────────────────────────────────────────────────────────────────────
// BaseHitSystem
//
// Every frame: iterates all boid entities and checks distance to the base.
// If a boid is within HitRadius:
//   → BaseData.HP -= 1
//   → WaveTrackerData.EnemiesDefeated += 1
//   → entity is destroyed
//
// Runs on the main thread (not parallel) because:
//   - Multiple boids can hit the same frame → we must accumulate hits and
//     write once to avoid race conditions on the HP singleton.
//   - ECB Playback for entity destruction must also happen on main thread.
//   - In practice the number of boids touching the base per frame is tiny.
//
// UpdateAfter BoidSteeringSystem so boids have already moved this frame
// before we sample their positions.
// ─────────────────────────────────────────────────────────────────────────────
[UpdateAfter(typeof(BoidSteeringSystem))]
partial struct BaseHitSystem : ISystem
{
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<BaseData>();
    }

    public void OnUpdate(ref SystemState state)
    {
        BaseData baseData = SystemAPI.GetSingleton<BaseData>();

        // Work in XZ only — boids and base are on the ground plane
        float3 basePosFlat    = new float3(baseData.Position.x, 0f, baseData.Position.z);
        float  hitRadiusSq    = baseData.HitRadius * baseData.HitRadius;

        var ecb  = new EntityCommandBuffer(Allocator.Temp);
        int hits = 0;

        foreach (var (transform, entity) in
            SystemAPI.Query<RefRO<LocalTransform>>()
                     .WithAll<BoidData>()
                     .WithEntityAccess())
        {
            float3 boidPosFlat = new float3(
                transform.ValueRO.Position.x, 0f, transform.ValueRO.Position.z);

            if (math.distancesq(boidPosFlat, basePosFlat) < hitRadiusSq)
            {
                hits++;
                ecb.DestroyEntity(entity);
            }
        }

        if (hits > 0)
        {
            // ── Deal damage to base ──────────────────────────────────────
            var updated = baseData;
            updated.HP = math.max(0, baseData.HP - hits);
            SystemAPI.SetSingleton(updated);

            // ── Count toward wave completion ─────────────────────────────
            if (SystemAPI.HasSingleton<WaveTrackerData>())
            {
                var tracker = SystemAPI.GetSingleton<WaveTrackerData>();
                tracker.EnemiesDefeated += hits;
                SystemAPI.SetSingleton(tracker);
            }
        }

        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }
}

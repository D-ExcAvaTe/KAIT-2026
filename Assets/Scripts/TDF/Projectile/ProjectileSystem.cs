using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

// ═════════════════════════════════════════════════════════════════════════════
// ProjectileSystem - WITH PARTICLE SYSTEM VFX SPAWNING
//
// Spawns GameObject ParticleSystem VFX via VFXSpawner on projectile impact
// VFX auto-destroys after particle lifetime (no pooling needed)
// ═════════════════════════════════════════════════════════════════════════════

[UpdateAfter(typeof(TowerTargetingSystem))]
[UpdateBefore(typeof(BoidDeathSystem))]
partial struct ProjectileSystem : ISystem
{
    private EntityQuery _spatialQuery;

    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<ProjectileData>();
        _spatialQuery = state.GetEntityQuery(typeof(SpatialHashData));
    }

    public void OnUpdate(ref SystemState state)
    {
        float dt      = SystemAPI.Time.DeltaTime;
        bool  hasHash = _spatialQuery.HasSingleton<SpatialHashData>();
        SpatialHashData hashData = hasHash ? _spatialQuery.GetSingleton<SpatialHashData>() : default;

        var ecb = new EntityCommandBuffer(Allocator.Temp);
        
        // Collect VFX spawn requests
        var vfxRequests = new NativeList<VFXSpawnRequest>(Allocator.Temp);

        foreach (var (proj, transform, projEntity) in
            SystemAPI.Query<RefRW<ProjectileData>, RefRW<LocalTransform>>().WithEntityAccess())
        {
            float3 myPos = transform.ValueRO.Position;

            // ── Determine target position ─────────────────────────────────
            float3 targetPos   = proj.ValueRO.LastKnownTargetPos;
            bool   targetAlive = false;

            if (proj.ValueRO.TargetEntity != Entity.Null &&
                SystemAPI.Exists(proj.ValueRO.TargetEntity) &&
                SystemAPI.HasComponent<EnemyHP>(proj.ValueRO.TargetEntity) &&
                SystemAPI.GetComponent<EnemyHP>(proj.ValueRO.TargetEntity).Current > 0)
            {
                targetPos   = SystemAPI.GetComponent<LocalTransform>(proj.ValueRO.TargetEntity).Position;
                targetAlive = true;
                proj.ValueRW.LastKnownTargetPos = targetPos;
            }

            // ── Move + rotate to face direction of travel ─────────────────
            float3 dir    = targetPos - myPos;
            float  distSq = math.lengthsq(dir);
            float  hitSq  = proj.ValueRO.HitRadius * proj.ValueRO.HitRadius;

            if (distSq > 0.0001f)
            {
                float3 moveDir = math.normalize(dir);
                float  step    = proj.ValueRO.Speed * dt;
                transform.ValueRW.Position = myPos + moveDir * step;
                transform.ValueRW.Rotation = quaternion.LookRotationSafe(moveDir, math.up());
            }

            // ── Hit detection ─────────────────────────────────────────────
            bool hit = distSq < hitSq;
            if (!targetAlive && distSq < hitSq * 4f) hit = true; // overshot dead target

            if (!hit) continue;

            // ── Apply damage ──────────────────────────────────────────────
            if (proj.ValueRO.AOERadius > 0f && hasHash)
            {
                ApplyAOEDamage(ref state, targetPos,
                               proj.ValueRO.AOERadius, proj.ValueRO.Damage, hashData);
            }
            else if (targetAlive)
            {
                var hp = SystemAPI.GetComponent<EnemyHP>(proj.ValueRO.TargetEntity);
                hp.Current -= proj.ValueRO.Damage;
                SystemAPI.SetComponent(proj.ValueRO.TargetEntity, hp);
            }

            // ✅ Queue VFX spawn request
            if (proj.ValueRO.HitVFXIndex >= 0)
            {
                //Debug.Log("proj: "+proj.ValueRO.HitVFXIndex);
                vfxRequests.Add(new VFXSpawnRequest
                {
                    VFXIndex  = proj.ValueRO.HitVFXIndex,
                    Position  = targetPos,
                    AOERadius = proj.ValueRO.AOERadius
                });
            }

            ecb.DestroyEntity(projEntity);
        }

        ecb.Playback(state.EntityManager);
        ecb.Dispose();
        
        // ✅ Spawn ParticleSystem VFX (main thread only)
        if (VFXSpawner.Instance != null)
        {
            foreach (var request in vfxRequests)
            {
                // Scale VFX based on AOE radius
                float scale = request.AOERadius > 0f 
                    ? math.max(1f, request.AOERadius * 0.5f) 
                    : 1f;
                
                VFXSpawner.Instance.SpawnVFX(
                    request.VFXIndex, 
                    request.Position, 
                    Quaternion.identity, 
                    scale
                );
            }
        }
        
        vfxRequests.Dispose();
    }

    private void ApplyAOEDamage(ref SystemState state, float3 center,
                                 float radius, int damage, SpatialHashData hashData)
    {
        float radiusSq   = radius * radius;
        int   cellX      = (int)math.floor(center.x / hashData.cellSize);
        int   cellZ      = (int)math.floor(center.z / hashData.cellSize);
        int   scanRadius = (int)math.ceil(radius / hashData.cellSize) + 1;

        for (int i = -scanRadius; i <= scanRadius; i++)
        for (int j = -scanRadius; j <= scanRadius; j++)
        {
            long key = SpatialHash.Key(cellX + i, cellZ + j);
            if (!hashData.hashMap.TryGetFirstValue(key, out BoidGridData boid, out var it)) continue;
            do
            {
                if (math.distancesq(boid.position, center) > radiusSq) continue;
                if (!SystemAPI.Exists(boid.entity)) continue;
                if (!SystemAPI.HasComponent<EnemyHP>(boid.entity)) continue;
                var hp = SystemAPI.GetComponent<EnemyHP>(boid.entity);
                if (hp.Current <= 0) continue;
                hp.Current -= damage;
                SystemAPI.SetComponent(boid.entity, hp);
            }
            while (hashData.hashMap.TryGetNextValue(out boid, ref it));
        }
    }
}

public struct VFXSpawnRequest
{
    public int VFXIndex;
    public float3 Position;
    public float AOERadius;
}
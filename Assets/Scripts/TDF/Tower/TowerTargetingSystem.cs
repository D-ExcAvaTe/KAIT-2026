using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

// ─────────────────────────────────────────────────────────────────────────────
// TowerTargetingSystem
//
// Every frame for each Tower:
//   1. Scan the SpatialHashMap for live boids within AttackRange.
//   2. Pick the one with the HIGHEST BestCost value (= furthest from base
//      along the path, i.e. the most dangerous one not yet dealt with).
//   3. Store it as TowerData.TargetEntity.
//   4. Count down AttackTimer. When it hits 0 → spawn a projectile via ECB.
//
// "Furthest from base" targeting uses FlowFieldData.BestCost which is the
// integration field value — higher = more path steps to reach the base.
// This is free because the FlowField already computed it.
//
// Runs AFTER BoidSteeringSystem so boids have moved before we target them.
// ─────────────────────────────────────────────────────────────────────────────
[UpdateAfter(typeof(BoidSteeringSystem))]
partial struct TowerTargetingSystem : ISystem
{
    // Cached query for projectile prefab registry
    private EntityQuery _projectilePrefabQuery;

    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<TowerData>();
        state.RequireForUpdate<SpatialHashData>();

        _projectilePrefabQuery = state.GetEntityQuery(typeof(ProjectilePrefabData));
    }

    public void OnUpdate(ref SystemState state)
    {
        if (!SystemAPI.TryGetSingleton(out SpatialHashData hashData)) return;

        // BestCost for furthest-first targeting (optional — graceful if missing)
        // Cache BOTH singletons here — never call GetSingleton inside a hot loop.
        // Two separate calls so gridData is always assigned (compiler requires it).
        bool hasFlow  = SystemAPI.TryGetSingleton(out FlowFieldData flowField);
        bool hasGrid  = SystemAPI.TryGetSingleton(out GridData gridData);
        bool hasCosts = hasFlow && hasGrid;

        // Projectile prefab entity
        Entity projPrefab = Entity.Null;
        if (_projectilePrefabQuery.HasSingleton<ProjectilePrefabData>())
            projPrefab = _projectilePrefabQuery.GetSingleton<ProjectilePrefabData>().PrefabEntity;

        float dt  = SystemAPI.Time.DeltaTime;
        var   ecb = new EntityCommandBuffer(Allocator.Temp);

        foreach (var (towerData, towerTransform, towerEntity) in
            SystemAPI.Query<RefRW<TowerData>, RefRO<LocalTransform>>().WithEntityAccess())
        {
            float3 towerPos    = towerTransform.ValueRO.Position;
            float  rangeSq     = towerData.ValueRO.AttackRange * towerData.ValueRO.AttackRange;

            // ── 1. Find best target in range ─────────────────────────────
            Entity bestEntity   = Entity.Null;
            float3 bestPos      = float3.zero;
            int    bestCostVal  = -1; // higher = further from base = higher priority

            int cellX = (int)math.floor(towerPos.x / hashData.cellSize);
            int cellZ = (int)math.floor(towerPos.z / hashData.cellSize);

            // How many cells to scan is determined by AttackRange / cellSize
            int scanRadius = (int)math.ceil(towerData.ValueRO.AttackRange / hashData.cellSize) + 1;

            for (int i = -scanRadius; i <= scanRadius; i++)
            for (int j = -scanRadius; j <= scanRadius; j++)
            {
                long key = SpatialHash.Key(cellX + i, cellZ + j);
                if (!hashData.hashMap.TryGetFirstValue(key, out BoidGridData boid, out var it))
                    continue;

                do
                {
                    float3 toPosFlat = new float3(
                        boid.position.x - towerPos.x, 0f,
                        boid.position.z - towerPos.z);

                    if (math.lengthsq(toPosFlat) > rangeSq) continue;

                    // Only target live boids (EnemyHP check via entity)
                    if (!SystemAPI.HasComponent<EnemyHP>(boid.entity)) continue;
                    if (SystemAPI.GetComponent<EnemyHP>(boid.entity).Current <= 0) continue;

                    // Score: higher BestCost = closer to base entry = more urgent
                    int score = 0;
                    if (hasCosts)
                    {
                        if (GridHelper.TryWorldToGrid(boid.position, gridData, out int2 boidCell))
                        {
                            flowField.BestCost.TryGetValue(boidCell, out short cost);
                            score = cost;
                        }
                    }
                    else
                    {
                        // Fallback: pick closest
                        score = -(int)(math.lengthsq(toPosFlat) * 100f);
                    }

                    if (score > bestCostVal)
                    {
                        bestCostVal = score;
                        bestEntity  = boid.entity;
                        bestPos     = boid.position;
                    }

                } while (hashData.hashMap.TryGetNextValue(out boid, ref it));
            }

            // Store target (Null if nothing in range)
            towerData.ValueRW.TargetEntity = bestEntity;

            // ── 2. Count down attack timer ────────────────────────────────
            towerData.ValueRW.AttackTimer -= dt;

            if (towerData.ValueRO.AttackTimer > 0f || bestEntity == Entity.Null) continue;
            if (projPrefab == Entity.Null) continue;

            // ── 3. Fire projectile ────────────────────────────────────────
            towerData.ValueRW.AttackTimer = towerData.ValueRO.AttackInterval;

            Entity proj      = ecb.Instantiate(projPrefab);
            float3 spawnPos   = towerPos + towerData.ValueRO.SpawnOffset;
            ecb.SetComponent(proj, LocalTransform.FromPosition(spawnPos));
            ecb.SetComponent(proj, new ProjectileData
            {
                Speed              = towerData.ValueRO.ProjectileSpeed,
                HitRadius          = 0.4f,
                Damage             = towerData.ValueRO.Damage,
                AOERadius          = towerData.ValueRO.AOERadius,
                SourceTower        = towerEntity,
                TargetEntity       = bestEntity,
                LastKnownTargetPos = bestPos,
            });
        }

        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }
}

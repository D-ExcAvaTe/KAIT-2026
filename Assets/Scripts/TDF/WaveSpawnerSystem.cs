using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

// ─────────────────────────────────────────────────────────────────────────────
// WaveSpawnerSystem
//
// Reads WaveSpawnRequest (written by GameStateManager) and WaveTrackerData.
// When IsActive = true, spawns one enemy per SpawnInterval tick at a random
// SpawnPoint until EnemiesSpawned reaches EnemiesTotal.
//
// NOT [BurstCompile] — EntityManager.Instantiate is a structural change
// and requires managed access. Fine here since it fires at most once every
// SpawnInterval seconds (typically 0.3–1s).
// ─────────────────────────────────────────────────────────────────────────────
partial struct WaveSpawnerSystem : ISystem
{
    private Random       _random;
    private EntityQuery  _spawnPointQuery;

    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<WaveSpawnRequest>();
        state.RequireForUpdate<WaveTrackerData>();

        _random          = Random.CreateFromIndex(12345u);
        _spawnPointQuery = state.GetEntityQuery(ComponentType.ReadOnly<SpawnPoint>());
    }

    public void OnUpdate(ref SystemState state)
    {
        // ── Guard: only run when GameStateManager activates us ───────────
        var request = SystemAPI.GetSingleton<WaveSpawnRequest>();
        if (!request.IsActive) return;

        ref WaveTrackerData tracker = ref SystemAPI.GetSingletonRW<WaveTrackerData>().ValueRW;

        // All enemies for this wave already queued — nothing left to do
        if (tracker.EnemiesSpawned >= tracker.EnemiesTotal) return;

        // ── Tick spawn timer ─────────────────────────────────────────────
        tracker.SpawnTimer -= SystemAPI.Time.DeltaTime;
        if (tracker.SpawnTimer > 0f) return;

        // ── Get wave config from the buffer ──────────────────────────────
        // WaveElement buffer lives on the same entity as WaveSpawnRequest
        Entity configEntity = SystemAPI.GetSingletonEntity<WaveSpawnRequest>();
        DynamicBuffer<WaveElement> waveBuffer = SystemAPI.GetBuffer<WaveElement>(configEntity);

        if (request.WaveIndex >= waveBuffer.Length) return;
        WaveElement wave = waveBuffer[request.WaveIndex];

        // ── Reset timer for next spawn ───────────────────────────────────
        tracker.SpawnTimer = wave.SpawnInterval;

        // ── Pick a random spawn point ────────────────────────────────────
        float3 spawnPos = GetRandomSpawnPosition();

        // ── Instantiate ──────────────────────────────────────────────────
        Entity enemy = state.EntityManager.Instantiate(wave.EnemyPrefab);
        SystemAPI.SetComponent(enemy, LocalTransform.FromPosition(spawnPos));

        tracker.EnemiesSpawned++;
    }

    private float3 GetRandomSpawnPosition()
    {
        NativeArray<SpawnPoint> points =
            _spawnPointQuery.ToComponentDataArray<SpawnPoint>(Allocator.Temp);

        float3 pos = float3.zero;
        if (points.Length > 0)
        {
            int idx = _random.NextInt(0, points.Length);
            pos = points[idx].Position;
        }

        points.Dispose();
        return pos;
    }
}

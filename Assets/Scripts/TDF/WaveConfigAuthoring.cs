using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// WaveConfigAuthoring
// Place this inside your SubScene on an empty GameObject.
// Bakes wave definitions (with Entity prefab refs) into a DynamicBuffer,
// and creates the WaveSpawnRequest + WaveTrackerData singletons.
// ─────────────────────────────────────────────────────────────────────────────
public class WaveConfigAuthoring : MonoBehaviour
{
    public WaveConfigSO Config;

    class Baker : Baker<WaveConfigAuthoring>
    {
        public override void Bake(WaveConfigAuthoring authoring)
        {
            Entity entity = GetEntity(TransformUsageFlags.None);

            // Bake each wave definition into a buffer element.
            // GetEntity converts the prefab GO into an ECS Entity ref — DOTS baking handles this.
            var buffer = AddBuffer<WaveElement>(entity);
            foreach (var wave in authoring.Config.Waves)
            {
                buffer.Add(new WaveElement
                {
                    EnemyCount    = wave.EnemyCount,
                    SpawnInterval = wave.SpawnInterval,
                    EnemyPrefab   = GetEntity(wave.EnemyPrefab, TransformUsageFlags.Dynamic),
                });
            }

            // WaveSpawnRequest: idle at start, GameStateManager activates it each wave
            AddComponent(entity, new WaveSpawnRequest
            {
                IsActive  = false,
                WaveIndex = 0,
            });

            // WaveTrackerData: lives here, reset by GameStateManager at each wave start
            AddComponent(entity, new WaveTrackerData());
        }
    }
}

// ─── ECS Data ────────────────────────────────────────────────────────────────

/// <summary>One entry per wave — stored as a DynamicBuffer on the config entity.</summary>
public struct WaveElement : IBufferElementData
{
    public int    EnemyCount;
    public float  SpawnInterval;
    public Entity EnemyPrefab;
}

/// <summary>
/// Written by GameStateManager (Mono) to tell WaveSpawnerSystem which wave to run.
/// IsActive = false → system no-ops.
/// </summary>
public struct WaveSpawnRequest : IComponentData
{
    public bool IsActive;
    public int  WaveIndex;
}

/// <summary>
/// Live counters for the current wave.
/// GameStateManager reads these to detect wave completion.
/// WaveSpawnerSystem writes EnemiesSpawned.
/// BaseHitSystem writes EnemiesDefeated.
/// </summary>
public struct WaveTrackerData : IComponentData
{
    public int   EnemiesTotal;
    public int   EnemiesSpawned;
    public int   EnemiesDefeated;
    public float SpawnTimer;     // counts DOWN; spawns when <= 0
}


using System;
using Unity.Entities;
using UnityEngine;

public enum GamePhase
{
    BeforeStart,
    Warmup,
    Wave,
    Victory,
    GameOver
}

// ─────────────────────────────────────────────────────────────────────────────
// GameStateManager — MonoBehaviour singleton
//
// Owns the game state machine. Deliberately NOT an ECS system because:
//   1. State transitions are infrequent — no performance benefit from Burst here.
//   2. UI can subscribe to C# events directly without bridging to ECS.
//   3. Simple Update() polling of ECS singletons is cheaper than wiring ECB
//      events both ways for something that changes a handful of times per match.
//
// It WRITES to ECS (WaveSpawnRequest, WaveTrackerData) to signal systems.
// It READS from ECS (BaseData, WaveTrackerData) to detect game-over / wave end.
// ─────────────────────────────────────────────────────────────────────────────
public class GameStateManager : MonoBehaviour
{
    public static GameStateManager Instance { get; private set; }

    // ── Inspector ────────────────────────────────────────────────────────────
    [Header("Config")]
    [SerializeField] private WaveConfigSO m_config;

    // ── Public state (read-only from outside) ────────────────────────────────
    public GamePhase Phase      { get; private set; } = GamePhase.BeforeStart;
    public int  CurrentWave     { get; private set; }
    public int  TotalWaves      => m_config.Waves.Count;
    public float WarmupTimer    { get; private set; }
    public int  BaseHP          { get; private set; }
    public int  BaseMaxHP       { get; private set; }
    public int  EnemiesDefeated { get; private set; }
    public int  EnemiesTotal    { get; private set; }

    // ── Events — UI subscribes to these ─────────────────────────────────────
    public event Action<GamePhase> OnPhaseChanged;
    public event Action<int, int>  OnWaveChanged;       // (currentWave, totalWaves)
    public event Action<int, int>  OnHPChanged;          // (currentHP,   maxHP)
    public event Action<int, int>  OnEnemyCountChanged;  // (defeated,    total)
    public event Action<float>     OnWarmupTick;          // (timeRemaining)

    // ── ECS handles ─────────────────────────────────────────────────────────
    private EntityManager _em;
    private EntityQuery   _baseQuery;
    private EntityQuery   _trackerQuery;
    private EntityQuery   _requestQuery;

    // ─────────────────────────────────────────────────────────────────────────
    // Unity lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        _em           = World.DefaultGameObjectInjectionWorld.EntityManager;
        _baseQuery    = _em.CreateEntityQuery(typeof(BaseData));
        _trackerQuery = _em.CreateEntityQuery(typeof(WaveTrackerData));
        _requestQuery = _em.CreateEntityQuery(typeof(WaveSpawnRequest));

        // Cache initial HP from baked data
        if (_baseQuery.HasSingleton<BaseData>())
        {
            var baseData = _baseQuery.GetSingleton<BaseData>();
            BaseHP    = baseData.HP;
            BaseMaxHP = baseData.MaxHP;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        switch (Phase)
        {
            case GamePhase.Warmup: UpdateWarmup(); break;
            case GamePhase.Wave:   UpdateWave();   break;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Public API — called by UI buttons / input scripts
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>Call this from your Start button or input handler.</summary>
    public void StartGame()
    {
        if (Phase != GamePhase.BeforeStart) return;
        CurrentWave = 0;
        EnterWarmup();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Phase updates
    // ─────────────────────────────────────────────────────────────────────────

    private void UpdateWarmup()
    {
        WarmupTimer -= Time.deltaTime;
        OnWarmupTick?.Invoke(WarmupTimer);

        if (WarmupTimer <= 0f)
            BeginWave(CurrentWave);
    }

    private void UpdateWave()
    {
        // ── Check base HP ──────────────────────────────────────────────────
        if (_baseQuery.HasSingleton<BaseData>())
        {
            int hp = _baseQuery.GetSingleton<BaseData>().HP;
            if (hp != BaseHP)
            {
                BaseHP = hp;
                OnHPChanged?.Invoke(BaseHP, BaseMaxHP);

                if (BaseHP <= 0)
                {
                    StopSpawning();
                    TransitionTo(GamePhase.GameOver);
                    return;
                }
            }
        }

        // ── Check wave completion ─────────────────────────────────────────
        if (!_trackerQuery.HasSingleton<WaveTrackerData>()) return;

        var tracker = _trackerQuery.GetSingleton<WaveTrackerData>();

        // Fire enemy-count event only when it actually changes
        if (tracker.EnemiesDefeated != EnemiesDefeated || tracker.EnemiesTotal != EnemiesTotal)
        {
            EnemiesDefeated = tracker.EnemiesDefeated;
            EnemiesTotal    = tracker.EnemiesTotal;
            OnEnemyCountChanged?.Invoke(EnemiesDefeated, EnemiesTotal);
        }

        // Wave is only "clearable" once all enemies have been spawned AND defeated
        bool allSpawned  = tracker.EnemiesSpawned  >= tracker.EnemiesTotal;
        bool allDefeated = tracker.EnemiesDefeated >= tracker.EnemiesTotal;
        if (!allSpawned || !allDefeated) return;

        StopSpawning();

        if (CurrentWave >= TotalWaves - 1)
        {
            TransitionTo(GamePhase.Victory);
        }
        else
        {
            CurrentWave++;
            EnterWarmup();
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Transitions
    // ─────────────────────────────────────────────────────────────────────────

    private void EnterWarmup()
    {
        WarmupTimer = m_config.WarmupDuration;
        TransitionTo(GamePhase.Warmup);
        OnWaveChanged?.Invoke(CurrentWave, TotalWaves);
    }

    private void BeginWave(int waveIndex)
    {
        if (waveIndex >= m_config.Waves.Count) return;

        var def = m_config.Waves[waveIndex];

        // Reset tracker for this wave
        if (_trackerQuery.HasSingleton<WaveTrackerData>())
        {
            _trackerQuery.SetSingleton(new WaveTrackerData
            {
                EnemiesTotal    = def.EnemyCount,
                EnemiesSpawned  = 0,
                EnemiesDefeated = 0,
                SpawnTimer      = 0f,   // spawn immediately on first tick
            });
        }

        // Activate spawner
        if (_requestQuery.HasSingleton<WaveSpawnRequest>())
        {
            _requestQuery.SetSingleton(new WaveSpawnRequest
            {
                IsActive  = true,
                WaveIndex = waveIndex,
            });
        }

        TransitionTo(GamePhase.Wave);
    }

    private void StopSpawning()
    {
        if (_requestQuery.HasSingleton<WaveSpawnRequest>())
            _requestQuery.SetSingleton(new WaveSpawnRequest { IsActive = false });
    }

    private void TransitionTo(GamePhase next)
    {
        Phase = next;
        OnPhaseChanged?.Invoke(Phase);
    }
}

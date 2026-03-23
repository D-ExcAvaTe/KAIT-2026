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

public class GameStateManager : MonoBehaviour
{
    [SerializeField] private bool isStartGameOnLoadScene;
    public static GameStateManager Instance { get; private set; }

    [Header("Config")]
    [SerializeField] private WaveConfigSO m_config;

    // Public state
    public GamePhase Phase      { get; private set; } = GamePhase.BeforeStart;
    public int  CurrentWave     { get; private set; }
    public int  TotalWaves      => m_config != null ? m_config.Waves.Count : 0;
    public float WarmupTimer    { get; private set; }
    public int  BaseHP          { get; private set; }
    public int  BaseMaxHP       { get; private set; }
    public int  EnemiesDefeated { get; private set; }
    public int  EnemiesTotal    { get; private set; }

    // Events
    public event Action<GamePhase> OnPhaseChanged;
    public event Action<int, int>  OnWaveChanged;       
    public event Action<int, int>  OnHPChanged;          
    public event Action<int, int>  OnEnemyCountChanged;  
    public event Action<float>     OnWarmupTick;          

    // ECS handles
    private EntityManager _em;
    private EntityQuery   _baseQuery;
    private EntityQuery   _trackerQuery;
    private EntityQuery   _requestQuery;

    private bool _initialDataFetched = false;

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

        // Try to catch data immediately
        TryFetchBaseData();

        if (isStartGameOnLoadScene) StartGame();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        // FIX: Keep trying to fetch initial data if ECS wasn't ready at Start()
        if (!_initialDataFetched)
        {
            TryFetchBaseData();
        }

        switch (Phase)
        {
            case GamePhase.Warmup: UpdateWarmup(); break;
            case GamePhase.Wave:   UpdateWave();   break;
        }
    }

    private void TryFetchBaseData()
    {
        if (_baseQuery.HasSingleton<BaseData>())
        {
            var baseData = _baseQuery.GetSingleton<BaseData>();
            BaseHP    = baseData.HP;
            BaseMaxHP = baseData.MaxHP;
            
            // Only mark as fetched if MaxHP is actually set (baked)
            if (BaseMaxHP > 0)
            {
                _initialDataFetched = true;
                // Force UI update now that we have real numbers
                OnHPChanged?.Invoke(BaseHP, BaseMaxHP);
            }
        }
    }

    public void StartGame()
    {
        if (Phase != GamePhase.BeforeStart) return;
        CurrentWave = 0;
        EnterWarmup();
    }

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
            
            // Trigger update if HP changed OR if this is our first successful read
            if (hp != BaseHP || !_initialDataFetched)
            {
                BaseHP = hp;
                OnHPChanged?.Invoke(BaseHP, BaseMaxHP);

                if (BaseHP <= 0 && _initialDataFetched)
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

        if (tracker.EnemiesDefeated != EnemiesDefeated || tracker.EnemiesTotal != EnemiesTotal)
        {
            EnemiesDefeated = tracker.EnemiesDefeated;
            EnemiesTotal    = tracker.EnemiesTotal;
            OnEnemyCountChanged?.Invoke(EnemiesDefeated, EnemiesTotal);
        }

        bool allSpawned  = tracker.EnemiesSpawned  >= tracker.EnemiesTotal;
        bool allDefeated = tracker.EnemiesDefeated >= tracker.EnemiesTotal;
        
        // Safety: Ensure we don't finish a wave of "0" enemies before things initialize
        if (tracker.EnemiesTotal > 0 && allSpawned && allDefeated)
        {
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
    }

    private void EnterWarmup()
    {
        if (m_config == null) return;
        WarmupTimer = m_config.WarmupDuration;
        TransitionTo(GamePhase.Warmup);
        OnWaveChanged?.Invoke(CurrentWave, TotalWaves);
    }

    private void BeginWave(int waveIndex)
    {
        if (m_config == null || waveIndex >= m_config.Waves.Count) return;

        var def = m_config.Waves[waveIndex];

        if (_trackerQuery.HasSingleton<WaveTrackerData>())
        {
            _trackerQuery.SetSingleton(new WaveTrackerData
            {
                EnemiesTotal    = def.EnemyCount,
                EnemiesSpawned  = 0,
                EnemiesDefeated = 0,
                SpawnTimer      = 0f, 
            });
        }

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
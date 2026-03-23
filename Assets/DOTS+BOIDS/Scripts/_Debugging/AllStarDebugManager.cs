using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Entities;
using UnityEngine.UI;

public class AllStarDebugManager : MonoBehaviour
{
    [Header("Visuals")]
    [SerializeField] private GameObject lightVisual;
    [SerializeField] private GameObject lightDebug;
    [SerializeField] private float dayCycleSpeed = 1f;

    [Header("Debug UI")]
    [SerializeField] private Slider hpBar;
    [SerializeField] private TextMeshProUGUI phaseText, hpText, enemyCountText, timerText, waveText;

    [Header("Placement")]
    [SerializeField] private TowerConfigSO debugTowerConfig;

    private bool isDebug = false;

    private void Start()
    {
        // Initial UI Update
        UpdateInitialUI();

        // Subscribe to Input
        if (InputManager.Instance != null)
        {
            InputManager.Instance.ToggleDebug.performed += OnToggle;
        }

        // Subscribe to Game Events
        ToggleSubscriptions(true);
    }

    private void OnDestroy()
    {
        // Cleanup Input
        if (InputManager.Instance != null)
        {
            InputManager.Instance.ToggleDebug.performed -= OnToggle;
        }

        // Cleanup Game Events (Prevents MissingReferenceException)
        ToggleSubscriptions(false);
    }

    private void Update()
    {
        if (lightVisual != null)
        {
            lightVisual.transform.Rotate(0f, dayCycleSpeed * Time.deltaTime, 0f);
        }
    }

    private void ToggleSubscriptions(bool subscribe)
    {
        if (GameStateManager.Instance == null) return;

        if (subscribe)
        {
            GameStateManager.Instance.OnPhaseChanged      += HandlePhaseChanged;
            GameStateManager.Instance.OnHPChanged         += HandleHPChanged;
            GameStateManager.Instance.OnEnemyCountChanged += HandleEnemyCountChanged;
            GameStateManager.Instance.OnWarmupTick        += HandleWarmupTick;
            GameStateManager.Instance.OnWaveChanged       += HandleWaveChanged;
        }
        else
        {
            GameStateManager.Instance.OnPhaseChanged      -= HandlePhaseChanged;
            GameStateManager.Instance.OnHPChanged         -= HandleHPChanged;
            GameStateManager.Instance.OnEnemyCountChanged -= HandleEnemyCountChanged;
            GameStateManager.Instance.OnWarmupTick        -= HandleWarmupTick;
            GameStateManager.Instance.OnWaveChanged       -= HandleWaveChanged;
        }
    }

    #region Event Handlers (UI Updates)

    private void UpdateInitialUI()
    {
        if (GameStateManager.Instance == null) return;
        HandlePhaseChanged(GameStateManager.Instance.Phase);
        HandleWaveChanged(GameStateManager.Instance.CurrentWave, GameStateManager.Instance.TotalWaves);
        HandleHPChanged(GameStateManager.Instance.BaseHP, GameStateManager.Instance.BaseMaxHP);
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        if (phaseText != null) phaseText.text = phase.ToString();
    }

    private void HandleHPChanged(int hp, int max)
    {
        // Fixed: Use float cast and zero check to prevent DivideByZeroException
        if (hpBar != null) 
            hpBar.value = (max > 0) ? (float)hp / max : 0;
            
        if (hpText != null) 
            hpText.text = $"{hp} / {max}";
    }

    private void HandleEnemyCountChanged(int defeated, int total)
    {
        if (enemyCountText != null) enemyCountText.text = $"Enemies: {defeated}/{total}";
    }

    private void HandleWarmupTick(float timeRemaining)
    {
        if (timerText != null)
        {
            if (timeRemaining <= 0) timerText.text = string.Empty;
            else timerText.text = $"{timeRemaining:F1}";
        }
    }

    private void HandleWaveChanged(int current, int total)
    {
        if (waveText != null) waveText.text = $"Wave {current + 1}/{total}";
    }

    #endregion

    #region Debug Controls

    public void OnToggle(InputAction.CallbackContext context)
    {
        if (!context.performed) return;

        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null) return;

        var em = world.EntityManager;
        var query = em.CreateEntityQuery(typeof(DebugModeData));
        
        if (query.HasSingleton<DebugModeData>())
        {
            bool current = query.GetSingleton<DebugModeData>().isDebugOn;
            query.SetSingleton(new DebugModeData { isDebugOn = !current });
            Debug.Log($"Obstacle Debug Mode: {!current}");
        }

        query.Dispose();
        isDebug = !isDebug;
        ToggleLight();
    }

    private void ToggleLight()
    {
        if (lightVisual != null) lightVisual.SetActive(!isDebug);
        if (lightDebug != null) lightDebug.SetActive(isDebug);
    }

    public void SetTimeScale(float timeScale) => Time.timeScale = timeScale;

    public void PlaceDebugTower()
    {
        if (TowerPlacementManager.Instance != null)
            TowerPlacementManager.Instance.StartPlacement(debugTowerConfig);
    }

    #endregion
}
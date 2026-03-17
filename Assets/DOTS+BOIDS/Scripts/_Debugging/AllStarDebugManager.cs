using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Entities;
using UnityEngine.UI;

//Class ยำมั่วๆ เอามาเทสเฉยๆ "ชั่ ว ค ร า ว"
//Class ยำมั่วๆ เอามาเทสเฉยๆ "ชั่ ว ค ร า ว"
//Class ยำมั่วๆ เอามาเทสเฉยๆ "ชั่ ว ค ร า ว"
//Class ยำมั่วๆ เอามาเทสเฉยๆ "ชั่ ว ค ร า ว"
//Class ยำมั่วๆ เอามาเทสเฉยๆ "ชั่ ว ค ร า ว"
//Class ยำมั่วๆ เอามาเทสเฉยๆ "ชั่ ว ค ร า ว"

public class AllStarDebugManager : MonoBehaviour
{
    private void Start()
    {
        UpdateUI();
        InputManager.Instance.ToggleDebug.performed += OnToggle;
    }

    private void OnDestroy()
    {
        if (InputManager.Instance == null) return;
        InputManager.Instance.ToggleDebug.performed -= OnToggle;
    }

    public void SetTimeScale(float timeScale)
    {
        Time.timeScale = timeScale;
    }

    void Update()
    {
        lightVisual.transform.Rotate(0f, dayCycleSpeed * Time.deltaTime, 0f);
    }
    [SerializeField] private GameObject lightVisual, lightDebug;
    [SerializeField] private float dayCycleSpeed = 1f;
    private bool isDebug = false;
    public void OnToggle(InputAction.CallbackContext context)
    {
        if (!context.performed) return;

        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null) return;

        var em = world.EntityManager;
        var query = em.CreateEntityQuery(typeof(DebugModeData));
        if (!query.HasSingleton<DebugModeData>()) return;

        bool current = query.GetSingleton<DebugModeData>().isDebugOn;
        query.SetSingleton(new DebugModeData { isDebugOn = !current });

        query.Dispose();
        Debug.Log($"Obstacle Debug Mode: {!current}");

        isDebug = !isDebug;
        ToggleLight();
    }
    
    void ToggleLight()
    {
        lightVisual.SetActive(!isDebug);
        lightDebug.SetActive(isDebug);
    }

    [Header("debug UI")] [SerializeField] private Slider hpBar;
    [SerializeField] private TextMeshProUGUI phaseText, hpText, enemyCountText, timerText, waveText;
    void UpdateUI()
    {
        GameStateManager.Instance.OnPhaseChanged    += phase => phaseText.text = phase.ToString();
        GameStateManager.Instance.OnHPChanged       += (hp, max) => hpBar.value = hp / max;
        GameStateManager.Instance.OnHPChanged       += (hp, max) => hpText.text = $"{hp} / {max}";
        GameStateManager.Instance.OnEnemyCountChanged += (d, t) => enemyCountText.text = $"Enemies: {d}/{t}";
        GameStateManager.Instance.OnWarmupTick      += t => timerText.text = $"{t:F1}";
        GameStateManager.Instance.OnWaveChanged     += (w, total) => waveText.text = $"Wave {w+1}/{total}";
    }

    [SerializeField] private TowerConfigSO debugTowerConfig;
    public void PlaceDebugTower()
    {
        TowerPlacementManager.Instance.StartPlacement(debugTowerConfig);
    }
}
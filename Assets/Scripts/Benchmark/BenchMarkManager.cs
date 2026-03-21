using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

public class BenchMarkManager : MonoBehaviour
{
    private BenchmarkTarget m_target;
    private BenchmarkAgent m_agent;
    private BenchmarkConfig m_config;
    
    private InputAction m_resetAction;
    private InputAction m_spawnAction;
    private InputAction m_toggleAgentAction;
    private InputAction m_toggleConfigAction;
    
    private Vector3 m_targetWorldPosition;

    private void Awake()
    {
        m_resetAction = InputSystem.actions["Player/Reset"];
        m_spawnAction = InputSystem.actions["Player/Jump"];
        
        m_toggleAgentAction  = InputSystem.actions["Player/ToggleAgent"];
        m_toggleConfigAction = InputSystem.actions["Player/ToggleConfig"];
        
        m_target = GetComponentInChildren<BenchmarkTarget>();
        m_agent  = GetComponentInChildren<BenchmarkAgent>();
        m_config = GetComponentInChildren<BenchmarkConfig>();
    }

    private void Start()
    {
        m_target.SyncData();
        m_target.UpdateTargetVisual();
        
        m_config.OnConfigUpdated += m_target.OnConfigUpdated;
        m_config.OnConfigUpdated += m_agent.OnConfigUpdated;
        m_config.Initialize();
    }

    private void OnDestroy()
    {
        m_config.OnConfigUpdated -= m_target.OnConfigUpdated;
        m_config.OnConfigUpdated -= m_agent.OnConfigUpdated;
    }

    private void OnEnable()
    {
        m_resetAction.performed += m_target.UpdateTarget;
        m_spawnAction.performed += m_agent.SpawnAgent;
        
        m_toggleAgentAction.performed  += m_agent.ToggleAgent;
        m_toggleConfigAction.performed += m_config.ToggleData;
        
        m_resetAction.Enable();
        m_spawnAction.Enable();
        m_toggleAgentAction.Enable();
        m_toggleConfigAction.Enable();
    }

    private void OnDisable()
    {
        m_resetAction.performed -= m_target.UpdateTarget;
        m_spawnAction.performed -= m_agent.SpawnAgent;
        
        m_toggleAgentAction.performed  -= m_agent.ToggleAgent;
        m_toggleConfigAction.performed -= m_config.ToggleData;
        
        m_resetAction.Disable();
        m_spawnAction.Disable();
        m_toggleAgentAction.Disable();
        m_toggleConfigAction.Disable();
    }
}
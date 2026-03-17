using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class BenchMarkManager : MonoBehaviour
{
    private BenchmarkTarget m_target;
    private BenchmarkAgent m_agent;
    
    private Vector3 m_targetWorldPosition;
    private InputAction m_resetAction;
    private InputAction m_spawnAction;

    private void Awake()
    {
        m_resetAction = InputSystem.actions["Player/Reset"];
        m_spawnAction = InputSystem.actions["Player/Jump"];
        
        m_target = GetComponentInChildren<BenchmarkTarget>();
        m_agent  = GetComponentInChildren<BenchmarkAgent>();
    }

    private void Start()
    {
        m_target.SyncData();
        m_target.UpdateTargetVisual();
    }

    private void OnEnable()
    {
        m_resetAction.performed += m_target.UpdateTarget;
        m_spawnAction.performed += m_agent.SpawnAgent;
        
        m_resetAction.Enable();
        m_spawnAction.Enable();
    }

    private void OnDisable()
    {
        m_resetAction.performed -= m_target.UpdateTarget;
        m_spawnAction.performed -= m_agent.SpawnAgent;
        
        m_resetAction.Disable();
        m_spawnAction.Disable();
    }
}
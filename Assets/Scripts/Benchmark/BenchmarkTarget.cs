using System;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class BenchmarkTarget : MonoSyncer<TargetData>
{
    [Space(10)] [SerializeField] private UnityEvent m_onTargetUpdated;
    [SerializeField] private GameObject m_targetVisual;
    
    private Vector3 m_targetWorldPosition;
    [SerializeField] private Config m_config;

    public void OnConfigUpdated(Config config)
    {
        m_config = config;
    }

    protected override TargetData CreateComponentData() => new() { Position = m_targetWorldPosition, };
    public void UpdateTarget(InputAction.CallbackContext _)
    {
        SyncData();
        m_onTargetUpdated?.Invoke();
        
        UpdateTargetVisual();
    }

    public void SyncData()
    {
        m_targetWorldPosition = GridHelper.GridToWorld(
            m_config.TargetPosition,
            m_config.TileSize, m_config.GridSize);
        
        SyncSingleton();
    }

    public void UpdateTargetVisual()
    {
        m_targetVisual.transform.position = m_targetWorldPosition;
    }

    private void OnDrawGizmos()
    {
        if (m_config == null) return;
        
        Gizmos.color = Color.green;
        Vector3 targetPos = GridHelper.GridToWorld(
            m_config.TargetPosition,
            m_config.TileSize, m_config.GridSize);
        
        Gizmos.DrawCube(targetPos, Vector3.one * m_config.TileSize * 0.9f);
    }
}
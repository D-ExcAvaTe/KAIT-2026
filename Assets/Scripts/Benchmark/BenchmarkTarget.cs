using System;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class BenchmarkTarget : MonoSyncer<TargetData>
{
    [SerializeField] private Vector2Int m_targetPosition;
    [SerializeField] private GridSettingsSO m_gridSettingsSO;
    [Space(10)] [SerializeField] private UnityEvent m_onTargetUpdated;
    
    private Vector3 m_targetWorldPosition;
    
    protected override TargetData CreateComponentData() => new() { Position = m_targetWorldPosition, };
    public void UpdateTarget(InputAction.CallbackContext _)
    {
        m_targetWorldPosition = GridHelper.GridToWorld(
            new int2(m_targetPosition.x, m_targetPosition.y), m_gridSettingsSO);
        SyncSingleton();
        m_onTargetUpdated?.Invoke();
    }

    private void OnDrawGizmos()
    {
        if (m_gridSettingsSO == null) return;
        
        Gizmos.color = Color.green;
        Vector3 targetPos = GridHelper.GridToWorld(
            new int2(m_targetPosition.x, m_targetPosition.y), m_gridSettingsSO);
        
        Gizmos.DrawCube(targetPos, Vector3.one * m_gridSettingsSO.TileSize * 0.9f);
    }
}
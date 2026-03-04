using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

[BurstCompile]
partial struct TargetSelectionSystem : ISystem
{
    private GridData m_gridData;
    private bool m_isInitialized;
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<GridData>();
        state.RequireForUpdate<TargetData>();
    }

    public void OnUpdate(ref SystemState state)
    {
        if (!m_isInitialized)
        {
            m_gridData = SystemAPI.GetSingleton<GridData>();
        }
        
        if (EventFlags.TargetUpdated.IsRaised)
        {
            TargetData target = SystemAPI.GetSingleton<TargetData>();
            if (GridHelper.TryWorldToGrid(target.Position, m_gridData, out int2 gridPos))
            {
                Debug.Log($"Target Grid Position: {gridPos}");
            }
        }
    }
}

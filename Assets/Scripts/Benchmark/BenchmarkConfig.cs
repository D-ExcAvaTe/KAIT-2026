using System;
using System.Threading.Tasks;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

public class BenchmarkConfig : MonoBehaviour
{
    [SerializeField] private FlowFieldManager m_ffManager;
    [HideInInspector] public Config CurrentConfig;
    public event Action<Config> OnConfigUpdated;
    
    [SerializeField] private Config[] m_configs;

    private int m_prevConfigIndex;

    public void Initialize()
    {
        if (m_configs.Length == 0)
        {
            throw new Exception("No configs have been set!");
        }
        CurrentConfig = m_configs[0];
        
        UpdateGridData();
        OnConfigUpdated?.Invoke(CurrentConfig);
    }

    public void ToggleData(InputAction.CallbackContext ctx)
    {
        int newIndex = (m_prevConfigIndex + 1) % m_configs.Length;
        CurrentConfig = m_configs[newIndex];
        m_prevConfigIndex = newIndex;

        UpdateGridData();
        OnConfigUpdated?.Invoke(CurrentConfig);
    }

    private async void UpdateGridData()
    {
        EntityManager em = World.DefaultGameObjectInjectionWorld.EntityManager;
        
        RefRW<GridSettings> gridSettings = em.CreateEntityQuery(typeof(GridSettings))
            .GetSingletonRW<GridSettings>();
        RefRW<GridEntity> gridEntity = em.CreateEntityQuery(typeof(GridEntity))
            .GetSingletonRW<GridEntity>();
        
        gridSettings.ValueRW.TileSize = CurrentConfig.TileSize;
        gridSettings.ValueRW.Size = new int2(CurrentConfig.GridSize.x, CurrentConfig.GridSize.y);

        gridEntity.ValueRW.IsGenerated = false;
        
        Debug.Log($"Grid Settings: ({gridSettings.ValueRO.Size.x}, {gridSettings.ValueRO.Size.y})");
        await Awaitable.NextFrameAsync();
        m_ffManager.UpdateFlowField();
    }
}
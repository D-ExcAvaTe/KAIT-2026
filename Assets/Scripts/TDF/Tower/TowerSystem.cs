using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;

[BurstCompile]
partial struct TowerSystem : ISystem
{
    private bool m_shouldUpdateFlowField;
    private int m_delayFrame;
    private int m_currDelayFrame;
    
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<BeginSimulationEntityCommandBufferSystem.Singleton>();
        state.RequireForUpdate<FlowFieldGeneratorComponent>();

        m_delayFrame = 2;
    }
    
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var ecb = SystemAPI.GetSingleton<BeginSimulationEntityCommandBufferSystem.Singleton>()
            .CreateCommandBuffer(state.WorldUnmanaged);

        if (m_shouldUpdateFlowField)
        {
            if (m_currDelayFrame < m_delayFrame)
            {
                m_currDelayFrame++;
            }
            else
            {
                UpdateFlowField(ref state);
                m_currDelayFrame = 0;
            }
        }
        
        foreach (var (tower, entity) in SystemAPI.Query<RefRW<TowerData>>().WithEntityAccess())
        {
            if (tower.ValueRO.ShouldRemove)       RemoveTower(entity, ecb, ref state);
            else if (tower.ValueRO.ShouldUpgrade) UpgradeTower(tower);
        }
    }

    private void UpgradeTower(RefRW<TowerData> towerData)
    {
        towerData.ValueRW.AttackInterval *= 0.8f;
        towerData.ValueRW.AttackRange    *= 1.2f;
        towerData.ValueRW.ShouldUpgrade   = false;
    }
    
    private void RemoveTower(
        Entity entity, EntityCommandBuffer ecb, ref SystemState state)
    {
        ecb.DestroyEntity(entity);
        m_shouldUpdateFlowField = true;
    }

    private void UpdateFlowField(ref SystemState state)
    {
        Entity ffGenerator = FindGenerator(ref state);
        if (ffGenerator != Entity.Null)
        {
            state.EntityManager.SetComponentEnabled<FlowFieldGeneratorComponent>(ffGenerator, true);
            m_shouldUpdateFlowField = false;
        }
        else
        {
            throw new Exception("No flow field found");
        }
    }

    private Entity FindGenerator(ref SystemState state)
    {
        var genQuery = new EntityQueryBuilder(Allocator.Temp)
            .WithPresent<FlowFieldGeneratorComponent>()
            .Build(ref state);
        
        return genQuery.IsEmpty 
            ? Entity.Null 
            : genQuery.ToEntityArray(Allocator.Temp)[0];
    }
}
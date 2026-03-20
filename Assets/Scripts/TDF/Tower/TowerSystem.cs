using Unity.Burst;
using Unity.Entities;

[BurstCompile]
partial struct TowerSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        state.RequireForUpdate<BeginSimulationEntityCommandBufferSystem.Singleton>();        
    }
    
    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        var ecb = SystemAPI.GetSingleton<BeginSimulationEntityCommandBufferSystem.Singleton>()
            .CreateCommandBuffer(state.WorldUnmanaged);
        
        foreach (var (tower, entity) in SystemAPI.Query<RefRW<TowerData>>().WithEntityAccess())
        {
            if (tower.ValueRO.ShouldRemove)       RemoveTower(entity, ecb);
            else if (tower.ValueRO.ShouldUpgrade) UpgradeTower(tower);
        }
    }

    private void UpgradeTower(RefRW<TowerData> towerData)
    {
        towerData.ValueRW.AttackInterval *= 0.8f;
        towerData.ValueRW.AttackRange    *= 1.2f;
        towerData.ValueRW.ShouldUpgrade   = false;
    }
    
    private void RemoveTower(Entity entity, EntityCommandBuffer ecb)
    {
        ecb.DestroyEntity(entity);   
    }
}
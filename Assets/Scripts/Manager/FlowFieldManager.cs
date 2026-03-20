using System;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

public class FlowFieldManager : MonoBehaviour
{
    private Entity m_entity;
    private bool m_entityCache;
    
    public async void UpdateFlowField()
    {
        EntityManager em = World.DefaultGameObjectInjectionWorld.EntityManager;
        m_entity = await GetFlowFieldGenerator(em);
        em.SetComponentEnabled<FlowFieldGeneratorComponent>(m_entity, true);
    }

    private async Task<Entity> GetFlowFieldGenerator(EntityManager em)
    {
        if (!m_entityCache)
        {
            var query = await GetFlowFieldGeneratorQuery(em);
            
            NativeArray<Entity> entity = query.ToEntityArray(Allocator.Temp);
            m_entityCache = true;
            return entity[0];
        }

        return m_entity;
    }

    private async Task<EntityQuery> GetFlowFieldGeneratorQuery(EntityManager em)
    {
        EntityQuery query;
        int attempt = 0;
        int maxAttempts = 30;
        do
        {
            await Task.Yield();
            query = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<FlowFieldGeneratorComponent>()
                .Build(em);

            attempt++;
        } while (query.IsEmpty && attempt < maxAttempts);

        if (attempt >= maxAttempts)
        {
            throw new Exception("No Flow Field Generator found");
        }

        return query;
    }
}
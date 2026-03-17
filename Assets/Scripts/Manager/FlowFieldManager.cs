using Unity.Collections;
using Unity.Entities;
using UnityEngine;

public class FlowFieldManager : MonoBehaviour
{
    private Entity m_entity;
    private bool m_entityCache;
    
    public void UpdateFlowField()
    {
        EntityManager em = World.DefaultGameObjectInjectionWorld.EntityManager;
        m_entity = GetFlowFieldGenerator(em);
        em.SetComponentEnabled<FlowFieldGeneratorComponent>(m_entity, true);
    }

    private Entity GetFlowFieldGenerator(EntityManager em)
    {
        if (!m_entityCache)
        {
            var query = new EntityQueryBuilder(Allocator.Temp)
                .WithPresent<FlowFieldGeneratorComponent>()
                .Build(em);
            NativeArray<Entity> entity = query.ToEntityArray(Allocator.Temp);
            m_entityCache = true;
            return entity[0];
        }

        return m_entity;
    }
}
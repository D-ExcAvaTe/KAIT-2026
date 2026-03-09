using Unity.Collections;
using Unity.Entities;
using UnityEngine;

public abstract class MonoSyncer<T> : MonoBehaviour where T : unmanaged, IComponentData
{
    protected abstract T CreateComponentData();
    
    protected void Sync()
    {
        EntityManager em = World.DefaultGameObjectInjectionWorld.EntityManager;
        var query = em.CreateEntityQuery(typeof(T));

        if (query.CalculateEntityCount() == 0)
        {
            Entity entity = em.CreateEntity();
            em.AddComponentData(entity, CreateComponentData());
            return;
        }

        NativeArray<T> components = query.ToComponentDataArray<T>(Allocator.Temp);
        for (int i = 0; i < components.Length; i++)
        {
            components[i] = CreateComponentData();
        }
    }

    protected void SyncSingleton()
    {
        EntityManager em = World.DefaultGameObjectInjectionWorld.EntityManager;
        var query = em.CreateEntityQuery(typeof(T));
        if (query.HasSingleton<T>())
        {
            query.SetSingleton(CreateComponentData());
        }
        else
        {
            T data = CreateComponentData();
            em.CreateSingleton(data);
        }
    }
    
}
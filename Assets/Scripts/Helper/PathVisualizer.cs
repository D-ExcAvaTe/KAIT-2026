using Unity.Collections;
using Unity.Entities;
using UnityEngine;

public class PathVisualizer : MonoBehaviour
{
    private void Update()
    {
        EntityManager em = World.DefaultGameObjectInjectionWorld.EntityManager;
        EntityQuery query = em.CreateEntityQuery(typeof(DotsNavAgent));
        NativeArray<Entity> entities = query.ToEntityArray(Allocator.Temp);  
        
        for (int i = 0; i < entities.Length; ++i)
        {
            DynamicBuffer<WaypointData> waypoints = em.GetBuffer<WaypointData>(entities[i]);
            for (int j = 0; j < waypoints.Length; ++j)
            {
                if (j == waypoints.Length - 1) break;
                Vector3 dir = waypoints[(j + 1) % waypoints.Length].Position - waypoints[j].Position;
                Debug.DrawRay(waypoints[j].Position, dir, Color.magenta);
            }
        }
    }
}

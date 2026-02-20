using UnityEngine;
using Unity.Entities;

public class SpatialGridVisualizer : MonoBehaviour
{
    [Header("Visualization Settings")]
    public int gridDrawRadius = 15;
    public Color gridColor = new Color(0, 1, 0, 0.15f); 
    public float gridHeightOffset = 0.1f;

    private void OnDrawGizmos()
    {
        if (!Application.isPlaying) return;

        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null) return;

        var entityManager = world.EntityManager;
        var query = entityManager.CreateEntityQuery(typeof(SpatialHashData));

        if (!query.HasSingleton<SpatialHashData>()) return;

        float cellSize = query.GetSingleton<SpatialHashData>().cellSize;

        Gizmos.color = gridColor;

        for (int x = -gridDrawRadius; x <= gridDrawRadius; x++)
        {
            for (int z = -gridDrawRadius; z <= gridDrawRadius; z++)
            {
                Vector3 center = new Vector3(
                    (x * cellSize) + (cellSize / 2f), 
                    gridHeightOffset, 
                    (z * cellSize) + (cellSize / 2f)
                );

                Gizmos.DrawWireCube(center, new Vector3(cellSize, 0, cellSize));
            }
        }
    }
}
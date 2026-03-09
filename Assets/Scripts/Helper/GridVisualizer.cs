using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class GridVisualizer : MonoBehaviour
{

    private bool m_shouldDraw = true;
    private GridData m_gridData;

    [ContextMenu("Draw")]
    private void DrawGrid()
    {
        EntityManager entityManager = World.DefaultGameObjectInjectionWorld.EntityManager;
        EntityQuery query = entityManager.CreateEntityQuery(typeof(GridData));

        if (!query.HasSingleton<GridData>()) return;
        m_gridData = query.GetSingleton<GridData>();
        m_shouldDraw = true;
    }

    private void OnDrawGizmos()
    {
        if (!m_shouldDraw) return;
        
        for (int i = 0; i < m_gridData.TileCount; i++)
        {
            Gizmos.color = Color.white;
            float3 worldPos = GridHelper.GridToWorld(m_gridData.GridPos[i], m_gridData);
            Gizmos.DrawWireCube(worldPos, Vector3.one * m_gridData.TileSize * 0.9f);
        }

        m_shouldDraw = false;
    }
}
using Unity.Entities;
using UnityEditor;
using UnityEngine;

public class FlowFieldVisualizer : MonoBehaviour
{
    [SerializeField] private bool m_showCost;
    [SerializeField] private bool m_showIntegration;
    [SerializeField] private bool m_showFlowField;
    
    private EntityQuery m_dataQuery;
    private EntityQuery m_settingsQuery;

    private bool m_shouldRefresh;

    private void Start()
    {
        m_dataQuery = World.DefaultGameObjectInjectionWorld.EntityManager.CreateEntityQuery(typeof(GridData));
        m_settingsQuery = World.DefaultGameObjectInjectionWorld.EntityManager.CreateEntityQuery(typeof(GridSettings));
    }

    [ContextMenu("Refresh")]
    private void RefreshVisual()
    {
        m_shouldRefresh = true;
    }

    private void OnDrawGizmos()
    {
        if (m_shouldRefresh)
        {
            GridData gridData = m_dataQuery.GetSingleton<GridData>();
            GridSettings settings = m_settingsQuery.GetSingleton<GridSettings>();
            for (int i = 0; i < gridData.Tiles.Length; i++)
            {
                Vector3 worldPos = GridHelper.GridToWorld(gridData.Tiles[i].GridPos, settings);
                if (m_showIntegration)
                {
                    Handles.Label(worldPos, gridData.Nodes[i].BestCost.ToString());
                }
                else if (m_showCost)
                {
                    Handles.Label(worldPos, gridData.Nodes[i].Cost.ToString());
                }
                else if (m_showFlowField)
                {
                    Handles.Label(worldPos, gridData.Nodes[i].FlowDir.ToString());
                }
            }

            Debug.Break();
            
            m_shouldRefresh = false;
        }
    }
}
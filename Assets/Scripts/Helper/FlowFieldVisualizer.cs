using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

public class FlowFieldVisualizer : MonoBehaviour
{
    [SerializeField] private bool m_showCost;
    [SerializeField] private bool m_showIntegration;
    [SerializeField] private bool m_showFlowField;
    
    private EntityQuery m_dataQuery;
    private EntityQuery m_flowQuery;

    private bool m_shouldRefresh;
    
    private const string West = "float3(-1f, 0f, 0f)";
    private const string East = "float3(1f, 0f, 0f)";
    private const string North = "float3(0f, 0f, 1f)";
    private const string South = "float3(0f, 0f, -1f)";

    private void Start()
    {
        m_dataQuery = World.DefaultGameObjectInjectionWorld.EntityManager.CreateEntityQuery(typeof(GridData));
        m_flowQuery = World.DefaultGameObjectInjectionWorld.EntityManager.CreateEntityQuery(typeof(FlowFieldData));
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
            FlowFieldData flowField = m_flowQuery.GetSingleton<FlowFieldData>();

            for (int i = 0; i < gridData.TileCount; i++)
            {
                int2 gridPos = gridData.GridPos[i];
                Vector3 worldPos = GridHelper.GridToWorld(gridPos, gridData);
                if (m_showIntegration)
                {
                    Handles.Label(worldPos, flowField.BestCost[gridPos].ToString());
                }
                else if (m_showCost)
                {
                    Handles.Label(worldPos, flowField.Cost[gridPos].ToString());
                }
                else if (m_showFlowField)
                {
                    string label = flowField.Flow[gridPos].ToString() switch
                    {
                        West => "<-",
                        East => "->",
                        North => "^",
                        South => "v",
                        _ => "WTF"
                    };
                    Handles.Label(worldPos, label);
                }
            }

            Debug.Break();
            
            m_shouldRefresh = false;
        }
    }
}
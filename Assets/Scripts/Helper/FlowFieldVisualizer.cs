using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;

public class FlowFieldVisualizer : MonoBehaviour
{
    [SerializeField] private bool m_drawGridMap;
    [SerializeField] private bool m_showCost;
    [SerializeField] private bool m_showIntegration;
    [SerializeField] private bool m_showFlowField;
    [SerializeField] private float m_agentSize;
    
    private EntityQuery m_dataQuery;
    private EntityQuery m_flowQuery;

    private bool m_shouldRefresh;
    
    private const string West = "float3(-1f, 0f, 0f)";
    private const string East = "float3(1f, 0f, 0f)";
    private const string North = "float3(0f, 0f, 1f)";
    private const string South = "float3(0f, 0f, -1f)";

    private GridData m_gridData;
    private FlowFieldData m_flowFieldData;

    private void Start()
    {
        m_dataQuery = World.DefaultGameObjectInjectionWorld.EntityManager.CreateEntityQuery(typeof(GridData));
        m_flowQuery = World.DefaultGameObjectInjectionWorld.EntityManager.CreateEntityQuery(typeof(FlowFieldData));

        GetData();
    }
    
    [ContextMenu("GetData")]
    private void GetData()
    {
        m_dataQuery.TryGetSingleton(out m_gridData);
        m_flowQuery.TryGetSingleton(out m_flowFieldData);
    }

    [ContextMenu("Refresh")]
    private void RefreshVisual()
    {
        m_shouldRefresh = true;
    }

    private void DrawGridMap()
    {
        for (int i = 0; i < m_gridData.TileCount; i++)
        {
            bool isObstruct = m_flowFieldData.Cost[m_gridData.GridPos[i]] == 255;
            bool isTarget = m_flowFieldData.BestCost[m_gridData.GridPos[i]] == 0;
            
            if (isObstruct) Gizmos.color = Color.red;
            else if (isTarget) Gizmos.color = Color.green;
            else Gizmos.color = Color.white;
            
            float3 worldPos = GridHelper.GridToWorld(m_gridData.GridPos[i], m_gridData);
            Gizmos.DrawWireCube(worldPos, Vector3.one * m_gridData.TileSize * 0.9f);
        }
    }

    private void DrawPathfindingAgent()
    {
        EntityManager em = World.DefaultGameObjectInjectionWorld.EntityManager;
        EntityQuery query = em.CreateEntityQuery(typeof(PathfindingAgent), typeof(LocalTransform));
        
        NativeArray<LocalTransform> transforms = query.ToComponentDataArray<LocalTransform>(Allocator.Temp);
        NativeArray<PathfindingAgent> agents = query.ToComponentDataArray<PathfindingAgent>(Allocator.Temp);
        for (int i = 0; i < transforms.Length; i++)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(GridHelper.GridToWorld(agents[i].CurrentGridPosition, m_gridData), m_agentSize);
            
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(transforms[i].Position, m_agentSize);
        }
    }

    #if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (!Application.isPlaying) return;
        
        if (m_drawGridMap)
        {
            if (!m_gridData.GridPos.IsCreated || !m_flowFieldData.Flow.IsCreated)
            {
                GetData();
                return;
            }
            
            DrawGridMap();
            DrawPathfindingAgent();
        }
        
        if (m_shouldRefresh)
        {
            for (int i = 0; i < m_gridData.TileCount; i++)
            {
                int2 gridPos = m_gridData.GridPos[i];
                Vector3 worldPos = GridHelper.GridToWorld(gridPos, m_gridData);
                if (m_showIntegration)
                {
                    Handles.Label(worldPos, m_flowFieldData.BestCost[gridPos].ToString());
                }
                else if (m_showCost)
                {
                    Handles.Label(worldPos, m_flowFieldData.Cost[gridPos].ToString());
                }
                else if (m_showFlowField)
                {
                    string label = m_flowFieldData.Flow[gridPos].ToString() switch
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
    #endif
}
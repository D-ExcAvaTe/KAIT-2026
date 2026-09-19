using TMPro;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

public class AgentCount : MonoBehaviour
{
    [SerializeField] private TMP_Text m_textBox;
    
    private int m_agentCount;
    private EntityQuery m_ffAgentQuery;
    private EntityQuery m_aStarAgentQuery;

    private void Start()
    {
        EntityManager em = World.DefaultGameObjectInjectionWorld.EntityManager;
        m_ffAgentQuery = em.CreateEntityQuery(typeof(FFAgent));
        m_aStarAgentQuery = em.CreateEntityQuery(typeof(AStarAgent));
    }

    private void Update()
    {
        if (m_ffAgentQuery.IsEmptyIgnoreFilter && m_aStarAgentQuery.IsEmptyIgnoreFilter)
        {
            m_agentCount = 0;
            m_textBox.text = $"Agent: {m_agentCount}";
            return;
        }

        NativeArray<FFAgent> ffAgents = m_ffAgentQuery.ToComponentDataArray<FFAgent>(Allocator.Temp);
        NativeArray<AStarAgent> aStarAgents = m_aStarAgentQuery.ToComponentDataArray<AStarAgent>(Allocator.Temp);
        m_agentCount = ffAgents.Length + aStarAgents.Length;
        m_textBox.text = $"Agent: {m_agentCount}";
    }
}

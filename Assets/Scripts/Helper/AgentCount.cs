using TMPro;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

public class AgentCount : MonoBehaviour
{
    [SerializeField] private TMP_Text m_textBox;
    
    private int m_agentCount;
    private EntityQuery m_agentQuery;

    private void Start()
    {
        EntityManager em = World.DefaultGameObjectInjectionWorld.EntityManager;
        m_agentQuery = em.CreateEntityQuery(typeof(PathfindingAgent));
    }

    private void Update()
    {
        NativeArray<PathfindingAgent> agents = m_agentQuery.ToComponentDataArray<PathfindingAgent>(Allocator.Temp);
        m_agentCount = agents.Length;
        m_textBox.text = $"Agent: {m_agentCount}";
    }
}

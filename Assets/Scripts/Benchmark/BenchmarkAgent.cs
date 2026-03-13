using System.Linq;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

public class BenchmarkAgent : MonoBehaviour
{
    [SerializeField] private GridSettingsSO m_gridSettings;
    [SerializeField] private int m_numOfAgents;
    [SerializeField] private int m_numOfSpawners;
    [SerializeField] private Vector2Int[] m_spawnPositions;

    public void SpawnAgent(InputAction.CallbackContext _)
    {
        Debug.Log("Spawning Agent");
        float3[] spawnPositions = m_spawnPositions
            .Select(gp => GridHelper.GridToWorld(gp, m_gridSettings))
            .ToArray();

        EntityManager em = World.DefaultGameObjectInjectionWorld.EntityManager;
        EntityQuery agentPrefabQuery = em.CreateEntityQuery(typeof(AgentPrefab));
        NativeArray<AgentPrefab> agentPrefabs = agentPrefabQuery.ToComponentDataArray<AgentPrefab>(Allocator.Temp);

        for (int i = 0; i < m_numOfAgents; i++)
        {
            Entity instance = em.Instantiate(agentPrefabs[i % agentPrefabs.Length].Entity);
            em.SetComponentData(instance, new LocalTransform()
            {
                Position = spawnPositions[i % spawnPositions.Length],
                Rotation = quaternion.identity,
                Scale = 1f,
            });
            // em.AddComponentData(instance, new LocalToWorld()
            // {
            //     Value = float4x4.identity,
            // });
        }
    }
    
    [ContextMenu("Generate Random Spawn Positions")]
    private void GenerateRandomSpawnPositions()
    {
        m_spawnPositions = new Vector2Int[m_numOfSpawners];
        for (int i = 0; i < m_numOfSpawners; i++)
        {
            int x = Random.Range(0, m_gridSettings.Size.x);
            int y = Random.Range(0, m_gridSettings.Size.y);
            m_spawnPositions[i] = new Vector2Int(x, y);
        }
    }

    private void OnDrawGizmos()
    {
        if (m_spawnPositions == null) return;
        if (m_spawnPositions.Length == 0) return;

        Gizmos.color = Color.yellow;
        foreach (var spawnPosition in m_spawnPositions)
        {
            Vector3 worldPos = GridHelper.GridToWorld(spawnPosition, m_gridSettings);
            Gizmos.DrawCube(worldPos, Vector3.one * m_gridSettings.TileSize * 0.9f);
        }
    }
}
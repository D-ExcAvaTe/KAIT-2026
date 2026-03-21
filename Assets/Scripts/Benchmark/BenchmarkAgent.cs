using System;
using System.Linq;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

public enum SpawnShape
{
    None,
    Donut
}

public class BenchmarkAgent : MonoBehaviour
{
    [SerializeField] private int m_numOfAgents;
    [SerializeField] private SpawnShape m_spawnShape;
    [SerializeField] private int m_numOfSpawners;
    [SerializeField] private int m_maxSpawnAttempt = 10;

    private Bounds m_holeBounds;
    private Bounds m_donutBounds;

    private int m_currAgentPrefabIndex;
    [SerializeField] private Config m_config;

    public void OnConfigUpdated(Config config)
    {
        m_config = config;
    }

    public void SpawnAgent(InputAction.CallbackContext _)
    {
        float3[] spawnPositions = m_config.SpawnPoints
            .Select(gp => GridHelper.GridToWorld(gp, m_config.TileSize, m_config.GridSize))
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
        }
    }

    public void ToggleAgent(InputAction.CallbackContext _)
    {
        EntityManager em = World.DefaultGameObjectInjectionWorld.EntityManager;
        EntityQuery prefabQuery = new EntityQueryBuilder(Allocator.Temp)
            .WithPresent<AgentPrefab>()
            .Build(em);
        if (prefabQuery.IsEmpty)
        {
            Debug.LogWarning("No Agent Prefab found");
            return;
        }
        
        NativeArray<Entity> agentPrefabEntities = prefabQuery.ToEntityArray(Allocator.Temp);
        if (agentPrefabEntities.Length == 1) return;
        
        // If all prefabs were enabled once, enable all prefabs
        if (m_currAgentPrefabIndex == agentPrefabEntities.Length)
        {
            for (int i = 0; i < agentPrefabEntities.Length; i++)
            {
                Debug.Log($"Enabling: {agentPrefabEntities[i].ToString()}");
                em.SetComponentEnabled<AgentPrefab>(agentPrefabEntities[i], true);
            }

            m_currAgentPrefabIndex = 0;
            return;
        }

        for (int i = 0; i < agentPrefabEntities.Length; i++)
        {
            Debug.Log($"{agentPrefabEntities[i].ToString()} : {i == m_currAgentPrefabIndex}");
            em.SetComponentEnabled<AgentPrefab>(agentPrefabEntities[i], i == m_currAgentPrefabIndex);
        }

        m_currAgentPrefabIndex++;
    }

    private void CreateDonut()
    {
        m_holeBounds = new Bounds(
            transform.position, Vector3.one * m_config.DonutHoleSize * m_config.TileSize);
        m_donutBounds = new Bounds(
            transform.position, Vector3.one * m_config.TileSize * math.max(m_config.GridSize.x, m_config.GridSize.y));
    }

    [ContextMenu("Generate Spawn Positions")]
    private void GenerateSpawnPositions()
    {
        switch (m_spawnShape)
        {
            case SpawnShape.None:
                GenerateRandomSpawnPositions();
                break;
            case SpawnShape.Donut:
                CreateDonut();
                GenerateRandomSpawnDonut();
                break;
        }
    }
    
    private void GenerateRandomSpawnPositions()
    {
        m_config.SpawnPoints = new Vector2Int[m_numOfSpawners];
        for (int i = 0; i < m_numOfSpawners; i++)
        {
            m_config.SpawnPoints[i] = GetUniqueRandomPoint();
        }
    }

    private Vector2Int GetUniqueRandomPoint()
    {
        for (int i = 0; i < m_maxSpawnAttempt; i++)
        {
            int x = Random.Range(0, m_config.GridSize.x);
            int y = Random.Range(0, m_config.GridSize.y);
            Vector2Int point = new Vector2Int(x, y);
            
            if (!m_config.SpawnPoints.Contains(point))
            {
                return point;
            }
        } 
        throw new Exception("Attempt Limit Reached while Generating Spawn Positions");
    }

    private void GenerateRandomSpawnDonut()
    {
        m_config.SpawnPoints = new Vector2Int[m_numOfSpawners];
        for (int i = 0; i < m_numOfSpawners; i++)
        {
            int attempt = 0;
            while (attempt < m_maxSpawnAttempt)
            {
                Vector2Int point = GetUniqueRandomPoint();
                Vector3 worldPoint = GridHelper.GridToWorld(point, m_config.TileSize, m_config.GridSize);
                
                if (!m_holeBounds.Contains(worldPoint))
                {
                    m_config.SpawnPoints[i] = point;
                    break;
                }
                attempt++;
            }
            if (attempt == m_maxSpawnAttempt)
                throw new Exception("Attempt Limit Reached while Generating Spawn Positions Donut");
        }
    }

    private void DrawDonut()
    {
        CreateDonut();
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(m_donutBounds.center, m_donutBounds.size);
        
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(m_holeBounds.center, m_holeBounds.size);
    }

    private void DrawBounds()
    {
        switch (m_spawnShape)
        {
            case SpawnShape.Donut:
                DrawDonut();
                break;
        }
    }

    private void OnDrawGizmos()
    {
        if (m_config == null) return;
        
        DrawBounds();
        if (m_config.SpawnPoints == null) return;
        if (m_config.SpawnPoints.Length == 0) return;

        Gizmos.color = Color.yellow;
        foreach (var spawnPosition in m_config.SpawnPoints)
        {
            Vector3 worldPos = GridHelper.GridToWorld(spawnPosition, m_config.TileSize, m_config.GridSize);
            Gizmos.DrawCube(worldPos, Vector3.one * m_config.TileSize * 0.9f);
        }
    }
}
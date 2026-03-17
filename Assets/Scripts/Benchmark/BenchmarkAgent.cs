using System;
using System.Linq;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

public enum SpawnShape
{
    None,
    Donut
}

public class BenchmarkAgent : MonoBehaviour
{
    [SerializeField] private GridSettingsSO m_gridSettings;
    [SerializeField] private int m_numOfAgents;
    [SerializeField] private SpawnShape m_spawnShape;
    [SerializeField] private int m_numOfSpawners;
    [SerializeField] private int m_maxSpawnAttempt = 10;
    [SerializeField] private Vector2Int[] m_spawnPositions;

    [Header("Donut Spawn Settings")] 
    [SerializeField] private int m_holeSize;

    private Bounds m_holeBounds;
    private Bounds m_donutBounds;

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
        }
    }

    private void CreateDonut()
    {
        m_holeBounds = new Bounds(transform.position, Vector3.one * m_holeSize * m_gridSettings.TileSize);
        m_donutBounds = new Bounds(transform.position, Vector3.one * m_gridSettings.TileSize * math.max(m_gridSettings.Size.x, m_gridSettings.Size.y));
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
        m_spawnPositions = new Vector2Int[m_numOfSpawners];
        for (int i = 0; i < m_numOfSpawners; i++)
        {
            m_spawnPositions[i] = GetUniqueRandomPoint();
        }
    }

    private Vector2Int GetUniqueRandomPoint()
    {
        for (int i = 0; i < m_maxSpawnAttempt; i++)
        {
            int x = Random.Range(0, m_gridSettings.Size.x);
            int y = Random.Range(0, m_gridSettings.Size.y);
            Vector2Int point = new Vector2Int(x, y);
            
            if (!m_spawnPositions.Contains(point))
            {
                return point;
            }
        } 
        throw new Exception("Attempt Limit Reached while Generating Spawn Positions");
    }

    private void GenerateRandomSpawnDonut()
    {
        m_spawnPositions = new Vector2Int[m_numOfSpawners];
        for (int i = 0; i < m_numOfSpawners; i++)
        {
            int attempt = 0;
            while (attempt < m_maxSpawnAttempt)
            {
                Vector2Int point = GetUniqueRandomPoint();
                Vector3 worldPoint = GridHelper.GridToWorld(point, m_gridSettings);
                
                if (!m_holeBounds.Contains(worldPoint))
                {
                    m_spawnPositions[i] = point;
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
        DrawBounds();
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
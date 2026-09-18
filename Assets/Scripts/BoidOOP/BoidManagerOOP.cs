using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;

// ═════════════════════════════════════════════════════════════════════════════
// BoidManagerOOP - Manages all OOP boids and provides spatial queries
//
// Equivalent to SpatialHashSystem + BoidSteeringSystem in ECS
// Provides spatial hash for neighbor queries
// ═════════════════════════════════════════════════════════════════════════════

public class BoidManagerOOP : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private BoidSettings m_boidSettings;
    [SerializeField] private float m_cellSize = 5f; // Must match flockingRadius
    
    [Header("Spawning")]
    [SerializeField] private GameObject m_boidPrefab;
    [SerializeField] private int m_spawnCount = 100;
    [SerializeField] private Vector2 m_spawnArea = new Vector2(50f, 50f);
    
    [Header("Flow Field")]
    [SerializeField] private FlowFieldOOP m_flowField;
    
    [Header("Obstacles")]
    [SerializeField] private ObstacleOOP[] m_obstacles;
    
    // ─── Boid Management ─────────────────────────────────────────────────────
    private List<BoidOOP> _boids = new List<BoidOOP>();
    
    // ─── Spatial Hash ────────────────────────────────────────────────────────
    private Dictionary<long, List<BoidOOP>> _spatialHash = new Dictionary<long, List<BoidOOP>>();
    
    // ─────────────────────────────────────────────────────────────────────────

    public int BoidCount => m_spawnCount;
    
    private void Start()
    {
        // Find obstacles if not assigned
        if (m_obstacles == null || m_obstacles.Length == 0)
        {
            m_obstacles = FindObjectsOfType<ObstacleOOP>();
        }
        
        // Spawn boids
        SpawnBoids();
    }
    
    private void Update()
    {
        double startTime = Time.realtimeSinceStartupAsDouble;

        float deltaTime = Time.deltaTime;
        
        // Update spatial hash
        BuildSpatialHash();
        
        // Update all boids
        foreach (var boid in _boids)
        {
            if (boid != null)
                boid.UpdateBoid(deltaTime);
        }


        double endTime = Time.realtimeSinceStartupAsDouble;
        double executionTime = (endTime - startTime) * 1000.0; // Convert to milliseconds
        RecordTime(executionTime, deltaTime);
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Spawning
    // ─────────────────────────────────────────────────────────────────────────

    public void SetSpawnCount(int count)
    {
        m_spawnCount = count;
        ResetBoids();
    }

    private void ResetBoids()
    {
        // Destroy existing boids
        foreach (var boid in _boids)
        {
            if (boid != null)
                Destroy(boid.gameObject);
        }
        _boids.Clear();
        
        // Spawn new boids
        SpawnBoids();
    }
    
    private void SpawnBoids()
    {
        for (int i = 0; i < m_spawnCount; i++)
        {
            Vector3 pos = new Vector3(
                Random.Range(-m_spawnArea.x / 2f, m_spawnArea.x / 2f),
                0f,
                Random.Range(-m_spawnArea.y / 2f, m_spawnArea.y / 2f)
            );
            
            GameObject go = Instantiate(m_boidPrefab, pos, Quaternion.identity, transform);
            BoidOOP boid = go.GetComponent<BoidOOP>();
            
            if (boid != null)
            {
                boid.Initialize(this, m_boidSettings);
                _boids.Add(boid);
            }
        }
        
        Debug.Log($"[BoidManagerOOP] Spawned {_boids.Count} boids");
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Spatial Hash
    // ─────────────────────────────────────────────────────────────────────────
    
    private void BuildSpatialHash()
    {
        // Clear hash
        foreach (var bucket in _spatialHash.Values)
        {
            bucket.Clear();
        }
        
        // Insert all boids
        foreach (var boid in _boids)
        {
            if (boid == null) continue;
            
            Vector3 pos = boid.transform.position;
            int cellX = Mathf.FloorToInt(pos.x / m_cellSize);
            int cellZ = Mathf.FloorToInt(pos.z / m_cellSize);
            long key = GetHashKey(cellX, cellZ);
            
            if (!_spatialHash.TryGetValue(key, out var bucket))
            {
                bucket = new List<BoidOOP>();
                _spatialHash[key] = bucket;
            }
            
            bucket.Add(boid);
        }
    }
    
    private long GetHashKey(int x, int z)
    {
        // Same hash function as ECS SpatialHash
        return ((long)x << 32) | (uint)z;
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Public API - Queries
    // ─────────────────────────────────────────────────────────────────────────
    
    /// <summary>
    /// Query nearby boids within radius using spatial hash
    /// </summary>
    public List<BoidOOP> QueryNearbyBoids(Vector3 position, float radius)
    {
        List<BoidOOP> results = new List<BoidOOP>();
        
        int cellX = Mathf.FloorToInt(position.x / m_cellSize);
        int cellZ = Mathf.FloorToInt(position.z / m_cellSize);
        
        // Check 3x3 grid around position (same as ECS)
        for (int i = -1; i <= 1; i++)
        {
            for (int j = -1; j <= 1; j++)
            {
                long key = GetHashKey(cellX + i, cellZ + j);
                
                if (_spatialHash.TryGetValue(key, out var bucket))
                {
                    results.AddRange(bucket);
                }
            }
        }
        
        return results;
    }
    
    /// <summary>
    /// Get all obstacles
    /// </summary>
    public ObstacleOOP[] GetObstacles()
    {
        return m_obstacles;
    }
    
    /// <summary>
    /// Get flow field direction at position
    /// </summary>
    public Vector3 GetFlowFieldDirection(Vector3 position)
    {
        if (m_flowField != null)
            return m_flowField.GetDirection(position);
        
        // Default: move towards origin
        return -position.normalized;
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Debug
    // ─────────────────────────────────────────────────────────────────────────
    
    private void OnDrawGizmos()
    {
        if (!Application.isPlaying) return;
        
        // Draw spatial grid
        Gizmos.color = new Color(0f, 1f, 0f, 0.1f);
        
        int gridSize = 20;
        for (int x = -gridSize; x <= gridSize; x++)
        {
            for (int z = -gridSize; z <= gridSize; z++)
            {
                Vector3 center = new Vector3(x * m_cellSize, 0f, z * m_cellSize);
                Gizmos.DrawWireCube(center, new Vector3(m_cellSize, 0.1f, m_cellSize));
            }
        }
    }

    private void RecordTime(double executionTime, float deltaTime)
    {
        var em = World.DefaultGameObjectInjectionWorld.EntityManager;
        if (em == null) return;
        
        var query = em.CreateEntityQuery(typeof(FrameData));
        var frameData = query.GetSingletonRW<FrameData>();
        var entity = query.GetSingletonEntity();
        if (entity == Entity.Null || !frameData.ValueRO.ShouldRecordBoid) return;

        var buffer = em.GetBuffer<BoidExecutionTimeBuffer>(entity);

        buffer.Add(new BoidExecutionTimeBuffer { Value = executionTime });
        frameData.ValueRW.BoidExecutionTime += executionTime;
        frameData.ValueRW.BoidElapsedTime += deltaTime;
        frameData.ValueRW.BoidSampleCount++;
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Public getters
    // ─────────────────────────────────────────────────────────────────────────
    
    public int GetBoidCount() => _boids.Count;
    public List<BoidOOP> GetAllBoids() => _boids;
}

using UnityEngine;

// ═════════════════════════════════════════════════════════════════════════════
// VFXSpawner - Bridges ECS to GameObject ParticleSystem VFX
//
// SINGLETON that spawns ParticleSystem VFX when called from ECS
// VFX auto-destroys after particle lifetime (no pooling needed for moderate use)
//
// USAGE FROM ECS:
// VFXSpawner.Instance?.SpawnVFX(vfxPrefab, position);
// ═════════════════════════════════════════════════════════════════════════════

public class VFXSpawner : MonoBehaviour
{
    public static VFXSpawner Instance { get; private set; }
    
    [Header("VFX Prefabs (ParticleSystem)")]
    [Tooltip("Assign all your VFX prefabs here")]
    public GameObject[] VFXPrefabs;
    
    [Header("Settings")]
    [Tooltip("Cleanup destroyed VFX every N seconds")]
    [SerializeField] private float m_cleanupInterval = 5f;
    
    private float _cleanupTimer;
    
    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
    
    private void Update()
    {
        // Periodic cleanup of destroyed VFX (just in case)
        _cleanupTimer -= Time.deltaTime;
        if (_cleanupTimer <= 0f)
        {
            _cleanupTimer = m_cleanupInterval;
            CleanupNullReferences();
        }
    }
    
    /// <summary>
    /// Spawn VFX by index (called from ECS)
    /// </summary>
    public GameObject SpawnVFX(int vfxIndex, Vector3 position, Quaternion rotation, float scale = 1f)
    {
        if (vfxIndex < 0 || vfxIndex >= VFXPrefabs.Length)
        {
            Debug.LogWarning($"[VFXSpawner] Invalid VFX index: {vfxIndex}");
            return null;
        }
        
        GameObject prefab = VFXPrefabs[vfxIndex];
        if (prefab == null)
        {
            Debug.LogWarning($"[VFXSpawner] VFX prefab at index {vfxIndex} is null!");
            return null;
        }
        
        return SpawnVFX(prefab, position, rotation, scale);
    }
    
    /// <summary>
    /// Spawn VFX by prefab reference
    /// </summary>
    public GameObject SpawnVFX(GameObject prefab, Vector3 position, Quaternion rotation, float scale = 1f)
    {
        if (prefab == null) return null;
        
        GameObject vfx = Instantiate(prefab, position, rotation);
        
        // Get particle lifetime and auto-destroy
        ParticleSystem ps = vfx.GetComponent<ParticleSystem>();
        if (ps != null)
        {
            float lifetime = ps.main.duration + ps.main.startLifetime.constantMax;
            Destroy(vfx, lifetime + 0.1f); // +0.1s buffer
        }
        else
        {
            // No ParticleSystem found - destroy after 2 seconds as fallback
            Debug.LogWarning($"[VFXSpawner] VFX prefab {prefab.name} has no ParticleSystem component!");
            Destroy(vfx, 2f);
        }
        
        return vfx;
    }
    
    private void CleanupNullReferences()
    {
        // Unity auto-cleans destroyed GameObjects, this is just a safety check
        // You can expand this if you implement pooling later
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Helper: Get VFX index by name (optional, for convenience)
    // ─────────────────────────────────────────────────────────────────────────
    
    public int GetVFXIndex(string vfxName)
    {
        for (int i = 0; i < VFXPrefabs.Length; i++)
        {
            if (VFXPrefabs[i] != null && VFXPrefabs[i].name == vfxName)
                return i;
        }
        return -1;
    }
}
using UnityEngine;

// ═════════════════════════════════════════════════════════════════════════════
// ObstacleOOP - GameObject obstacle matching ECS ObstacleData
//
// Represents static obstacles that boids avoid
// Can be rectangle (AABB) or circle
// ═════════════════════════════════════════════════════════════════════════════

public class ObstacleOOP : MonoBehaviour
{
    [Header("Shape")]
    public bool isCircle = false;
    
    [Header("Rectangle (AABB) Settings")]
    public Vector2 halfExtents = new Vector2(2f, 2f);
    
    [Header("Circle Settings")]
    public float radius = 2f;
    
    [Header("Auto-detect from Collider")]
    [SerializeField] private bool m_autoDetect = true;
    
    // Public accessors (matching ECS ObstacleData)
    public Vector3 position => transform.position;
    
    // ─────────────────────────────────────────────────────────────────────────
    
    private void Awake()
    {
        if (m_autoDetect)
        {
            AutoDetectFromCollider();
        }
    }
    
    private void AutoDetectFromCollider()
    {
        Collider col = GetComponent<Collider>();
        if (col == null) return;
        
        if (col is BoxCollider boxCol)
        {
            isCircle = false;
            Vector3 size = boxCol.size;
            halfExtents = new Vector2(
                size.x * transform.lossyScale.x * 0.5f,
                size.z * transform.lossyScale.z * 0.5f
            );
        }
        else if (col is SphereCollider sphereCol)
        {
            isCircle = true;
            radius = sphereCol.radius * Mathf.Max(
                transform.lossyScale.x,
                transform.lossyScale.z
            );
        }
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Debug
    // ─────────────────────────────────────────────────────────────────────────
    
    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
        
        Vector3 pos = transform.position;
        
        if (isCircle)
        {
            // Draw circle (approximate with cylinder)
            Gizmos.DrawWireSphere(pos, radius);
        }
        else
        {
            // Draw AABB
            Vector3 size = new Vector3(halfExtents.x * 2f, 1f, halfExtents.y * 2f);
            Gizmos.DrawWireCube(pos, size);
        }
    }
    
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0f, 0f, 0.5f);
        
        Vector3 pos = transform.position;
        
        if (isCircle)
        {
            Gizmos.DrawSphere(pos, radius);
        }
        else
        {
            Vector3 size = new Vector3(halfExtents.x * 2f, 1f, halfExtents.y * 2f);
            Gizmos.DrawCube(pos, size);
        }
    }
}

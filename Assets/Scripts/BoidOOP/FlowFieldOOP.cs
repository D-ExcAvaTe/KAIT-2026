using UnityEngine;

// ═════════════════════════════════════════════════════════════════════════════
// FlowFieldOOP - Simple flow field for OOP boids
//
// Provides direction vectors for boids to follow
// Can be gradient towards a goal, circular, random, etc.
// ═════════════════════════════════════════════════════════════════════════════

public class FlowFieldOOP : MonoBehaviour
{
    [Header("Flow Field Type")]
    public FlowFieldType fieldType = FlowFieldType.TowardsGoal;
    
    [Header("Goal Settings")]
    [SerializeField] private Transform m_goal;
    [SerializeField] private Vector3 m_goalPosition = Vector3.zero;
    
    [Header("Circular Settings")]
    [SerializeField] private Vector3 m_center = Vector3.zero;
    [SerializeField] private bool m_clockwise = true;
    
    // ─────────────────────────────────────────────────────────────────────────
    
    private void Awake()
    {
        if (m_goal != null)
        {
            m_goalPosition = m_goal.position;
        }
    }
    
    private void Update()
    {
        if (m_goal != null)
        {
            m_goalPosition = m_goal.position;
        }
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────────────
    
    /// <summary>
    /// Get flow field direction at a position
    /// </summary>
    public Vector3 GetDirection(Vector3 position)
    {
        switch (fieldType)
        {
            case FlowFieldType.TowardsGoal:
                return GetTowardsGoalDirection(position);
            
            case FlowFieldType.Circular:
                return GetCircularDirection(position);
            
            case FlowFieldType.Random:
                return GetRandomDirection();
            
            default:
                return Vector3.forward;
        }
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Flow Field Implementations
    // ─────────────────────────────────────────────────────────────────────────
    
    private Vector3 GetTowardsGoalDirection(Vector3 position)
    {
        Vector3 toGoal = m_goalPosition - position;
        toGoal.y = 0f;
        
        if (toGoal.sqrMagnitude < 0.001f)
            return Vector3.zero;
        
        return toGoal.normalized;
    }
    
    private Vector3 GetCircularDirection(Vector3 position)
    {
        Vector3 toCenter = position - m_center;
        toCenter.y = 0f;
        
        if (toCenter.sqrMagnitude < 0.001f)
            return Vector3.forward;
        
        // Perpendicular direction for circular flow
        Vector3 tangent = new Vector3(-toCenter.z, 0f, toCenter.x);
        
        if (!m_clockwise)
            tangent = -tangent;
        
        return tangent.normalized;
    }
    
    private Vector3 GetRandomDirection()
    {
        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
    }
    
    // ─────────────────────────────────────────────────────────────────────────
    // Debug
    // ─────────────────────────────────────────────────────────────────────────
    
    private void OnDrawGizmos()
    {
        if (fieldType == FlowFieldType.TowardsGoal)
        {
            Vector3 goal = m_goal != null ? m_goal.position : m_goalPosition;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(goal, 1f);
            Gizmos.DrawLine(goal, goal + Vector3.up * 2f);
        }
        else if (fieldType == FlowFieldType.Circular)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(m_center, 0.5f);
        }
    }
}

public enum FlowFieldType
{
    TowardsGoal,
    Circular,
    Random
}

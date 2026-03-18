using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

public class TargetManager : MonoSyncer<TargetData>
{
    [SerializeField] private GameObject m_targetGO;
    [SerializeField] private UnityEvent m_onTargetUpdated;

    [SerializeField] private Vector3 startingPos;
    
    private Camera m_camera;

    private void Start()
    {
        m_camera = Camera.main;
        InputManager.Instance.ChangeTarget.performed += OnChangeTarget;
        
        MoveTarget(startingPos);
    }

    private void OnDestroy()
    {
        if (InputManager.Instance == null) return;
        InputManager.Instance.ChangeTarget.performed -= OnChangeTarget;
    }

    private void OnChangeTarget(InputAction.CallbackContext context)
    {
        if (TowerPlacementManager.Instance != null && TowerPlacementManager.Instance.IsPlacing)
            return;

        if (TryGetMouseWorldPosition(out Vector3 worldPos))
        {
            MoveTarget(worldPos);
        }
    }
    
    private void MoveTarget(Vector3 worldPos)
    {
        
        m_targetGO.transform.position = new Vector3(worldPos.x, 1f, worldPos.z);
        SyncSingleton();
        m_onTargetUpdated?.Invoke();
    }

    private bool TryGetMouseWorldPosition(out Vector3 pos)
    {
        pos = Vector3.zero;
        Ray ray = m_camera.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit)) return false;
        pos = hit.point;
        return true;
    }

    protected override TargetData CreateComponentData()
        => new TargetData { Position = m_targetGO.transform.position };
}
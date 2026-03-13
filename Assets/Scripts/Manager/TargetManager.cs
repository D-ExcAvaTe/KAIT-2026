using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

public class TargetManager : MonoSyncer<TargetData>
{
    [SerializeField] private GameObject m_targetGO;
    [SerializeField] private UnityEvent m_onTargetUpdated;

    private Camera m_camera;

    private void OnEnable()
    {
        InputSystem.actions["Player/Attack"].performed += OnClick;
        InputSystem.actions.Enable();
    }

    private void OnDisable()
    {
        InputSystem.actions["Player/Attack"].performed -= OnClick;
        InputSystem.actions.Disable();
    }

    private void Start()
    {
        m_camera = Camera.main;
    }

    private void OnClick(InputAction.CallbackContext context)
    {
        // SelectionManager consumed this click to select/deselect something — don't also move the target
        if (SelectionManager.Instance != null &&
            SelectionManager.Instance.CurrentType != SelectionManager.SelectionType.None)
            return;

        // TowerPlacementManager is placing — don't interfere
        if (TowerPlacementManager.Instance != null && TowerPlacementManager.Instance.IsPlacing)
            return;

        if (TryGetMouseWorldPosition(out Vector3 worldPos))
        {
            m_targetGO.transform.position = new Vector3(worldPos.x, 1f, worldPos.z);
            SyncSingleton();
        }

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
    {
        return new TargetData()
        {
            Position = m_targetGO.transform.position
        };
    }
}
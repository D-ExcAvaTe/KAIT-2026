using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

// Middle mouse CLICK (no drag) → sets flowfield target.
// Middle mouse DRAG → handled by CameraDrag (camera pan).
// CameraDrag.WasDraggingThisRelease tells us which it was.
public class TargetManager : MonoSyncer<TargetData>
{
    [FormerlySerializedAs("targetGO")]
    [SerializeField] private GameObject m_targetGO;
    [SerializeField] private UnityEvent m_onTargetUpdated;   // wire FlowField regeneration here

    private Camera m_camera;

    private void Start()
    {
        m_camera = Camera.main;
    }

    private void Update()
    {
        // Only act on middle mouse RELEASE
        if (!Mouse.current.middleButton.wasReleasedThisFrame) return;

        // If CameraDrag moved the camera this press, it was a pan — ignore
        if (CameraDrag.Instance != null && CameraDrag.Instance.WasDraggingThisRelease) return;

        // Don't interfere with tower placement
        if (TowerPlacementManager.Instance != null && TowerPlacementManager.Instance.IsPlacing) return;

        if (TryGetMouseWorldPosition(out Vector3 worldPos))
        {
            m_targetGO.transform.position = new Vector3(worldPos.x, 1f, worldPos.z);
            SyncSingleton();
            m_onTargetUpdated?.Invoke();
        }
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
        return new TargetData { Position = m_targetGO.transform.position };
    }
}
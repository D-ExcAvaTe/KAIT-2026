using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

public class TargetManager : MonoSyncer<TargetData>
{
    [FormerlySerializedAs("targetGO")] [SerializeField] private GameObject m_targetGO;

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
        if (TryGetMouseWorldPosition(out Vector3 worldPos))
        {
            // Place the target a little higher off the ground
            m_targetGO.transform.position = new Vector3(worldPos.x, 1f, worldPos.z);
            SyncSingleton();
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
        return new TargetData()
        {
            Position = m_targetGO.transform.position
        };
    }
}

using Unity.Entities;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraDrag : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera    mainCam;
    [SerializeField] private Transform camTransform;

    [Header("Zoom Settings")]
    [SerializeField] private float zoomSpeed = 2f;
    [SerializeField] private float minZoom   = -25f;
    [SerializeField] private float maxZoom   = -5f;

    [Header("Bounds")]
    [Tooltip("Extra world-unit padding added inside the grid edge before clamping kicks in")]
    [SerializeField] private float boundsPadding = 2f;

    [Header("Follow Mode")]
    [Tooltip("How quickly the camera lerps toward the followed boid")]
    [SerializeField] private float followLerpSpeed = 6f;

    private Vector3 dragOrigin;
    private bool    isDragging;
    private Plane   groundPlane = new Plane(Vector3.up, Vector3.zero);

    private bool  _boundsReady;
    private float _minX, _maxX, _minZ, _maxZ;

    private void Awake()
    {
        if (!mainCam)      mainCam      = Camera.main;
        if (!camTransform) camTransform = mainCam.transform;
    }

    private void Start() { TryReadGridBounds(); }

    public void OnDrag(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            // Any drag breaks follow mode — player wants manual control
            if (SelectionManager.Instance != null && SelectionManager.Instance.HasFollowTarget)
                SelectionManager.Instance.Deselect();

            isDragging = true;
            dragOrigin = GetMouseGroundPosition();
        }
        else if (context.canceled)
        {
            isDragging = false;
        }
    }

    private void LateUpdate()
    {
        if (!_boundsReady) TryReadGridBounds();

        var sel = SelectionManager.Instance;
        if (sel != null && sel.HasFollowTarget)
            HandleFollow(sel.FollowWorldPosition);
        else
            HandleDrag();

        HandleZoom();
    }

    private void HandleFollow(Vector3 targetWorldPos)
    {
        isDragging = false;
        Vector3 goal = new Vector3(targetWorldPos.x, transform.position.y, targetWorldPos.z);
        if (_boundsReady)
        {
            goal.x = Mathf.Clamp(goal.x, _minX, _maxX);
            goal.z = Mathf.Clamp(goal.z, _minZ, _maxZ);
        }
        transform.position = Vector3.Lerp(transform.position, goal, followLerpSpeed * Time.deltaTime);
    }

    private void HandleDrag()
    {
        if (!isDragging) return;
        Vector3 difference = dragOrigin - GetMouseGroundPosition();
        Vector3 next = transform.position + difference;
        if (_boundsReady)
        {
            next.x = Mathf.Clamp(next.x, _minX, _maxX);
            next.z = Mathf.Clamp(next.z, _minZ, _maxZ);
        }
        transform.position = next;
    }

    private void HandleZoom()
    {
        float scroll = Mouse.current.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) < 0.1f) return;
        Vector3 localPos = camTransform.localPosition;
        localPos.y -= Mathf.Sign(scroll) * zoomSpeed;
        localPos.y  = Mathf.Clamp(localPos.y, minZoom, maxZoom);
        camTransform.localPosition = localPos;
    }

    private Vector3 GetMouseGroundPosition()
    {
        Ray ray = mainCam.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (groundPlane.Raycast(ray, out float distance))
            return ray.GetPoint(distance);
        return Vector3.zero;
    }

    private void TryReadGridBounds()
    {
        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null) return;
        var em    = world.EntityManager;
        var query = em.CreateEntityQuery(typeof(GridData));
        if (!query.HasSingleton<GridData>()) return;

        GridData grid = query.GetSingleton<GridData>();
        float halfX   = grid.GridSize.x * grid.TileSize / 2f;
        float halfZ   = grid.GridSize.y * grid.TileSize / 2f;
        _minX = -halfX + boundsPadding;
        _maxX =  halfX - boundsPadding;
        _minZ = -halfZ + boundsPadding;
        _maxZ =  halfZ - boundsPadding;
        _boundsReady = true;
    }
}
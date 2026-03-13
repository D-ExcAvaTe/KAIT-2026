using Unity.Entities;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraDrag : MonoBehaviour
{
    public static CameraDrag Instance { get; private set; }

    [Header("References")]
    [SerializeField] private Camera    mainCam;
    [SerializeField] private Transform camTransform;

    [Header("Zoom")]
    [SerializeField] private float zoomSpeed = 2f;
    [SerializeField] private float minZoom   = -25f;
    [SerializeField] private float maxZoom   = -5f;

    [Header("Bounds")]
    [SerializeField] private float boundsPadding = 2f;

    [Header("Follow Mode")]
    [SerializeField] private float  followLerpSpeed = 6f;
    [Tooltip("World-space offset added to the followed entity position.\n" +
             "X = right,  Y = up (height above target),  Z = forward")]
    [SerializeField] private Vector3 followOffset = Vector3.zero;

    // ── Middle-mouse drag state ───────────────────────────────────────────────
    // True on the frame middle button is released AFTER a drag (not a plain click).
    // TargetManager reads this to know whether to treat the release as a click.
    public bool WasDraggingThisRelease { get; private set; }

    private const float DRAG_THRESHOLD_PX = 5f;
    private Vector2 _middleDownPos;
    private bool    _middleDragActive;
    private Vector3 _dragOrigin;

    private Plane  _groundPlane = new Plane(Vector3.up, Vector3.zero);
    private bool   _boundsReady;
    private float  _minX, _maxX, _minZ, _maxZ;

    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        Instance = this;
        if (!mainCam)      mainCam      = Camera.main;
        if (!camTransform) camTransform = mainCam.transform;
    }

    private void Start() { TryReadGridBounds(); }

    private void LateUpdate()
    {
        if (!_boundsReady) TryReadGridBounds();

        HandleMiddleMouse();

        // Follow mode runs in parallel with — not instead of — drag.
        // The user can still pan away from the followed target while following.
        var sel = SelectionManager.Instance;
        if (sel != null && sel.HasFollowTarget)
            HandleFollow(sel.FollowWorldPosition);

        HandleZoom();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Middle mouse: move threshold determines drag vs click
    // ─────────────────────────────────────────────────────────────────────────
    private void HandleMiddleMouse()
    {
        var middle = Mouse.current.middleButton;

        if (middle.wasPressedThisFrame)
        {
            _middleDownPos    = Mouse.current.position.ReadValue();
            _middleDragActive = false;
            WasDraggingThisRelease = false;
        }

        if (middle.isPressed)
        {
            Vector2 cur = Mouse.current.position.ReadValue();

            // Start drag once threshold is crossed
            if (!_middleDragActive &&
                Vector2.Distance(cur, _middleDownPos) > DRAG_THRESHOLD_PX)
            {
                _middleDragActive = true;
                _dragOrigin = GetMouseGroundPos();

                // Break follow mode — user is manually panning
                SelectionManager.Instance?.Deselect();
            }

            if (_middleDragActive)
            {
                Vector3 diff = _dragOrigin - GetMouseGroundPos();
                Vector3 next = transform.position + diff;
                if (_boundsReady)
                {
                    next.x = Mathf.Clamp(next.x, _minX, _maxX);
                    next.z = Mathf.Clamp(next.z, _minZ, _maxZ);
                }
                transform.position = next;
            }
        }

        if (middle.wasReleasedThisFrame)
            WasDraggingThisRelease = _middleDragActive;
    }

    // ─────────────────────────────────────────────────────────────────────────
    private void HandleFollow(Vector3 targetWorldPos)
    {
        Vector3 goal = targetWorldPos + followOffset;
        if (_boundsReady)
        {
            goal.x = Mathf.Clamp(goal.x, _minX, _maxX);
            goal.z = Mathf.Clamp(goal.z, _minZ, _maxZ);
        }
        transform.position = Vector3.Lerp(transform.position, goal, followLerpSpeed * Time.deltaTime);
    }

    private void HandleZoom()
    {
        float scroll = Mouse.current.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) < 0.1f) return;
        Vector3 lp = camTransform.localPosition;
        lp.y -= Mathf.Sign(scroll) * zoomSpeed;
        lp.y  = Mathf.Clamp(lp.y, minZoom, maxZoom);
        camTransform.localPosition = lp;
    }

    private Vector3 GetMouseGroundPos()
    {
        Ray ray = mainCam.ScreenPointToRay(Mouse.current.position.ReadValue());
        return _groundPlane.Raycast(ray, out float d) ? ray.GetPoint(d) : transform.position;
    }

    private void TryReadGridBounds()
    {
        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null) return;
        var q = world.EntityManager.CreateEntityQuery(typeof(GridData));
        if (!q.HasSingleton<GridData>()) return;
        GridData g = q.GetSingleton<GridData>();
        float hx = g.GridSize.x * g.TileSize / 2f;
        float hz = g.GridSize.y * g.TileSize / 2f;
        _minX = -hx + boundsPadding; _maxX = hx - boundsPadding;
        _minZ = -hz + boundsPadding; _maxZ = hz - boundsPadding;
        _boundsReady = true;
    }
}
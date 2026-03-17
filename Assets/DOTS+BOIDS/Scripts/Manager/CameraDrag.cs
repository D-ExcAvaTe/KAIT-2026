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

    private const float DRAG_THRESHOLD_PX = 5f;
    private Vector2 _panDownPos;
    private bool    _panHeld;
    private bool    _dragActive;
    private Vector3 _dragOrigin;

    private Plane _groundPlane = new Plane(Vector3.up, Vector3.zero);
    private bool  _boundsReady;
    private float _minX, _maxX, _minZ, _maxZ;

    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        Instance = this;
        if (!mainCam)      mainCam      = Camera.main;
        if (!camTransform) camTransform = mainCam.transform;
    }

    private void Start()
    {
        TryReadGridBounds();

        InputManager.Instance.PanCamera.started  += OnPanCamera;
        InputManager.Instance.PanCamera.canceled += OnPanCamera;
        InputManager.Instance.Zoom.performed     += OnZoom;
    }

    private void OnDestroy()
    {
        if (InputManager.Instance == null) return;
        InputManager.Instance.PanCamera.started  -= OnPanCamera;
        InputManager.Instance.PanCamera.canceled -= OnPanCamera;
        InputManager.Instance.Zoom.performed     -= OnZoom;
    }

    // ── Callbacks ─────────────────────────────────────────────────────────────

    private void OnPanCamera(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            _panDownPos = Mouse.current.position.ReadValue();
            _panHeld    = true;
            _dragActive = false;
        }
        else if (context.canceled)
        {
            _panHeld    = false;
            _dragActive = false;
        }
    }

    private void OnZoom(InputAction.CallbackContext context)
    {
        float scroll = context.ReadValue<float>();
        if (Mathf.Abs(scroll) < 0.1f) return;
        if (mainCam.orthographic)
        {
            float size = mainCam.orthographicSize;
            size -= Mathf.Sign(scroll) * zoomSpeed;
            size  = Mathf.Clamp(size, minZoom, maxZoom);
            mainCam.orthographicSize = size;
        }
        else
        {
            Vector3 lp = camTransform.localPosition;
            lp.y -= Mathf.Sign(scroll) * zoomSpeed;
            lp.y  = Mathf.Clamp(lp.y, minZoom, maxZoom);
            camTransform.localPosition = lp;
        }
    }

    // ── Per-frame ─────────────────────────────────────────────────────────────

    private void LateUpdate()
    {
        if (!_boundsReady) TryReadGridBounds();
        if (_panHeld) HandlePan();

    }

    private void HandlePan()
    {
        Vector2 cur = Mouse.current.position.ReadValue();

        if (!_dragActive && Vector2.Distance(cur, _panDownPos) > DRAG_THRESHOLD_PX)
        {
            _dragActive = true;
            _dragOrigin = GetMouseGroundPos();
        }

        if (!_dragActive) return;

        Vector3 diff = _dragOrigin - GetMouseGroundPos();
        Vector3 next = transform.position + diff;
        if (_boundsReady)
        {
            next.x = Mathf.Clamp(next.x, _minX, _maxX);
            next.z = Mathf.Clamp(next.z, _minZ, _maxZ);
        }
        transform.position = next;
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
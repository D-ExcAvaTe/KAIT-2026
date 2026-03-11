using UnityEngine;
using UnityEngine.InputSystem;

public class CameraDrag : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera mainCam;
    [SerializeField] private Transform camTransform; // child camera

    [Header("Zoom Settings")]
    [SerializeField] private float zoomSpeed = 2f;
    [SerializeField] private float minZoom = -25f;
    [SerializeField] private float maxZoom = -5f;

    private Vector3 dragOrigin;
    private bool isDragging;
    
    // Creates an invisible flat surface at Y = 0 to accurately track the mouse in 3D space
    private Plane groundPlane = new Plane(Vector3.up, Vector3.zero); 

    private void Awake()
    {
        if (!mainCam) mainCam = Camera.main;
        if (!camTransform) camTransform = mainCam.transform;
    }

    public void OnDrag(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            isDragging = true;
            // Anchor the exact world point we clicked on
            dragOrigin = GetMouseGroundPosition(); 
        }
        else if (context.canceled)
        {
            isDragging = false;
        }
    }

    private void LateUpdate()
    {
        HandleDrag();
        HandleZoom();
    }

    private void HandleDrag()
    {
        if (!isDragging) return;

        Vector3 currentPos = GetMouseGroundPosition();
        
        // Find the difference between where we clicked and where the mouse is now
        Vector3 difference = dragOrigin - currentPos;

        // Move the parent transform
        transform.position += difference;

        // Note: We DO NOT update dragOrigin here. It stays anchored to the initial click point.
    }

    private void HandleZoom()
    {
        float scroll = Mouse.current.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) < 0.1f) return;

        float scrollDirection = Mathf.Sign(scroll);

        Vector3 localPos = camTransform.localPosition;

        // Scroll up (positive) = zoom in (decrease Y distance to ground)
        // Scroll down (negative) = zoom out (increase Y distance to ground)
        localPos.y -= scrollDirection * zoomSpeed; 
        
        localPos.y = Mathf.Clamp(localPos.y, minZoom, maxZoom);

        camTransform.localPosition = localPos;
    }

    private Vector3 GetMouseGroundPosition()
    {
        Ray ray = mainCam.ScreenPointToRay(Mouse.current.position.ReadValue());
        
        // Shoot the ray at our invisible ground plane and return the exact hit point
        if (groundPlane.Raycast(ray, out float distance))
        {
            return ray.GetPoint(distance);
        }
        return Vector3.zero;
    }
}
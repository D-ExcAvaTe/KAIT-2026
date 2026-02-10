using UnityEngine;
using UnityEngine.InputSystem; // ต้องมีบรรทัดนี้

public class CameraRotate : MonoBehaviour
{
    [SerializeField] public float sensitivity = 0.5f; // อาจต้องปรับค่านี้ใหม่ให้ช้าลง
    [SerializeField] public float smoothing = 2.0f;

    private Vector2 mouseLook;
    private Vector2 smoothV;

    void Start()
    {
        // Cursor.lockState = CursorLockMode.Locked; 
    }

    void Update()
    {
        if (Mouse.current == null) return;

        // รับค่าเมาส์แบบ New Input System
        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        
        var md = new Vector2(mouseDelta.x, mouseDelta.y);
        md = Vector2.Scale(md, new Vector2(sensitivity * smoothing, sensitivity * smoothing));

        smoothV.x = Mathf.Lerp(smoothV.x, md.x, 1f / smoothing);
        smoothV.y = Mathf.Lerp(smoothV.y, md.y, 1f / smoothing);
        mouseLook += smoothV;

        transform.localRotation = Quaternion.AngleAxis(mouseLook.x, Vector3.up) * Quaternion.AngleAxis(-mouseLook.y, Vector3.right);

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
        }
    }
}
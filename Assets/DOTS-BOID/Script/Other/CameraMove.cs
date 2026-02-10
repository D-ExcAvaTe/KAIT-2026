using UnityEngine;
using UnityEngine.InputSystem; // ต้องมีบรรทัดนี้

public class CameraMove : MonoBehaviour
{
    public float speed = 10.0f;
    public Color skyboxColor;
    public Color fogColor;

    private float translation;
    private float straffe;
    private float vert;

    void Update()
    {
        // เช็คว่ามี Keyboard เชื่อมต่อไหม
        if (Keyboard.current == null) return;

        // รับค่า W/S
        float moveForward = 0f;
        if (Keyboard.current.wKey.isPressed) moveForward += 1f;
        if (Keyboard.current.sKey.isPressed) moveForward -= 1f;
        translation = moveForward * speed * Time.deltaTime;

        // รับค่า A/D
        float moveSide = 0f;
        if (Keyboard.current.dKey.isPressed) moveSide += 1f;
        if (Keyboard.current.aKey.isPressed) moveSide -= 1f;
        straffe = moveSide * speed * Time.deltaTime;

        // รับค่า Space/Shift
        float moveUp = 0f;
        if (Keyboard.current.spaceKey.isPressed) moveUp += 1f;
        if (Keyboard.current.leftShiftKey.isPressed) moveUp -= 1f;
        vert = moveUp * speed * Time.deltaTime;

        transform.Translate(straffe, vert, translation);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.layer.Equals(0))
        {
            RenderSettings.fog = true;
            Camera.main.backgroundColor = fogColor;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.layer.Equals(0))
        {
            Camera.main.backgroundColor = skyboxColor;
            RenderSettings.fog = false;
        }
    }
}
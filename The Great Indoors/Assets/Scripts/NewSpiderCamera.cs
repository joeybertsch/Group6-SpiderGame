using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class NewSpiderCamera : MonoBehaviour
{
    public Transform target;
    public float distance = 5f;
    public float height = 0.65f;
    public float sensitivity = 0.15f;
    private float yaw;
    private float pitch = 25f;

    void Start()
    {
        yaw = transform.eulerAngles.y;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        UpdatePosition();
    }

    void LateUpdate()
    {
        Vector2 delta = Vector2.zero;
        bool release = false, capture = false;

#if ENABLE_INPUT_SYSTEM

        if (Mouse.current != null)
        {
            delta = Mouse.current.delta.ReadValue();
            capture = Mouse.current.rightButton.wasPressedThisFrame;
        }

        release = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

#elif ENABLE_LEGACY_INPUT_MANAGER

        delta = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 20f;
        release = Input.GetKeyDown(KeyCode.Escape);
        capture = Input.GetMouseButtonDown(1);

#endif

        if (release) { 
            Cursor.lockState = CursorLockMode.None; 
            Cursor.visible = true; 
        }

        if (capture) { 
            Cursor.lockState = CursorLockMode.Locked; 
            Cursor.visible = false; 
        }

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            yaw += delta.x * sensitivity;
            pitch = Mathf.Clamp(pitch - delta.y * sensitivity, -10f, 70f);
        }
        UpdatePosition();
    }

    void UpdatePosition()
    {
        if (!target) return;
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
        transform.SetPositionAndRotation(target.position + Vector3.up * height + rotation * Vector3.back * distance, rotation);
    }
}

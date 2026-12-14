using UnityEngine;

/// <summary>
/// Editor-only head emulation. Hold the right mouse button and drag to look
/// around without changing the player's position.
/// </summary>
public class EditorHeadLook : MonoBehaviour
{
    [SerializeField]
    private Camera targetCamera;

    [SerializeField]
    private float lookSpeed = 2.0f;

    private float yaw;
    private float pitch;

    private void Start()
    {
#if UNITY_EDITOR
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        if (targetCamera != null)
        {
            Vector3 angles = targetCamera.transform.localEulerAngles;
            yaw = angles.y;
            pitch = angles.x > 180.0f ? angles.x - 360.0f : angles.x;
        }
#endif
    }

    private void Update()
    {
#if UNITY_EDITOR
        if (targetCamera == null || !Input.GetMouseButton(1))
        {
            return;
        }

        yaw += Input.GetAxis("Mouse X") * lookSpeed;
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * lookSpeed, -80.0f, 80.0f);
        targetCamera.transform.localRotation = Quaternion.Euler(pitch, yaw, 0.0f);
#endif
    }
}

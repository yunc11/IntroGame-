
using UnityEngine;

public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Camera Settings")]
    [SerializeField] private float distance = 4f;
    [SerializeField] private float height = 1.7f;
    [SerializeField] private float sensitivity = 0.12f;

    [Header("Vertical Limits")]
    [SerializeField] private float minPitch = -35f;
    [SerializeField] private float maxPitch = 70f;

    private float yaw;
    private float pitch;

    private void Start()
    {
        if (target == null)
        {
            GameObject player =
                GameObject.FindGameObjectWithTag("Player");

            if (player != null)
                target = player.transform;
        }

        yaw = transform.eulerAngles.y;
        pitch = Mathf.DeltaAngle(0f, transform.eulerAngles.x);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void LateUpdate()
    {
        if (target == null || GameInput.Controls == null)
            return;

        Vector2 mouse =
            GameInput.Controls.Gameplay.Look.ReadValue<Vector2>();

        yaw += mouse.x * sensitivity;
        pitch = Mathf.Clamp(
            pitch - mouse.y * sensitivity,
            minPitch,
            maxPitch
        );

        Quaternion rotation =
            Quaternion.Euler(pitch, yaw, 0f);

        Vector3 pivot =
            target.position + Vector3.up * height;

        transform.SetPositionAndRotation(
            pivot - rotation * Vector3.forward * distance,
            rotation
        );
    }
}

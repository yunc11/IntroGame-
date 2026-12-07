
using UnityEngine;

public class FirstPersonLook : MonoBehaviour
{
    public Transform playerBody;
    public float mouseSensitivity = 0.12f;

    private float verticalRotation = 0f;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (GameInput.Controls == null || playerBody == null)
            return;

        Vector2 mouseDelta =
            GameInput.Controls.Gameplay.Look.ReadValue<Vector2>();

        float mouseX = mouseDelta.x * mouseSensitivity;
        float mouseY = mouseDelta.y * mouseSensitivity;

        // Rotate the player left and right.
        playerBody.Rotate(Vector3.up * mouseX);

        // Rotate the camera up and down.
        verticalRotation -= mouseY;
        verticalRotation = Mathf.Clamp(verticalRotation, -80f, 80f);

        transform.localRotation =
            Quaternion.Euler(verticalRotation, 0f, 0f);
    }
}


using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;

    void Update()
    {
        if (GameInput.Controls == null)
            return;

        Vector2 input = GameInput.Controls.Gameplay.Move.ReadValue<Vector2>();

        // Move relative to the direction the player is facing.
        Vector3 direction =
            transform.right * input.x +
            transform.forward * input.y;

        // Prevent diagonal movement from being faster.
        direction.y = 0f;
        direction.Normalize();

        transform.position +=
            direction * moveSpeed * Time.deltaTime;
    }
}

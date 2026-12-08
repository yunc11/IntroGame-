
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float sprintSpeed = 8f;
    [SerializeField] private float rotationSpeed = 12f;

    [Header("Stamina")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float sprintStaminaCost = 20f;
    [SerializeField] private float staminaRegenRate = 15f;
    [SerializeField] private float regenDelay = 1f;

    private Transform cameraTransform;
    private PlayerAnimationController animationController;
    private float currentStamina;
    private float lastStaminaUseTime;

    public float CurrentStamina => currentStamina;
    public float MaxStamina => maxStamina;

    private void Start()
    {
        if (Camera.main != null)
            cameraTransform = Camera.main.transform;

        currentStamina = maxStamina;
        animationController = GetComponent<PlayerAnimationController>();
    }

    private void Update()
    {
        if (GameInput.Controls == null ||
            cameraTransform == null)
            return;

        Vector2 input =
            GameInput.Controls.Gameplay.Move.ReadValue<Vector2>();

        Vector3 forward = cameraTransform.forward;
        Vector3 right = cameraTransform.right;

        forward.y = 0f;
        right.y = 0f;

        forward.Normalize();
        right.Normalize();

        Vector3 direction =
            forward * input.y + right * input.x;

        direction = Vector3.ClampMagnitude(direction, 1f);

        bool isMoving = direction.sqrMagnitude > 0.001f;

        bool shiftHeld =
            Keyboard.current != null &&
            (Keyboard.current.leftShiftKey.isPressed ||
             Keyboard.current.rightShiftKey.isPressed);

        bool isSprinting =
            isMoving && shiftHeld && currentStamina > 0f;

        float currentSpeed =
            isSprinting ? sprintSpeed : moveSpeed;

        if (isSprinting)
        {
            currentStamina = Mathf.Max(
                0f,
                currentStamina -
                sprintStaminaCost * Time.deltaTime
            );

            lastStaminaUseTime = Time.time;
        }
        else if (Time.time >=
                 lastStaminaUseTime + regenDelay)
        {
            currentStamina = Mathf.Min(
                maxStamina,
                currentStamina +
                staminaRegenRate * Time.deltaTime
            );
        }

        if (isMoving)
        {
            transform.position +=
                direction * currentSpeed * Time.deltaTime;

            Quaternion targetRotation =
                Quaternion.LookRotation(direction);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }
        if (animationController != null)
        {
            animationController.UpdateMovementAnimation(
                isMoving,
                isSprinting
            );
        }
    }
}

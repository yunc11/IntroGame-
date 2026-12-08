
using UnityEngine;

public class PlayerAnimationController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;

    [Header("Animation Settings")]
    [SerializeField] private float transitionSmoothness = 0.12f;

    private static readonly int SpeedHash =
        Animator.StringToHash("Speed");

    public void UpdateMovementAnimation(
        bool isMoving,
        bool isSprinting)
    {
        if (animator == null)
            return;

        float animationSpeed = 0f;

        if (isMoving)
            animationSpeed = isSprinting ? 1f : 0.5f;

        animator.SetFloat(
            SpeedHash,
            animationSpeed,
            transitionSmoothness,
            Time.deltaTime
        );
    }

    public void ResetMovementAnimation()
    {
        if (animator != null)
            animator.SetFloat(SpeedHash, 0f);
    }
}

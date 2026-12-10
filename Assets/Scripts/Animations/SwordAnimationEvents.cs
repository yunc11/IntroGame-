
using UnityEngine;

public class SwordAnimationEvents : MonoBehaviour
{
    private PlayerAttack playerAttack;

    private void Awake()
    {
        playerAttack = GetComponentInParent<PlayerAttack>();
    }

    // Called by the sword attack Animation Event
    public void OnSwordImpact()
    {
        if (playerAttack != null)
        {
            playerAttack.ApplySwordDamage();
        }
    }
}

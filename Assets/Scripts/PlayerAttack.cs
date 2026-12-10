
using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    [Header("Base Attack Settings")]
    public int attackDamage = 10;
    public float attackRange = 2f;
    public float attackCooldown = 1.5f;

    [Header("Melee Detection")]
    [SerializeField] private float hitRadius = 0.75f;

    private float nextAttackTime;
    private PlayerEquipment equipment;
    private Animator animator;

    private bool attackPending;

    private static readonly int AttackHash =
        Animator.StringToHash("Attack");

    private void Awake()
    {
        equipment = GetComponent<PlayerEquipment>();
        animator = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        if (GameInput.Controls == null)
            return;

        if (GameInput.Controls.Gameplay.Attack.WasPressedThisFrame()
            && Time.time >= nextAttackTime)
        {
            Attack();
        }
    }

    private void Attack()
    {
        nextAttackTime = Time.time + attackCooldown;

        if (animator != null && animator.isActiveAndEnabled)
        {
            attackPending = true;
            animator.SetTrigger(AttackHash);
        }
        else
        {
            // Fallback for scenes without an Animator.
            ApplySwordDamage();
        }
    }

    // Called by the Animation Event at the impact frame.
    public void ApplySwordDamage()
    {
        // Prevent repeated damage from the same attack.
        if (animator != null && animator.isActiveAndEnabled)
        {
            if (!attackPending)
                return;

            attackPending = false;
        }

        int damage = equipment != null
            ? equipment.AttackDamage
            : attackDamage;

        float range = equipment != null
            ? equipment.AttackRange
            : attackRange;

        Vector3 origin =
            transform.position + Vector3.up * 0.5f;

        Vector3 direction = transform.forward;

        RaycastHit[] hits = Physics.SphereCastAll(
            origin,
            hitRadius,
            direction,
            range
        );

        foreach (RaycastHit hit in hits)
        {
            EnemyHealth enemy =
                hit.collider.GetComponentInParent<EnemyHealth>();

            if (enemy == null)
                continue;

            enemy.TakeDamage(damage);

            Debug.Log($"Attack hit: {damage} damage");

            break;
        }
    }

    private void OnDisable()
    {
        attackPending = false;
    }
}

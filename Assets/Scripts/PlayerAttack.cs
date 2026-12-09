
using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    [Header("Base Attack Settings")]
    public int attackDamage = 10;
    public float attackRange = 2f;
    public float attackCooldown = 0.5f;

    [Header("Melee Detection")]
    [SerializeField] private float hitRadius = 0.75f;

    private float nextAttackTime;
    private PlayerEquipment equipment;

    private void Awake()
    {
        equipment = GetComponent<PlayerEquipment>();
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

            Debug.Log(
                $"Attack hit: {damage} damage"
            );

            break;
        }
    }
}

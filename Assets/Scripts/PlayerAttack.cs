using UnityEngine;
using UnityEngine.Events;


public class PlayerAttack : MonoBehaviour
{
    [Header("Base attack (no weapon)")]
    public int attackDamage = 10;
    public float attackRange = 2.2f;
    [Range(10f, 180f)] public float attackAngle = 100f;
    public float attackCooldown = 0.5f;

    [Header("Weapon bonuses (set by the equipment system)")]
    public int weaponDamageBonus = 0;
    public float weaponRangeBonus = 0f;

    [Header("Other")]
    [SerializeField] private bool canHarvest = true;
    [SerializeField] private LayerMask hitLayers = ~0;

    [Tooltip("Hook up swing animation / sound here.")]
    public UnityEvent onSwing;
    public UnityEvent onHitEnemy;

    public int TotalDamage => attackDamage + weaponDamageBonus;
    public float TotalRange => attackRange + weaponRangeBonus;

    private float nextAttackTime;
    private readonly Collider[] hits = new Collider[32];

    private void Update()
    {
        if (GameInput.Controls == null || Time.timeScale == 0f) return;

        if (GameInput.Controls.Gameplay.Attack.WasPressedThisFrame() && Time.time >= nextAttackTime)
            Attack();
    }

    private void Attack()
    {
        nextAttackTime = Time.time + attackCooldown;
        onSwing?.Invoke();

        Vector3 origin = transform.position + Vector3.up * 0.9f;
        int count = Physics.OverlapSphereNonAlloc(origin, TotalRange, hits, hitLayers, QueryTriggerInteraction.Ignore);

        bool hitEnemy = false;
        HarvestableResource closestResource = null;
        float closestDist = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            Collider c = hits[i];
            if (c.transform.IsChildOf(transform)) continue;

            bool canClosest = c is BoxCollider || c is SphereCollider || c is CapsuleCollider || (c is MeshCollider mc && mc.convex);
            Vector3 to = (canClosest ? c.ClosestPoint(origin) : c.bounds.center) - origin;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, to) > attackAngle * 0.5f) continue;

            var enemy = c.GetComponentInParent<EnemyHealth>();
            if (enemy != null && !enemy.IsDead)
            {
                enemy.TakeDamage(TotalDamage, transform.position);
                hitEnemy = true;
                continue;
            }

            if (canHarvest)
            {
                var res = c.GetComponentInParent<HarvestableResource>();
                if (res != null && res.IsAvailable && to.magnitude < closestDist)
                {
                    closestDist = to.magnitude;
                    closestResource = res;
                }
            }
        }

        if (hitEnemy) onHitEnemy?.Invoke();
        else if (closestResource != null) closestResource.Hit();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.4f, 0.2f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.9f, TotalRange);
    }
}

using System;
using UnityEngine;


public class EnemyHealth : MonoBehaviour
{
    public int maxHealth = 50;

    public int CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }
    public float Fraction => maxHealth > 0 ? (float)CurrentHealth / maxHealth : 0f;

    public event Action<int, Vector3> OnDamaged;   // amount, hit-from position
    public event Action OnDied;

    [Tooltip("Seconds before the body is removed after death.")]
    [SerializeField] private float destroyDelay = 1.2f;

    private bool configured;

    /// <summary>Called by EnemyAI with the type's stats.</summary>
    public void Configure(EnemyStats stats)
    {
        maxHealth = stats.maxHealth;
        CurrentHealth = maxHealth;
        configured = true;
    }

    private void Start()
    {
        if (!configured) CurrentHealth = maxHealth;
    }

    public void TakeDamage(int damage) => TakeDamage(damage, transform.position - transform.forward);

    public void TakeDamage(int damage, Vector3 hitFrom)
    {
        if (IsDead || damage <= 0) return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
        OnDamaged?.Invoke(damage, hitFrom);

        if (CurrentHealth == 0) Die();
    }

    private void Die()
    {
        IsDead = true;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        OnDied?.Invoke();
        Destroy(gameObject, destroyDelay);
    }
}

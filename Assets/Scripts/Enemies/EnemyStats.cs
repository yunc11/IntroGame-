using UnityEngine;


[CreateAssetMenu(fileName = "NewEnemyStats", menuName = "Enemies/Enemy Stats")]
public class EnemyStats : ScriptableObject
{
    [Header("Identity")]
    public string displayName = "Spider";
    [Tooltip("Glow colour for eyes, health bar and hit effects.")]
    public Color glowColor = new Color(0.3f, 1f, 0.5f);

    [Header("Health")]
    public int maxHealth = 40;
    [Tooltip("0 = full knockback when hit, 1 = can't be pushed.")]
    [Range(0f, 1f)] public float knockbackResistance = 0f;

    [Header("Movement")]
    public float patrolSpeed = 2.2f;
    public float chaseSpeed = 5.5f;
    [Tooltip("How far from its spawn point it wanders.")]
    public float patrolRadius = 10f;
    public Vector2 patrolWaitTime = new Vector2(1f, 3f);
    [Tooltip("Gives up and walks home if dragged further than this from spawn.")]
    public float leashRange = 45f;

    [Header("Detection")]
    [Tooltip("Base detection range. Grows with each Energy Core the player carries.")]
    public float detectionRange = 9f;
    [Tooltip("Stops chasing when the player is further than detection range x this.")]
    public float loseSightMultiplier = 1.6f;
    [Tooltip("Pause after spotting the player ('!' pops up) before chasing.")]
    public float alertTime = 0.4f;
    [Tooltip("How long it searches the last known position before going back.")]
    public float searchDuration = 4f;

    [Header("Attack")]
    public float attackRange = 1.8f;
    public int attackDamage = 6;
    public float attackCooldown = 0.9f;
    [Tooltip("Wind-up before the hit lands - gives the player time to dodge.")]
    public float attackWindup = 0.25f;
}

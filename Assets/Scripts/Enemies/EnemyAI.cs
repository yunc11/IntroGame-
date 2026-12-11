using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;


[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(EnemyHealth))]
public class EnemyAI : MonoBehaviour
{
    public enum State { Patrol, Alert, Chase, Attack, Search, Return, Dead }

    [SerializeField] private EnemyStats stats;

    [Header("Energy Core danger")]
    [Tooltip("Extra detection per carried core. 0.5 = x1.5, x2.0, x2.5 for 1, 2, 3 cores.")]
    [SerializeField] private float boostPerCore = 0.5f;

    [Header("Difficulty (set by level/progression later)")]
    public float speedMultiplier = 1f;
    public float damageMultiplier = 1f;

    [Header("Events (sounds, animations)")]
    public UnityEvent onPlayerSpotted;
    public UnityEvent onAttackStarted;
    public UnityEvent onAttackHit;
    public UnityEvent onPlayerLost;

    public State CurrentState { get; private set; } = State.Patrol;
    public EnemyStats Stats => stats;

    private NavMeshAgent agent;
    private EnemyHealth health;
    private EnemyFeedback feedback;
    private Transform player;
    private PlayerHealth playerHealth;
    private PlayerInventory playerInventory;

    private Vector3 home;
    private Vector3 lastKnownPlayerPos;
    private float stateTimer;
    private float nextAttackTime;
    private float nextRepath;
    private bool hitLanded;

    /// <summary>Base range x Energy Core boost. Calculated per enemy.</summary>
    public float CurrentDetectionRange =>
        stats.detectionRange * (1f + boostPerCore * CarriedCores);

    private int CarriedCores => playerInventory != null ? playerInventory.Cores : 0;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<EnemyHealth>();
        feedback = GetComponent<EnemyFeedback>();
        home = transform.position;
        if (stats != null) health.Configure(stats);
    }

    private void Start()
    {
        if (stats == null)
        {
            Debug.LogError($"{name}: no EnemyStats assigned.", this);
            enabled = false;
            return;
        }

        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            playerHealth = p.GetComponent<PlayerHealth>();
        }
        playerInventory = FindFirstObjectByType<PlayerInventory>();

        health.OnDied += HandleDeath;
        health.OnDamaged += HandleDamaged;
        agent.stoppingDistance = stats.attackRange * 0.8f;
        EnterPatrol();
    }

    private void OnDestroy()
    {
        if (health != null)
        {
            health.OnDied -= HandleDeath;
            health.OnDamaged -= HandleDamaged;
        }
    }

    private void Update()
    {
        if (player == null || CurrentState == State.Dead || !agent.isOnNavMesh) return;

        float dist = Vector3.Distance(transform.position, player.position);
        bool playerSafe = SafeZone.PlayerInside;
        bool canSee = !playerSafe && dist <= CurrentDetectionRange;

        switch (CurrentState)
        {
            case State.Patrol:
                TickPatrol();
                if (canSee) EnterAlert();
                break;

            case State.Alert:
                FaceTarget(player.position);
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f) EnterChase();
                break;

            case State.Chase:
                if (playerSafe || dist > CurrentDetectionRange * stats.loseSightMultiplier) EnterSearch();
                else if (Vector3.Distance(transform.position, home) > stats.leashRange) EnterReturn();
                else if (dist <= stats.attackRange && Time.time >= nextAttackTime) EnterAttack();
                else TickChase();
                break;

            case State.Attack:
                TickAttack(dist);
                break;

            case State.Search:
                TickSearch();
                if (canSee) EnterChase();
                break;

            case State.Return:
                if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.5f) EnterPatrol();
                break;
        }
    }

    // ---------------------------------------------------------------- Patrol
    private void EnterPatrol()
    {
        CurrentState = State.Patrol;
        agent.isStopped = false;
        agent.speed = stats.patrolSpeed * speedMultiplier;
        PickPatrolPoint();
    }

    private void TickPatrol()
    {
        if (agent.pathPending || agent.remainingDistance > agent.stoppingDistance + 0.3f) return;
        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f) PickPatrolPoint();
    }

    private void PickPatrolPoint()
    {
        stateTimer = Random.Range(stats.patrolWaitTime.x, stats.patrolWaitTime.y);
        Vector3 random = home + Random.insideUnitSphere * stats.patrolRadius;
        if (NavMesh.SamplePosition(random, out NavMeshHit hit, stats.patrolRadius, NavMesh.AllAreas))
            agent.SetDestination(hit.position);
    }

    // ----------------------------------------------------------------- Alert
    private void EnterAlert()
    {
        CurrentState = State.Alert;
        agent.isStopped = true;
        stateTimer = stats.alertTime;
        feedback?.ShowAlert();
        onPlayerSpotted?.Invoke();
    }

    // ----------------------------------------------------------------- Chase
    private void EnterChase()
    {
        CurrentState = State.Chase;
        agent.isStopped = false;
        agent.speed = stats.chaseSpeed * speedMultiplier;
        nextRepath = 0f;
    }

    private void TickChase()
    {
        lastKnownPlayerPos = player.position;
        if (Time.time < nextRepath) return;
        agent.SetDestination(player.position);
        nextRepath = Time.time + 0.2f;
    }

    // ---------------------------------------------------------------- Attack
    private void EnterAttack()
    {
        CurrentState = State.Attack;
        agent.isStopped = true;
        stateTimer = stats.attackWindup;
        hitLanded = false;
        feedback?.ShowWindup(stats.attackWindup);
        onAttackStarted?.Invoke();
    }

    private void TickAttack(float dist)
    {
        FaceTarget(player.position);
        stateTimer -= Time.deltaTime;
        if (stateTimer > 0f || hitLanded) return;

        hitLanded = true;
        nextAttackTime = Time.time + stats.attackCooldown;

        // The hit only lands if the player is still in range after the wind-up (so dodging works).
        if (dist <= stats.attackRange * 1.15f && !SafeZone.PlayerInside && playerHealth != null)
        {
            playerHealth.TakeDamage(Mathf.RoundToInt(stats.attackDamage * damageMultiplier));
            DamageFlash.Flash();
            onAttackHit?.Invoke();
        }
        EnterChase();
    }

    // ---------------------------------------------------------------- Search
    private void EnterSearch()
    {
        CurrentState = State.Search;
        agent.isStopped = false;
        agent.speed = stats.patrolSpeed * speedMultiplier;
        agent.SetDestination(lastKnownPlayerPos);
        stateTimer = stats.searchDuration;
        onPlayerLost?.Invoke();
    }

    private void TickSearch()
    {
        if (agent.pathPending || agent.remainingDistance > agent.stoppingDistance + 0.3f) return;
        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f) EnterReturn();
    }

    // ---------------------------------------------------------------- Return
    private void EnterReturn()
    {
        CurrentState = State.Return;
        agent.isStopped = false;
        agent.speed = stats.patrolSpeed * speedMultiplier;
        agent.SetDestination(home);
    }

    // ------------------------------------------------------- Damage / death
    private void HandleDamaged(int amount, Vector3 hitFrom)
    {
        // Getting hit always makes the enemy fight back.
        if (CurrentState == State.Patrol || CurrentState == State.Search || CurrentState == State.Return)
        {
            if (player != null) lastKnownPlayerPos = player.position;
            EnterChase();
        }
        // Knockback away from the attacker.
        Vector3 dir = transform.position - hitFrom;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f && agent.isOnNavMesh)
            agent.Move(dir.normalized * 1.2f * (1f - stats.knockbackResistance));
    }

    private void HandleDeath()
    {
        CurrentState = State.Dead;
        if (agent.isOnNavMesh) agent.isStopped = true;
        agent.enabled = false;
    }

    private void FaceTarget(Vector3 target)
    {
        Vector3 d = target - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 10f * Time.deltaTime);
    }

    private void OnDrawGizmosSelected()
    {
        if (stats == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, Application.isPlaying ? CurrentDetectionRange : stats.detectionRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, stats.attackRange);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(Application.isPlaying ? home : transform.position, stats.patrolRadius);
    }
}

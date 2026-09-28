using UnityEngine;
using UnityEngine.AI;

public class DinosaurAI : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public Animator animator;
    public NavMeshAgent agent;

    [Header("Movement")]
    public float normalSpeed = 2.5f;
    public float angrySpeed = 3.2f;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip roarSound;

    [Header("Vision")]
    public float sightRange = 20f;
    public float fieldOfView = 100f;
    public LayerMask visionLayers;

    [Header("Wandering")]
    public float wanderRadius = 15f;
    public float idleTime = 3f;

    [Header("Chasing")]
    public float losePlayerTime = 3f;

    [Header("Attack")]
    public float attackRange = 2.5f;
    public float attackCooldown = 1.5f;
    public float attackDamage = 25f;

    private float attackTimer;
    private float lostPlayerTimer;
    private float stateTimer;

    private enum State
    {
        Idle,
        Wandering,
        Chasing
    }

    private State currentState;

    private void Start()
    {
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        if (animator == null)
            animator = GetComponent<Animator>();

        agent.speed = normalSpeed;

        ChangeState(State.Idle);
    }

    private void Update()
    {
        if (player == null)
            return;

        // Make sure the NavMeshAgent is actually on a NavMesh
        if (!agent.isOnNavMesh)
            return;

        switch (currentState)
        {
            case State.Idle:
                UpdateIdle();
                break;

            case State.Wandering:
                UpdateWandering();
                break;

            case State.Chasing:
                UpdateChasing();
                break;
        }

        UpdateAnimation();
    }

    // =========================
    // IDLE
    // =========================

    private void UpdateIdle()
    {
        agent.isStopped = true;
        agent.speed = normalSpeed;

        stateTimer -= Time.deltaTime;

        // See player
        if (CanSeePlayer())
        {
            ChangeState(State.Chasing);
            return;
        }

        // Finished idling
        if (stateTimer <= 0f)
        {
            ChangeState(State.Wandering);
        }
    }

    // =========================
    // WANDERING
    // =========================

    private void UpdateWandering()
    {
        agent.speed = normalSpeed;

        // See player
        if (CanSeePlayer())
        {
            ChangeState(State.Chasing);
            return;
        }

        agent.isStopped = false;

        // Reached destination
        if (!agent.pathPending &&
            agent.remainingDistance <= agent.stoppingDistance + 0.2f)
        {
            ChangeState(State.Idle);
        }
    }

    // =========================
    // CHASING
    // =========================

    private void UpdateChasing()
    {
        agent.speed = angrySpeed;

        if (CanSeePlayer())
        {
            lostPlayerTimer = 0f;

            float distance = Vector3.Distance(
                transform.position,
                player.position
            );

            // Close enough to attack
            if (distance <= attackRange)
            {
                AttackPlayer();
            }
            else
            {
                agent.isStopped = false;
                agent.SetDestination(player.position);
            }
        }
        else
        {
            lostPlayerTimer += Time.deltaTime;

            // Give up after losing player
            if (lostPlayerTimer >= losePlayerTime)
            {
                ChangeState(State.Idle);
            }
        }
    }

    // =========================
    // ATTACK
    // =========================

    private void AttackPlayer()
    {
        agent.isStopped = true;

        attackTimer -= Time.deltaTime;

        // Face player
        Vector3 direction =
            player.position - transform.position;

        direction.y = 0f;

        if (direction != Vector3.zero)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(direction);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                10f * Time.deltaTime
            );
        }

        // Attack cooldown finished
        if (attackTimer <= 0f)
        {
            attackTimer = attackCooldown;

            // Only trigger animation if you have
            // created the Attack trigger.
            if (animator != null)
            {
                animator.SetTrigger("Attack");
            }

            DamagePlayer();
        }
    }

    // =========================
    // DAMAGE PLAYER
    // =========================

    private void DamagePlayer()
    {
        Damageable playerDamageable =
            player.GetComponentInParent<Damageable>();

        if (playerDamageable != null)
        {
            playerDamageable.TakeDamage(attackDamage);
        }
    }

    // =========================
    // CHANGE STATE
    // =========================

    private void ChangeState(State newState)
    {
        currentState = newState;

        switch (newState)
        {
            case State.Idle:

                agent.isStopped = true;
                agent.speed = normalSpeed;

                stateTimer = idleTime;

                break;


            case State.Wandering:

                agent.isStopped = false;
                agent.speed = normalSpeed;

                ChooseRandomDestination();

                break;


            case State.Chasing:

                agent.isStopped = false;
                agent.speed = angrySpeed;

                lostPlayerTimer = 0f;

                agent.SetDestination(player.position);

                // Don't do anything with the roar yet.
                // We'll add it properly later.

                break;
        }
    }

    // =========================
    // RANDOM WANDER DESTINATION
    // =========================

    private void ChooseRandomDestination()
    {
        Vector3 randomDirection =
            Random.insideUnitSphere * wanderRadius;

        randomDirection += transform.position;

        if (NavMesh.SamplePosition(
            randomDirection,
            out NavMeshHit hit,
            wanderRadius,
            NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
        }
        else
        {
            // Couldn't find a destination.
            // Try wandering again after idling.
            ChangeState(State.Idle);
        }
    }

    // =========================
    // VISION
    // =========================

    private bool CanSeePlayer()
    {
        Vector3 eyePosition =
            transform.position + Vector3.up * 1.5f;

        Vector3 playerPosition =
            player.position + Vector3.up * 1f;

        Vector3 directionToPlayer =
            playerPosition - eyePosition;

        float distanceToPlayer =
            directionToPlayer.magnitude;

        // Too far away
        if (distanceToPlayer > sightRange)
            return false;

        directionToPlayer.Normalize();

        // Field of view
        float angle = Vector3.Angle(
            transform.forward,
            directionToPlayer
        );

        if (angle > fieldOfView / 2f)
            return false;

        // Line of sight
        if (Physics.Raycast(
            eyePosition,
            directionToPlayer,
            out RaycastHit hit,
            sightRange,
            visionLayers))
        {
            if (hit.transform == player ||
                hit.transform.IsChildOf(player))
            {
                return true;
            }
        }

        return false;
    }

    // =========================
    // ANIMATION
    // =========================

    private void UpdateAnimation()
    {
        if (animator == null)
            return;

        float speed = agent.velocity.magnitude;

        animator.SetFloat(
            "Speed",
            speed
        );
    }

    // =========================
    // DEBUG
    // =========================

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            sightRange
        );

        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            attackRange
        );
    }
}
using UnityEngine;
using UnityEngine.AI;

public class DinosaurAI : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public Animator animator;
    public NavMeshAgent agent;

    [Header("Vision")]
    public float sightRange = 20f;
    public float fieldOfView = 100f;
    public LayerMask visionLayers;

    [Header("Wandering")]
    public float wanderRadius = 15f;
    public float idleTime = 3f;
    public float walkTime = 5f;

    [Header("Chasing")]
    public float losePlayerTime = 3f;

    private enum State
    {
        Idle,
        Wandering,
        Chasing
    }

    private State currentState;

    private float stateTimer;
    private float lostPlayerTimer;

    private void Start()
    {
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        if (animator == null)
            animator = GetComponent<Animator>();

        ChangeState(State.Idle);
    }

    private void Update()
    {
        if (player == null)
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

        stateTimer -= Time.deltaTime;

        // If we see the player, chase them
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
        // If we see the player, chase them
        if (CanSeePlayer())
        {
            ChangeState(State.Chasing);
            return;
        }

        agent.isStopped = false;

        // If we reached our destination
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
        if (CanSeePlayer())
        {
            lostPlayerTimer = 0f;

            agent.isStopped = false;
            agent.SetDestination(player.position);
        }
        else
        {
            lostPlayerTimer += Time.deltaTime;

            if (lostPlayerTimer >= losePlayerTime)
            {
                ChangeState(State.Idle);
            }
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

                stateTimer = idleTime;

                break;

            case State.Wandering:

                agent.isStopped = false;

                ChooseRandomDestination();

                break;

            case State.Chasing:

                agent.isStopped = false;

                lostPlayerTimer = 0f;

                agent.SetDestination(player.position);

                break;
        }
    }

    // =========================
    // WANDER DESTINATION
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
            // If we couldn't find a valid point,
            // try again after a short idle.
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

        // Check field of view
        float angle = Vector3.Angle(
            transform.forward,
            directionToPlayer
        );

        if (angle > fieldOfView / 2f)
            return false;

        // Check for walls/obstacles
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
    }
}
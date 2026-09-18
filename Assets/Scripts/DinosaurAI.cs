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
    public float minIdleTime = 2f;
    public float maxIdleTime = 5f;

    [Header("Chasing")]
    public float losePlayerTime = 3f;

    private bool chasingPlayer = false;
    private float idleTimer;
    private float lostPlayerTimer;

    private void Start()
    {
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        if (animator == null)
            animator = GetComponent<Animator>();

        idleTimer = Random.Range(minIdleTime, maxIdleTime);
    }

    private void Update()
    {
        if (player == null)
            return;

        if (CanSeePlayer())
        {
            StartChasing();
        }
        else if (chasingPlayer)
        {
            ContinueChasingOrSearch();
        }
        else
        {
            Wander();
        }

        UpdateAnimation();
    }

    private bool CanSeePlayer()
    {
        Vector3 directionToPlayer = player.position - transform.position;

        float distanceToPlayer = directionToPlayer.magnitude;

        if (distanceToPlayer > sightRange)
            return false;

        directionToPlayer.Normalize();

        float angle = Vector3.Angle(
            transform.forward,
            directionToPlayer
        );

        if (angle > fieldOfView / 2f)
            return false;

        Vector3 eyePosition = transform.position + Vector3.up * 1.5f;

        Vector3 playerPosition = player.position + Vector3.up * 1f;

        Vector3 rayDirection = playerPosition - eyePosition;

        if (Physics.Raycast(
            eyePosition,
            rayDirection.normalized,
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

    private void StartChasing()
    {
        chasingPlayer = true;
        lostPlayerTimer = 0f;

        agent.isStopped = false;
        agent.SetDestination(player.position);
    }

    private void ContinueChasingOrSearch()
    {
        lostPlayerTimer += Time.deltaTime;

        if (lostPlayerTimer < losePlayerTime)
        {
            agent.isStopped = false;
            agent.SetDestination(player.position);
        }
        else
        {
            chasingPlayer = false;
            lostPlayerTimer = 0f;

            idleTimer = Random.Range(
                minIdleTime,
                maxIdleTime
            );
        }
    }

    private void Wander()
    {
        if (idleTimer > 0f)
        {
            idleTimer -= Time.deltaTime;

            agent.isStopped = true;
            return;
        }

        if (!agent.hasPath || agent.remainingDistance <= 0.5f)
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
                agent.isStopped = false;
            }

            idleTimer = Random.Range(
                minIdleTime,
                maxIdleTime
            );
        }
    }

    private void UpdateAnimation()
    {
        if (animator == null)
            return;

        float speed = agent.velocity.magnitude;

        animator.SetFloat("Speed", speed);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            sightRange
        );
    }
}
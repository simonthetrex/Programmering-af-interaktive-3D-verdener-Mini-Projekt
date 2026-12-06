using UnityEngine;
using UnityEngine.AI;

public class TRexBossAI : MonoBehaviour
{
    public enum BossState
    {
        Waiting,
        Chasing,
        Attacking,
        Dead
    }

    [Header("References")]
    public Transform player;
    public AudioSource roarAudio;

    private NavMeshAgent agent;
    private Animator animator;
    private Damageable damageable;

    [Header("Movement")]
    public float chaseSpeed = 6f;

    [Header("Attack")]
    public float attackRange = 4f;
    public float attackDamage = 30f;
    public float attackCooldown = 3f;

    private float attackTimer = 0f;

    [Header("Arena")]
    public float activationRange = 15f;

    [Header("Death")]
    [Tooltip("The slow-motion + visual novel sequence that plays when the T-Rex hits 0 health.")]
    public TRexFinalPlea finalPlea;

    private BossState currentState = BossState.Waiting;

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        damageable = GetComponent<Damageable>();

        if (damageable != null)
            damageable.onDamaged.AddListener(OnDamaged);

        agent.speed = chaseSpeed;
        agent.isStopped = true;
    }

    private void OnDamaged()
    {
        if (currentState == BossState.Waiting && player != null)
            StartFight();
    }

    private void Update()
    {
        if (currentState == BossState.Dead)
            return;

        if (damageable != null && damageable.health <= 0f)
        {
            Die();
            return;
        }

        switch (currentState)
        {
            case BossState.Waiting:
                UpdateWaiting();
                break;

            case BossState.Chasing:
                UpdateChasing();
                break;

            case BossState.Attacking:
                UpdateAttacking();
                break;
        }

        UpdateAnimation();
    }

    private void UpdateWaiting()
    {
        if (player == null)
            return;

        float distance = Vector3.Distance(
            transform.position,
            player.position
        );

        if (distance <= activationRange)
        {
            StartFight();
        }
    }

    private void StartFight()
    {
        currentState = BossState.Chasing;

        agent.isStopped = false;
        agent.speed = chaseSpeed;

        if (roarAudio != null)
            roarAudio.Play();
    }

    private void UpdateChasing()
    {
        if (player == null)
            return;

        float distance = Vector3.Distance(
            transform.position,
            player.position
        );

        if (distance <= attackRange)
        {
            currentState = BossState.Attacking;
            agent.isStopped = true;
            attackTimer = 0f;
            return;
        }

        agent.isStopped = false;
        agent.SetDestination(player.position);
    }

    private void UpdateAttacking()
    {
        if (player == null)
            return;

        FacePlayer();

        float distance = Vector3.Distance(
            transform.position,
            player.position
        );

        // Player has escaped the bite range
        if (distance > attackRange + 2f)
        {
            currentState = BossState.Chasing;
            agent.isStopped = false;
            return;
        }

        attackTimer -= Time.deltaTime;

        if (attackTimer <= 0f)
        {
            attackTimer = attackCooldown;

            animator.SetTrigger("Bite");

            DamagePlayer();
        }
    }

    private void DamagePlayer()
    {
        PlayerHealth playerHealth =
            player.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(attackDamage);
        }
    }

    private void FacePlayer()
    {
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
                5f * Time.deltaTime
            );
        }
    }

    private void UpdateAnimation()
    {
        if (animator == null || agent == null)
            return;

        animator.SetFloat(
            "Speed",
            agent.velocity.magnitude
        );
    }

    private void Die()
    {
        currentState = BossState.Dead;

        agent.isStopped = true;
        agent.ResetPath();

        if (animator != null)
            animator.SetFloat("Speed", 0f);

        // From here on, the T-Rex is only "down", not truly dead.
        // The player decides her fate in the visual novel.
        if (finalPlea != null)
            finalPlea.Begin();
        else
            Debug.LogWarning("TRexBossAI: no Final Plea assigned, so nothing plays on death.");
    }

    private bool quitting;

    private void OnApplicationQuit()
    {
        quitting = true;
    }

    private void OnDestroy()
    {
        // Safety net: if something destroys the T-Rex the moment she hits 0 HP,
        // Update() never gets to call Die(), so start the sequence from here.
        if (quitting || !gameObject.scene.isLoaded) return; // ignore quit / scene reload
        if (currentState == BossState.Dead) return;         // Die() already handled it

        currentState = BossState.Dead;

        if (finalPlea != null)
            finalPlea.Begin();
    }
}

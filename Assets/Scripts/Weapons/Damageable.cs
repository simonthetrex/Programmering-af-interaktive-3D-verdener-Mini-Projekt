
using UnityEngine;
using UnityEngine.Events;

public class Damageable : MonoBehaviour
{
    [Header("Health")]
    public float maxHealth = 100f;
    public float health = 100f;

    [Header("Death")]
    public UnityEvent onDeath;
    public UnityEvent onDamaged = new UnityEvent();

    private bool isDead = false;

    private void Start()
    {
        health = maxHealth;
    }

    public void TakeDamage(float damage)
    {
        if (isDead)
            return;

        health -= damage;
        health = Mathf.Max(health, 0f);

        Debug.Log(
            gameObject.name +
            " took " +
            damage +
            " damage. Health: " +
            health
        );

        onDamaged.Invoke();

        if (health <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        Debug.Log(gameObject.name + " died.");

        onDeath.Invoke();

        Destroy(gameObject);
    }
}

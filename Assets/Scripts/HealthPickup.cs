using UnityEngine;

public class HealthPickup : MonoBehaviour
{
    public float healAmount = 25f;

    private void OnTriggerEnter(Collider other)
    {
        PlayerHealth playerHealth =
            other.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null)
            return;

        if (playerHealth.currentHealth >= playerHealth.maxHealth)
            return;

        playerHealth.Heal(healAmount);

        Destroy(gameObject);
    }
}
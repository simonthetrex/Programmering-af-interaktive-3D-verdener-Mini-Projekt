using UnityEngine;
using TMPro;

public class HealthUI : MonoBehaviour
{
    public PlayerHealth playerHealth;
    public TMP_Text healthText;

    private void Update()
    {
        if (playerHealth == null)
            return;

        healthText.text =
            "HEALTH: " +
            Mathf.CeilToInt(playerHealth.currentHealth);
    }
}
using UnityEngine;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 100;
    public Slider healthBar;

    private int currentHealth;
    private PlayerEquipment equipment;
    [Header("Game Over UI")]
    [SerializeField] private GameObject gameOverPanel;

    void Start()
    {
        equipment = GetComponent<PlayerEquipment>();
        currentHealth = maxHealth;
        healthBar.maxValue = maxHealth;
        healthBar.value = currentHealth;

        Debug.Log("Player health: " + currentHealth);
    }

    
    public void TakeDamage(int damage)
    {
        if (currentHealth <= 0)
            return;

        float reduction = equipment != null
            ? equipment.DamageReduction
            : 0f;

        int finalDamage = Mathf.CeilToInt(
            damage * (1f - reduction)
        );

        finalDamage = Mathf.Max(0, finalDamage);

        currentHealth = Mathf.Max(
            0,
            currentHealth - finalDamage
        );

        if (healthBar != null)
            healthBar.value = currentHealth;

        Debug.Log(
            $"Player took {finalDamage} damage " +
            $"({reduction * 100f:0}% blocked). " +
            $"Health: {currentHealth}"
        );

        if (currentHealth == 0)
            Die();
    }



    void Die()
    {
        Debug.Log("Player has died!");
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        GetComponent<PlayerMovement>().enabled = false;
    }
}
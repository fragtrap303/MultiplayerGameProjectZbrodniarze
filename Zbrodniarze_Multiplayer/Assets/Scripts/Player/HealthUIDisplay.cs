using UnityEngine;
using UnityEngine.UI;

public class HealthUIDisplay : MonoBehaviour
{
    [SerializeField] private Image healthBar;
    private Health healthComponent;

    private void Awake()
    {
        healthComponent = GetComponent<Health>();
        
        if (healthBar == null)
        {
            healthBar = GetComponentInChildren<Image>();
        }

        if (healthBar == null)
        {
            Debug.LogError($"Could not find HealthBar UI for {gameObject.name}");
        }
    }

    private void Start()
    {
        // Only show UI for owner
        if (healthComponent != null && !healthComponent.IsOwner)
        {
            Debug.LogWarning($"HealthUIDisplay on {gameObject.name} is NOT owner - disabling UI");
            gameObject.SetActive(false);
            return;
        }

        if (healthComponent != null)
        {
            healthComponent.HealthChanged += UpdateHealthBar;
            UpdateHealthBar(healthComponent.GetCurrentHealth(), healthComponent.GetMaxHealth());
            Debug.Log($"HealthUIDisplay: Connected for {gameObject.name}");
        }
    }

    private void OnDestroy()
    {
        if (healthComponent != null)
        {
            healthComponent.HealthChanged -= UpdateHealthBar;
        }
    }

    private void UpdateHealthBar(float currentHealth, float maxHealth)
    {
        if (healthBar != null && maxHealth > 0)
        {
            healthBar.fillAmount = currentHealth / maxHealth;
        }
    }
}
using UnityEngine;
using Unity.Netcode;
using System.Reflection;
using UnityEngine.UI;

public class Health : NetworkBehaviour
{
    public GameObject[] joints;
    public Animator anim;

    [SerializeField] private float maxHealth = 100f;

    private readonly NetworkVariable<float> currentHealth = new NetworkVariable<float>();
    private Renderer[] playerRenderers;
    private Collider[] playerColliders;
    private RoundManager roundManager;

    // Event that fires when health changes (for local UI only)
    public event System.Action<float, float> HealthChanged;

    private void Awake()
    {
        playerRenderers = GetComponentsInChildren<Renderer>(true);
        playerColliders = GetComponentsInChildren<Collider>(true);
        
        anim.enabled = true;
        foreach (GameObject joint in joints)
        {
            joint.GetComponent<Rigidbody>().isKinematic = true;
        }
    }

    private void Start()
    {
        // Find RoundManager in scene
        roundManager = FindFirstObjectByType<RoundManager>();
        if (roundManager == null)
        {
            Debug.LogWarning("Health: RoundManager not found in scene!");
        }
    }

    private void Update()
    { 
        if (!IsOwner) return;
        
        if (Input.GetKeyDown(KeyCode.O))
        {
            RespawnServerRpc();
        }
    }

    public override void OnNetworkSpawn()
    {
        currentHealth.OnValueChanged += OnHealthChanged;

        if (IsServer)
        {
            currentHealth.Value = maxHealth;
        }

        ApplyDeathState(currentHealth.Value <= 0f);
        
        // Notify UI of current health
        if (IsOwner)
        {
            HealthChanged?.Invoke(currentHealth.Value, maxHealth);
        }
    }

    public override void OnNetworkDespawn()
    {
        currentHealth.OnValueChanged -= OnHealthChanged;
    }

    public void TakeDamage(float damage)
    {
        if (!IsServer || damage <= 0f || currentHealth.Value <= 0f)
            return;

        currentHealth.Value = Mathf.Max(currentHealth.Value - damage, 0f);

        Debug.Log($"{gameObject.name} HP: {currentHealth.Value}/{maxHealth}");

        if (currentHealth.Value <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        Debug.Log($"{gameObject.name} died");
        ApplyDeathState(true);

        anim.enabled = false;
        foreach (GameObject joint in joints)
        {
            joint.GetComponent<Rigidbody>().isKinematic = false;
        }

        // End the round when player dies (server only)
        if (IsServer && roundManager != null)
        {
            Debug.Log("Round ending due to player death");
            roundManager.EndRound();
        }
    }

    private void OnHealthChanged(float oldHealth, float newHealth)
    {
        if (IsOwner)
        {
            HealthChanged?.Invoke(newHealth, maxHealth);
        }

        if (newHealth <= 0f && oldHealth > 0f)
        {
            Die();
        }
    }

    private void ApplyDeathState(bool isDead)
    {
        Debug.Log(isDead ? "Player is dead" : "Player is alive");
    }

    public void Respawn()
    {
        if (!IsOwner)
        {
            Debug.LogWarning("Only the owner can request respawn!");
            return;
        }

        RespawnServerRpc();
    }

    [ServerRpc]
    private void RespawnServerRpc()
    {
        currentHealth.Value = maxHealth;
        ApplyDeathState(false);

        // Reset ragdoll pose before re-enabling animator
        foreach (GameObject joint in joints)
        {
            Rigidbody rb = joint.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
            }
        }

        // Reset animator state
        anim.enabled = true;
        anim.SetTrigger("Reset");

        Debug.Log($"{gameObject.name} respawned!");
    }

    public float GetCurrentHealth()
    {
        return currentHealth.Value;
    }

    public float GetMaxHealth()
    {
        return maxHealth;
    }
}
using UnityEngine;
using Unity.Netcode;
using System.Reflection;
using UnityEngine.UI;

public class Health : NetworkBehaviour
{
    public GameObject[] joints;
    public Animator anim;

    [SerializeField] private Image healthBar;
    [SerializeField] private float maxHealth = 100f;

    private readonly NetworkVariable<float> currentHealth = new NetworkVariable<float>();
    private Renderer[] playerRenderers;
    private Collider[] playerColliders;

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
    private void Update()
    { 
            if (Input.GetKeyDown(KeyCode.O))
        {
            Respawn();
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

        healthBar.fillAmount = currentHealth.Value / maxHealth;

        if (currentHealth.Value <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        Debug.Log($"{gameObject.name} umarł i nie żyje.");
        ApplyDeathState(true);

        anim.enabled = false;
        foreach (GameObject joint in joints)
        {
            joint.GetComponent<Rigidbody>().isKinematic = false;
        }
    }

    private void OnHealthChanged(float oldHealth, float newHealth)
    {
        if (newHealth <= 0f)
        {
            Die();
        }
    }

    private void ApplyDeathState(bool isDead)
    {
        // foreach (Renderer playerRenderer in playerRenderers)
        // {
        //     playerRenderer.enabled = !isDead;
        // }

        // foreach (Collider playerCollider in playerColliders)
        // {
        //     playerCollider.enabled = !isDead;
        // }
        Debug.Log("kurwa nie żyje");
    }

    public void Respawn()
    {
        currentHealth.Value = maxHealth;
        ApplyDeathState(false);
       
        anim.enabled = true;
        foreach (GameObject joint in joints)
        {
            joint.GetComponent<Rigidbody>().isKinematic = true;
        }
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
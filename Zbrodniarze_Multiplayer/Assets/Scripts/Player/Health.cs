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
    
    private Rigidbody[] ragdollBodies;
    private CharacterController characterController;
    private bool isRagdolled;
    [SerializeField] private float respawnDelay = 7f;

    private Vector3[] startLocalPos;
    private Quaternion[] startLocalRot;

    public Animator damageOverlay;

    // Event that fires when health changes (for local UI only)
    public event System.Action<float, float> HealthChanged;

    private void Awake()
    {
        Debug.Log($"{name} anim obj={anim.gameObject.name} enabled={anim.enabled} activeInHierarchy={anim.gameObject.activeInHierarchy}", anim);
        playerRenderers = GetComponentsInChildren<Renderer>(true);
        playerColliders = GetComponentsInChildren<Collider>(true);
        characterController = GetComponent<CharacterController>();

        var list = new System.Collections.Generic.List<Rigidbody>();
        foreach (Rigidbody rb in GetComponentsInChildren<Rigidbody>(true))
            if (rb.gameObject != gameObject)
                list.Add(rb);
        ragdollBodies = list.ToArray();
        
        anim.enabled = true;
        foreach (Rigidbody rb in ragdollBodies)
            rb.isKinematic = true;
        startLocalPos = new Vector3[ragdollBodies.Length];
        startLocalRot = new Quaternion[ragdollBodies.Length];
        for (int i = 0; i < ragdollBodies.Length; i++)
        {
            startLocalPos[i] = ragdollBodies[i].transform.localPosition;
            startLocalRot[i] = ragdollBodies[i].transform.localRotation;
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
        anim.Rebind();
        anim.Update(0f);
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

        // Explicitly reset animator to idle state
        if (anim != null && anim.enabled)
        {
            anim.SetFloat("Blend", 0f);
            anim.SetBool("isCrouching", false);
        }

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

        // if (currentHealth.Value <= 0f)
        // {
        //     Die();
        // }
    }

    private void Die()
    {
        Debug.Log($"{gameObject.name} died");
        // ApplyDeathState(true);

        // End the round when player dies (server only)
        if (IsServer && roundManager != null)
        {
            Debug.Log("Round ending due to player death");
            roundManager.EndRound();
        }
        if (IsServer) StartCoroutine(RespawnAfterDelay());
    }

    private System.Collections.IEnumerator RespawnAfterDelay()
    {
        yield return new WaitForSeconds(respawnDelay);

        if (IsSpawned && currentHealth.Value <= 0f)
        {
            currentHealth.Value = maxHealth;
        }
    }

    private void OnHealthChanged(float oldHealth, float newHealth)
    {
        if (IsOwner)
        {
            HealthChanged?.Invoke(newHealth, maxHealth);
            if (newHealth < oldHealth)
            {
                damageOverlay.SetTrigger("damaged");
            }
        }
        
        if (newHealth <= 0f && oldHealth > 0f)
        {
            ApplyDeathState(true);
            Die();
        }
        else if (newHealth > 0f && oldHealth <= 0f)
        {
            ApplyDeathState(false);
        }
    }

    private void ApplyDeathState(bool isDead)
    {
        SetRagdoll(isDead);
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

    void SetRagdoll(bool ragdoll)
    {
        if (ragdoll == isRagdolled) return;
            isRagdolled = ragdoll;
        anim.enabled = !ragdoll;
        Debug.Log($"{name} anim obj={anim.gameObject.name} enabled={anim.enabled} activeInHierarchy={anim.gameObject.activeInHierarchy}", anim);
        foreach (Rigidbody rb in ragdollBodies)
        {
            if (ragdoll)
            {
                rb.isKinematic = false;
            }
            else
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = true;
            }
        }
        if (!ragdoll)
        {
            for (int i = 0; i < ragdollBodies.Length; i++)
            {
                ragdollBodies[i].transform.localPosition = startLocalPos[i];
                ragdollBodies[i].transform.localRotation = startLocalRot[i];
            }
            anim.Rebind();
            anim.Update(0f);

            // Ensure animator starts in idle state
            anim.SetFloat("Blend", 0f);
            anim.SetBool("isCrouching", false);
        }
        int nonKin = 0;
        foreach (Rigidbody r in GetComponentsInChildren<Rigidbody>(true))
        if (!r.isKinematic) nonKin++;
            Debug.Log($"{name} SetRagdoll({ragdoll}) animEnabled={anim.enabled} nonKinematicBodies={nonKin} joints={joints.Length} allBodies={GetComponentsInChildren<Rigidbody>(true).Length}");
    }
}
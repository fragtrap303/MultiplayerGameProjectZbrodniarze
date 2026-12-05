using UnityEngine;
using Unity.Netcode;

public class AmmoUIDisplay : MonoBehaviour
{
    private BaseShooting baseShooting;
    private AmmoUI ammoUI;

    private void Awake()
    {
        baseShooting = GetComponentInParent<BaseShooting>();
        ammoUI = GetComponent<AmmoUI>();

        Debug.Log($"AmmoUIDisplay Awake on {gameObject.name}: BaseShooting={baseShooting != null}, AmmoUI={ammoUI != null}");
    }

    private void Start()
    {
        ConnectUI();
    }

    private void ConnectUI()
    {
        if (baseShooting == null)
        {
            baseShooting = GetComponentInParent<BaseShooting>();
        }

        if (ammoUI == null)
        {
            ammoUI = GetComponent<AmmoUI>();
        }

        if (baseShooting == null || ammoUI == null)
        {
            Debug.LogError($"AmmoUIDisplay on {gameObject.name}: BaseShooting={baseShooting}, AmmoUI={ammoUI}");
            return;
        }

        // IMPORTANT: Only show UI for owner
        if (!baseShooting.IsOwner)
        {
            Debug.LogWarning($"AmmoUIDisplay on {gameObject.name} is NOT owner - disabling UI");
            gameObject.SetActive(false);
            return;
        }

        ammoUI.SetBaseShooting(baseShooting);
        Debug.Log($"AmmoUIDisplay: Connected to {gameObject.name} (IsOwner=true)");
    }
}
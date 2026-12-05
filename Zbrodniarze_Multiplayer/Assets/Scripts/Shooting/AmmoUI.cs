using TMPro;
using UnityEngine;

public class AmmoUI : MonoBehaviour
{
    [Header("Ammo UI")]
    public BaseShooting baseShooting;
    [SerializeField] private TMP_Text ammoText;
    [SerializeField] private TMP_Text reloadText;

    public void SetBaseShooting(BaseShooting shooting)
    {
        baseShooting = shooting;
        if (baseShooting != null)
        {
            Debug.Log($"AmmoUI: Connected to BaseShooting");
        }
    }

    private void OnEnable()
    {
        if (baseShooting == null)
        {
            Debug.LogWarning("AmmoUI: baseShooting is null!");
            return;
        }

        baseShooting.AmmoChanged += UpdateAmmoDisplay;
        baseShooting.ReloadStateChanged += UpdateReloadDisplay;

        UpdateAmmoDisplay(
            baseShooting.CurrentAmmo,
            baseShooting.ReserveAmmo
        );

        UpdateReloadDisplay(baseShooting.IsReloading);
        
        Debug.Log($"AmmoUI subscribed - Ammo: {baseShooting.CurrentAmmo}/{baseShooting.ReserveAmmo}");
    }

    private void OnDisable()
    {
        if (baseShooting == null)
            return;

        baseShooting.AmmoChanged -= UpdateAmmoDisplay;
        baseShooting.ReloadStateChanged -= UpdateReloadDisplay;
    }

    private void UpdateAmmoDisplay(int currentAmmo, int reserveAmmo)
    {
        if (ammoText != null)
        {
            ammoText.text = $"{currentAmmo} / {baseShooting.MagazineSize}";
        }
    }

    private void UpdateReloadDisplay(bool isReloading)
    {
        if (reloadText != null)
        {
            reloadText.text = isReloading ? "RELOADING..." : "";
        }
    }
}
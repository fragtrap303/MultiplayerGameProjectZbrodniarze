using UnityEngine;
using Unity.Netcode;
using UnityEngine.Networking;
using System.Reflection;
using System.Runtime.CompilerServices;

public class BaseShooting : NetworkBehaviour
{
    [Header("Projectile")]
    [SerializeField] private Projectile projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float projectileSpeed = 30f;

    [Header("Fire Mode")]
    [SerializeField] private FireMode fireMode = FireMode.Single;

    [Header("Shooting")]
    [SerializeField] private float fireRate = 0.2f;
    [SerializeField] private int burstCount = 3;
    [SerializeField] private float burstCooldown = 0.4f;
    [SerializeField] private int projectilesPerShot = 1;
    [SerializeField] private float spread = 0f;

    [Header("Ammo")]
    [SerializeField] private int magazineSize = 30;
    [SerializeField] private int startingReserveAmmo = 90;
    [SerializeField] private float reloadTime = 2f;
    [SerializeField] private KeyCode reloadKey = KeyCode.R;
    [SerializeField] private bool autoReloadWhenEmpty = true;

    // NetworkVariables for synchronization
    private NetworkVariable<int> networkCurrentAmmo = new();
    private NetworkVariable<int> networkReserveAmmo = new();
    private NetworkVariable<bool> networkIsReloading = new();

    [Header("References")]
    [SerializeField] private Animator playerAnimator;
    [SerializeField] private Animator FPSAnimator;
    [SerializeField] private WeaponConfig weaponConfig;   
    [SerializeField] private shootParticlesPlay shootParticles;
    [SerializeField] private GameObject flashlight;

    private float nextFireTime;
    private bool isBursting;
    
    // Local references to network variables
    public int CurrentAmmo => networkCurrentAmmo.Value;
    public int ReserveAmmo => networkReserveAmmo.Value;
    public int MagazineSize => magazineSize;
    public bool IsReloading => networkIsReloading.Value;
    public WeaponConfig Weapon => weaponConfig;

    public event System.Action<int, int> AmmoChanged;
    public event System.Action<bool> ReloadStateChanged;

    private void Update()
    {
        if (!IsOwner)
        {
            //Debug.Log($"BaseShooting.Update - NOT owner on {gameObject.name}");
            return;
        }

        if (Input.GetKeyDown(reloadKey))
        {
            Debug.Log($"Reload key pressed on {gameObject.name} - Calling RequestReloadServerRpc");
            RequestReloadServerRpc();
        }

        if (networkIsReloading.Value)
            return;

        switch (fireMode)
        {
            case FireMode.Single:
                HandleSingleFire();
                break;
            case FireMode.Automatic:
                HandleAutomaticFire();
                break;
            case FireMode.Burst:
                HandleBurstFire();
                break;
        }

        if(Input.GetKeyDown(KeyCode.F))
        {
            flashlight.SetActive(!flashlight.activeSelf);
        }
    }

    public override void OnNetworkSpawn()
    {
        Debug.Log($"BaseShooting.OnNetworkSpawn - IsOwner: {IsOwner}, IsServer: {IsServer}, ClientId: {OwnerClientId}");

        // Subscribe to changes (all players can listen)
        networkCurrentAmmo.OnValueChanged += OnAmmoChanged;
        networkReserveAmmo.OnValueChanged += OnAmmoChanged;
        networkIsReloading.OnValueChanged += OnReloadStateChanged;

        // ONLY SERVER initializes values
        if (IsServer)
        {
            networkCurrentAmmo.Value = magazineSize;
            networkReserveAmmo.Value = startingReserveAmmo;
            Debug.Log($"Server initialized ammo for ClientId {OwnerClientId}: {networkCurrentAmmo.Value}/{networkReserveAmmo.Value}");
        }

        // All players get initial UI update
        NotifyAmmoChanged();
    }
    private void InitializeUI()
    {
        NotifyAmmoChanged();
    }


    private void OnAmmoChanged(int oldValue, int newValue)
    {
        NotifyAmmoChanged();
    }

    private void OnReloadStateChanged(bool oldValue, bool newValue)
    {
        ReloadStateChanged?.Invoke(newValue);
    }

    public void ApplyWeapon(WeaponConfig w)
    {
        StopAllCoroutines();
        isBursting = false;

        fireMode = w.fireMode;
        fireRate = w.fireRate;
        burstCount = w.burstCount;
        burstCooldown = w.burstCooldown;
        projectilesPerShot = w.projectilesPerShot;
        spread = w.spread;
        projectileSpeed = w.projectileSpeed;
        magazineSize = w.magazineSize;
        startingReserveAmmo = w.startingReserveAmmo;
        reloadTime = w.reloadTime;

        // Pass only serializable values
        ApplyWeaponServerRpc(w.magazineSize, w.startingReserveAmmo);

        nextFireTime = 0f;
        ReloadStateChanged?.Invoke(false);
    }

    [ServerRpc]
    private void ApplyWeaponServerRpc(int newMagazineSize, int newStartingReserveAmmo)
    {
        networkCurrentAmmo.Value = newMagazineSize;
        networkReserveAmmo.Value = newStartingReserveAmmo;
        NotifyAmmoChanged();
    }

    private void HandleSingleFire()
    {
        if (Input.GetMouseButtonDown(0) && Time.time >= nextFireTime)
        {
            Shoot();
            nextFireTime = Time.time + fireRate;
        }
    }

    private void HandleAutomaticFire()
    {
        if (Input.GetMouseButton(0) && Time.time >= nextFireTime)
        {
            Shoot();
            nextFireTime = Time.time + fireRate;
        }
    }

    private void HandleBurstFire()
    {
        if (Input.GetMouseButtonDown(0) &&
            Time.time >= nextFireTime &&
            !isBursting)
        {
            StartCoroutine(Burst());
        }
    }

    private System.Collections.IEnumerator Burst()
    {
        isBursting = true;

        for (int i = 0; i < burstCount; i++)
        {
            if (networkIsReloading.Value || networkCurrentAmmo.Value <= 0)
                break;

            Shoot();

            if (i < burstCount - 1)
                yield return new WaitForSeconds(fireRate);
        }

        nextFireTime = Time.time + burstCooldown;
        isBursting = false;
    }

    private void Shoot()
    {
        if (networkIsReloading.Value || networkCurrentAmmo.Value <= 0)
            return;

        shootParticles.ShootParticles();
        UpdateAmmoServerRpc();

        for (int i = 0; i < projectilesPerShot; i++)
        {
            PlayShootAnimationRpc();
            ShootProjectile();
        }

        // Auto-reload after ammo is reduced
        if (autoReloadWhenEmpty && networkReserveAmmo.Value > 0)
        {
            // Call after a frame so ammo reduction syncs first
            Invoke(nameof(CheckAutoReload), 0.01f);
        }
    }

    private void CheckAutoReload()
    {
        if (networkCurrentAmmo.Value <= 0 && networkReserveAmmo.Value > 0)
        {
            RequestReloadServerRpc();
        }
    }

    [ServerRpc]
    private void UpdateAmmoServerRpc()
    {
        if (networkCurrentAmmo.Value > 0)
        {
            networkCurrentAmmo.Value--;
            NotifyAmmoChanged();
        }
    }

    [Rpc(SendTo.Everyone)]
    private void PlayShootAnimationRpc()
    {
        if (IsOwner)
            FPSAnimator.SetTrigger("didShoot");
        else
            playerAnimator.SetTrigger("didShoot");
    }

    private void ShootProjectile()
    {
        Vector3 direction = GetShootDirection();
        ShootProjectileServerRpc(firePoint.position, direction);
    }

    [ServerRpc]
    private void ShootProjectileServerRpc(Vector3 position, Vector3 direction)
    {
        Projectile projectile = Instantiate(
            projectilePrefab,
            position,
            Quaternion.LookRotation(direction)
        );

        if (weaponConfig != null && weaponConfig.damage > 0f)
            projectile.Configure(weaponConfig);

        projectile.SetShooter(NetworkObject);
        projectile.NetworkObject.Spawn();

        Rigidbody rb = projectile.GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.linearVelocity = direction * projectileSpeed;
        }
    }

    private Vector3 GetShootDirection()
    {
        Vector3 direction = firePoint.forward;

        if (spread > 0f)
        {
            direction = Quaternion.Euler(
                Random.Range(-spread, spread),
                Random.Range(-spread, spread),
                0f
            ) * direction;
        }

        return direction.normalized;
    }

    [ServerRpc]
    private void RequestReloadServerRpc()
    {
        Debug.Log($"RequestReloadServerRpc called on server for ClientId {OwnerClientId}, IsServer={IsServer}");

        if (networkIsReloading.Value ||
            networkCurrentAmmo.Value >= magazineSize ||
            networkReserveAmmo.Value <= 0)
        {
            Debug.Log($"Reload blocked: IsReloading={networkIsReloading.Value}, Ammo={networkCurrentAmmo.Value}, Reserve={networkReserveAmmo.Value}");
            return;
        }

        Debug.Log($"Starting reload for ClientId {OwnerClientId}");
        StartCoroutine(ReloadRoutine());
    }

    private void NotifyAmmoChanged()
    {
        AmmoChanged?.Invoke(networkCurrentAmmo.Value, networkReserveAmmo.Value);
    }

    private System.Collections.IEnumerator ReloadRoutine()
    {
        networkIsReloading.Value = true;
        ReloadStateChanged?.Invoke(true);

        PlayReloadAnimationRpc();

        yield return new WaitForSeconds(reloadTime);

        int neededAmmo = magazineSize - networkCurrentAmmo.Value;
        int ammoToLoad = Mathf.Min(neededAmmo, networkReserveAmmo.Value);

        networkCurrentAmmo.Value += ammoToLoad;
        networkReserveAmmo.Value -= ammoToLoad;

        NotifyAmmoChanged();

        networkIsReloading.Value = false;
        ReloadStateChanged?.Invoke(false);
    }

    [Rpc(SendTo.Everyone)]
    private void PlayReloadAnimationRpc()
    {
        if (IsOwner)
            FPSAnimator.SetTrigger("didReload");
        else
            playerAnimator.SetTrigger("didReload");
    }
}
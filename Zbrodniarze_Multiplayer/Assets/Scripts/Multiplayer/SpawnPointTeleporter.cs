using UnityEngine;
using Unity.Netcode;
using System.Collections;

public class SpawnPointTeleporter : NetworkBehaviour
{
    private int playerIndex = -1;
    private RoundManager roundManager;
    private bool subscribed = false;

    public void SetPlayerIndex(int index)
    {
        playerIndex = index;
        Debug.Log($"SpawnPointTeleporter.SetPlayerIndex({index})");
    }

    public void SetRoundManager(RoundManager manager)
    {
        roundManager = manager;
        TrySubscribe();
    }

    private void Start()
    {
        // If playerIndex wasn't set (client side), calculate it from OwnerClientId
        if (playerIndex == -1 && IsSpawned)
        {
            playerIndex = (int)OwnerClientId;
            Debug.Log($"SpawnPointTeleporter: Calculated playerIndex from OwnerClientId: {playerIndex}");
        }

        // Delay to ensure RoundManager is ready
        StartCoroutine(FindAndSubscribeDelay());
    }

    private IEnumerator FindAndSubscribeDelay()
    {
        yield return new WaitForSeconds(0.1f);
        
        if (roundManager == null)
        {
            roundManager = FindObjectOfType<RoundManager>();
            Debug.Log($"SpawnPointTeleporter ({playerIndex}): Found RoundManager={roundManager != null}");
        }

        TrySubscribe();
    }

    private void TrySubscribe()
    {
        if (subscribed || roundManager == null)
        {
            if (roundManager == null)
                Debug.LogWarning($"SpawnPointTeleporter ({playerIndex}): Cannot subscribe - RoundManager is null");
            return;
        }

        roundManager.OnRoundStarted += OnRoundStarted;
        subscribed = true;
        Debug.Log($"SpawnPointTeleporter ({playerIndex}): Successfully subscribed to OnRoundStarted");
    }

    private void OnDestroy()
    {
        if (subscribed && roundManager != null)
        {
            roundManager.OnRoundStarted -= OnRoundStarted;
        }
    }

    private void OnRoundStarted()
    {
        if (roundManager == null)
        {
            Debug.LogWarning($"SpawnPointTeleporter ({playerIndex}): OnRoundStarted - RoundManager is null!");
            return;
        }

        Debug.Log($"SpawnPointTeleporter ({playerIndex}): Teleporting to spawn point");
        roundManager.TeleportToSpawn(transform, playerIndex);
    }
}
using UnityEngine;
using Unity.Netcode;

public class PlayerRoundHandler : NetworkBehaviour
{
    private RoundManager roundManager;

    private void Start()
    {
        Debug.Log($"PlayerRoundHandler.Start() on {(IsOwner ? "OWNER" : "NON-OWNER")} - ClientId={OwnerClientId}");
        
        roundManager = FindObjectOfType<RoundManager>();
        
        if (roundManager == null)
        {
            Debug.LogError($"PlayerRoundHandler ({OwnerClientId}): RoundManager not found!");
            return;
        }

        roundManager.OnRoundStarted += TeleportToMySpawnPoint;
        Debug.Log($"PlayerRoundHandler ({OwnerClientId}): Successfully subscribed to OnRoundStarted");

        // If round is already active, teleport immediately
        if (roundManager.RoundActive)
        {
            Debug.Log($"PlayerRoundHandler ({OwnerClientId}): Round already active, teleporting immediately");
            TeleportToMySpawnPoint();
        }
    }

    private void OnDestroy()
    {
        if (roundManager != null)
        {
            roundManager.OnRoundStarted -= TeleportToMySpawnPoint;
        }
    }

    private void TeleportToMySpawnPoint()
    {
        int spawnIndex = (int)OwnerClientId;
        Debug.Log($"PlayerRoundHandler ({OwnerClientId}): OnRoundStarted fired! Attempting teleport to spawn {spawnIndex}");
        
        if (roundManager == null)
        {
            Debug.LogError($"PlayerRoundHandler ({OwnerClientId}): RoundManager is null!");
            return;
        }

        Transform spawnPoint = roundManager.GetSpawnPoint(spawnIndex);
        
        if (spawnPoint == null)
        {
            Debug.LogError($"PlayerRoundHandler ({OwnerClientId}): GetSpawnPoint({spawnIndex}) returned null!");
            Debug.Log($"PlayerRoundHandler: CurrentMapData={roundManager.CurrentMapData}");
            if (roundManager.CurrentMapData != null)
            {
                Debug.Log($"PlayerRoundHandler: SpawnPoints count={roundManager.CurrentMapData.spawnPoints?.Length ?? -1}");
            }
            return;
        }

        Debug.Log($"PlayerRoundHandler ({OwnerClientId}): Found spawn point at {spawnPoint.position}, teleporting...");
        roundManager.TeleportToSpawn(transform, spawnIndex);
        Debug.Log($"PlayerRoundHandler ({OwnerClientId}): Teleport complete, new position={transform.position}");
    }
}
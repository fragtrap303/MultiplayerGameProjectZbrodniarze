using UnityEngine;

public class PlayerSpawnHandler : MonoBehaviour
{
    private int playerIndex;
    private RoundManager roundManager;
    private bool hasSpawned = false;

    public void Initialize(int index, RoundManager manager)
    {
        playerIndex = index;
        roundManager = manager;

        if (roundManager != null)
        {
            roundManager.OnRoundStarted += TeleportToSpawnPoint;
        }
    }

    private void OnDestroy()
    {
        if (roundManager != null)
        {
            roundManager.OnRoundStarted -= TeleportToSpawnPoint;
        }
    }

    private void TeleportToSpawnPoint()
    {
        if (hasSpawned || roundManager == null)
            return;

        hasSpawned = true;

        // Get Health component and call respawn
        Health health = GetComponent<Health>();
        if (health != null)
        {
            health.Respawn();
        }

        Transform spawnPoint = roundManager.GetSpawnPoint(playerIndex);
        if (spawnPoint != null)
        {
            Debug.Log($"Teleporting player {playerIndex} to spawn point at {spawnPoint.position}");
            roundManager.TeleportToSpawn(transform, playerIndex);
        }
        else
        {
            Debug.LogWarning($"No spawn point found for player {playerIndex}");
        }
    }
}
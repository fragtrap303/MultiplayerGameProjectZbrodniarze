using Unity.Netcode;
using UnityEngine;

public class PlayerSpawner : MonoBehaviour
{
    [SerializeField] private GameObject playerPrefab;
    private RoundManager roundManager;
    private int nextPlayerIndex = 0;

    private void Start()
    {
        if (NetworkManager.Singleton == null)
        {
            Debug.LogError("NetworkManager not found!");
            return;
        }

        roundManager = FindFirstObjectByType<RoundManager>();
        if (roundManager == null)
        {
            Debug.LogError("PlayerSpawner: RoundManager not found in scene!");
            return;
        }

        // Subscribe on both server and client, but only server will spawn
        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        Debug.Log($"PlayerSpawner initialized (IsServer={NetworkManager.Singleton.IsServer}, IsClient={NetworkManager.Singleton.IsClient})");
    }

    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
        }
    }

    private void OnClientConnected(ulong clientId)
    {
        Debug.Log($"PlayerSpawner.OnClientConnected({clientId}): IsServer={NetworkManager.Singleton.IsServer}, IsClient={NetworkManager.Singleton.IsClient}");

        // Only server spawns
        if (!NetworkManager.Singleton.IsServer)
        {
            Debug.Log($"Not server, skipping spawn");
            return;
        }

        Debug.Log($"PlayerSpawner: SERVER spawning player for ClientId {clientId}");
        SpawnPlayer(clientId);
    }

    private void SpawnPlayer(ulong clientId)
    {
        Vector3 spawnPos = Vector3.zero;
        Quaternion spawnRot = Quaternion.identity;

        Debug.Log($"PlayerSpawner: Spawning player {clientId}");

        GameObject playerInstance = Instantiate(playerPrefab, spawnPos, spawnRot);
        NetworkObject networkObject = playerInstance.GetComponent<NetworkObject>();
        
        if (networkObject != null)
        {
            networkObject.SpawnAsPlayerObject(clientId);
            Debug.Log($"PlayerSpawner: Player {clientId} spawned");
        }
        else
        {
            Debug.LogError("Player prefab missing NetworkObject!");
            Destroy(playerInstance);
        }
    }
}
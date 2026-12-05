using System;
using System.Collections;
using UnityEngine;
using Unity.Netcode;

public class RoundManager : NetworkBehaviour
{
    [Header("Maps")]
    [SerializeField] private GameObject[] mapPrefabs;

    [Header("Round")]
    [SerializeField] private float delayAfterKill = 4f;

    private GameObject currentMapInstance;
    private MapData currentMapData;
    private NetworkVariable<int> networkMapIndex = new NetworkVariable<int>(-1);
    private NetworkVariable<int> roundStartedCount = new NetworkVariable<int>(0);
    private int currentMapIndex = -1;
    private bool roundActive;
    private bool transitioning;
    private bool firstRoundStarted = false;

    private bool subscribed = false;

    public event Action OnSelectionStarted;
    public event Action<int> OnMapLoaded;     
    public event Action OnRoundStarted;       
    public event Action OnRoundEnded;

    public int CurrentMapIndex => currentMapIndex;
    public bool RoundActive => roundActive;
    public MapData CurrentMapData => currentMapData;

    public override void OnNetworkSpawn()
    {
        Debug.Log($"RoundManager.OnNetworkSpawn(): IsServer={IsServer}, networkMapIndex={networkMapIndex.Value}");
        networkMapIndex.OnValueChanged += OnMapIndexChanged;

        // Subscribe to round started immediately
        roundStartedCount.OnValueChanged += OnRoundStartedChanged;
        Debug.Log($"RoundManager.OnNetworkSpawn(): Subscribed to roundStartedCount");

        if (networkMapIndex.Value >= 0)
        {
            Debug.Log($"RoundManager.OnNetworkSpawn(): Map already set, loading locally");
            LoadMapLocal(networkMapIndex.Value);
        }

        // If joining a round already in progress, fire event after a small delay to ensure map is loaded
        if (roundStartedCount.Value > 0 && !IsServer)
        {
            Debug.Log($"RoundManager.OnNetworkSpawn(): Joining round in progress, will invoke OnRoundStarted after delay");
            StartCoroutine(InvokeRoundStartedDelayed());
        }
    }

    private IEnumerator InvokeRoundStartedDelayed()
    {
        yield return new WaitForSeconds(0.5f);
        Debug.Log($"RoundManager: Invoking OnRoundStarted for late-joining client");
        OnRoundStarted?.Invoke();
    }

    public override void OnNetworkDespawn()
    {
        networkMapIndex.OnValueChanged -= OnMapIndexChanged;
        roundStartedCount.OnValueChanged -= OnRoundStartedChanged;
    }

    private void OnRoundStartedChanged(int oldValue, int newValue)
    {
        Debug.Log($"RoundManager.OnRoundStartedChanged(): {oldValue} -> {newValue}. Invoking OnRoundStarted");
        OnRoundStarted?.Invoke();
    }

    private void OnMapIndexChanged(int oldIndex, int newIndex)
    {
        Debug.Log($"RoundManager.OnMapIndexChanged(): {oldIndex} -> {newIndex}");
        if (newIndex >= 0 && newIndex < mapPrefabs.Length)
        {
            LoadMapLocal(newIndex);
        }
    }

    private void Start()
    {
        Debug.Log("RoundManager.Start() called");
        
        if (mapPrefabs == null || mapPrefabs.Length == 0)
        {
            Debug.LogError("RoundManager: mapPrefabs array is empty!");
        }
        else
        {
            Debug.Log($"RoundManager: mapPrefabs has {mapPrefabs.Length} maps");
        }
    }

    private void Update()
    {
        if (firstRoundStarted)
            return;

        if (!IsSpawned)
            return;

        if (!IsServer)
            return;

        firstRoundStarted = true;
        Debug.Log("RoundManager: Server ready, starting first round");
        StartRound();
    }

    public void StartRound()
    {
        if (transitioning) 
        {
            Debug.LogWarning("RoundManager: Already transitioning");
            return;
        }
        
        StartCoroutine(StartRoundRoutine(0f));
    }

    public void EndRound()
    {
        if (!roundActive || transitioning) 
        {
            Debug.LogWarning("RoundManager: Cannot end round");
            return;
        }

        roundActive = false;
        OnRoundEnded?.Invoke();
        StartCoroutine(StartRoundRoutine(delayAfterKill));
    }

    public int GetRandomMapIndex()
    {
        if (mapPrefabs.Length == 0) 
        {
            Debug.LogError("RoundManager: No map prefabs!");
            return -1;
        }

        int newIndex = UnityEngine.Random.Range(0, mapPrefabs.Length);
        
        if (mapPrefabs.Length > 1)
        {
            while (newIndex == currentMapIndex)
                newIndex = UnityEngine.Random.Range(0, mapPrefabs.Length);
        }
        
        return newIndex;
    }

    public void LoadMap(int index)
    {
        if (!IsServer)
            return;

        networkMapIndex.Value = index;
    }

    private void LoadMapLocal(int index)
    {
        Debug.Log($"RoundManager.LoadMapLocal({index}) on {(IsServer ? "SERVER" : "CLIENT")}");

        if (currentMapInstance != null)
        {
            Destroy(currentMapInstance);
            currentMapData = null;
        }

        if (mapPrefabs == null || index < 0 || index >= mapPrefabs.Length)
        {
            Debug.LogError($"Invalid index: {index}");
            return;
        }

        currentMapInstance = Instantiate(mapPrefabs[index], Vector3.zero, Quaternion.identity);
        currentMapData = currentMapInstance.GetComponent<MapData>();
        currentMapIndex = index;

        if (currentMapData == null)
        {
            Debug.LogError($"Map missing MapData!");
            return;
        }

        if (currentMapData.spawnPoints == null || currentMapData.spawnPoints.Length == 0)
        {
            Debug.LogError($"Map has no spawn points!");
            return;
        }

        Debug.Log($"SUCCESS: Map {index} loaded with {currentMapData.spawnPoints.Length} spawn points");
        OnMapLoaded?.Invoke(index);
    }

    public Transform GetSpawnPoint(int playerIndex)
    {
        if (currentMapData == null || currentMapData.spawnPoints == null || currentMapData.spawnPoints.Length == 0)
            return null;
        
        if (playerIndex < 0 || playerIndex >= currentMapData.spawnPoints.Length)
            return null;

        return currentMapData.spawnPoints[playerIndex];
    }

    public void TeleportToSpawn(Transform player, int playerIndex)
    {
        Transform sp = GetSpawnPoint(playerIndex);
        if (player == null || sp == null)
            return;

        var cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        player.SetPositionAndRotation(sp.position + Vector3.up * 0.1f, sp.rotation);

        if (cc != null) cc.enabled = true;
    }

    private IEnumerator StartRoundRoutine(float delay)
    {
        transitioning = true;
        Debug.Log($"RoundManager: Starting round routine ({delay}s delay)");
        
        yield return new WaitForSeconds(delay);

        int mapIndex = GetRandomMapIndex();
        if (mapIndex < 0)
        {
            Debug.LogError("RoundManager: Failed to get map index!");
            transitioning = false;
            yield break;
        }

        LoadMap(mapIndex);
        yield return new WaitForSeconds(1.5f);

        transitioning = false;
        roundActive = true;
        
        // Increment counter to trigger OnRoundStartedChanged on all clients
        roundStartedCount.Value++;
        
        Debug.Log("RoundManager: Round started!");
    }
}
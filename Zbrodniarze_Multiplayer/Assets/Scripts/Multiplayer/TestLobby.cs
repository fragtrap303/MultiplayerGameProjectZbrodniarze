using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Core;
using UnityEngine;
using TMPro;

public class TestLobby : MonoBehaviour
{
    public static TestLobby Instance { get; private set; }

    private Lobby hostLobby;
    private Lobby currentLobby;
    private float heartbeatTimer;
    private string playerName;
    private bool isHost = false;
    private float lobbyRefreshTimer = 0f;
    private const float LOBBY_REFRESH_INTERVAL = 1.5f; // Refresh lobby every 1.5 seconds
    private string lastRelayCode = ""; // Track if relay code changed

    private int playerCount;
    [SerializeField] private GameObject readyIcons;

    public GameObject playerListDisplay;
    public TextMeshProUGUI playerNameDisplay;

    private async void Start()
    {
        if (Instance == null)
        {
            Instance = this;
        }

        // Poczekaj na autoryzację gracza przed kontynuowaniem
        if (TestRelay.Instance != null)
        {
            await TestRelay.Instance.WaitForAuthentication();
        }

        playerName = "Gracz" + Random.Range(1, 1000);
        Debug.Log("Nazwa gracza: " + playerName);
    }

    private void Update()
    {
        // Auto-refresh lobby every few seconds to see updated player list
        if (currentLobby != null)
        {
            lobbyRefreshTimer += Time.deltaTime;
            if (lobbyRefreshTimer >= LOBBY_REFRESH_INTERVAL)
            {
                lobbyRefreshTimer = 0f;
                RefreshLobby();
            }
        }

        // Placeholder funkcje do testowania - zmień w przyszłości na UI
        // C - Create Lobby (Host)
        if (Input.GetKeyDown(KeyCode.C))
        {
            CreateLobby();
        }
        // L - List available lobbies
        if (Input.GetKeyDown(KeyCode.L))
        {
            ListLobbies();
        }
        // J - Join lobby by code (for testing)
        if (Input.GetKeyDown(KeyCode.J))
        {
            JoinLobbyByCode("test");
        }
        // Q - Quick join any available lobby
        if (Input.GetKeyDown(KeyCode.Q))
        {
            QuickJoinLobby();
        }
        // E - Leave current lobby
        if (Input.GetKeyDown(KeyCode.E))
        {
            LeaveLobby();
        }
        // P - Print current players in lobby
        if (Input.GetKeyDown(KeyCode.P))
        {
            PrintPlayers(currentLobby);
        }
        // G - Start game (Host only) - Initiates relay and loads gameplay scene
        if (Input.GetKeyDown(KeyCode.G))
        {
            if (isHost && currentLobby != null)
            {
                LobbyRelayManager.Instance.HostStartGame(currentLobby);
            }
            else if (!isHost && currentLobby != null)
            {
                Debug.LogWarning("Czekaj aż host zaplanuje grę!");
            }
            else
            {
                Debug.LogWarning("Musisz być w lobby!");
            }
        }

        HandleLobbyHeartbeat();
    }

    private async Task RefreshLobby()
    {
        if (currentLobby == null) return;

        try
        {
            currentLobby = await LobbyService.Instance.GetLobbyAsync(currentLobby.Id);

            // Update the UI with the refreshed player list
            UpdatePlayerListDisplay();

            // Sprawdź czy kod relay się pojawił w danych lobby (client detection)
            if (!isHost && currentLobby.Data.ContainsKey("RelayJoinCode"))
            {
                string relayCode = currentLobby.Data["RelayJoinCode"].Value;

                // Test czy kod relay się zmienił i nie jest pusty
                if (!string.IsNullOrEmpty(relayCode) && relayCode != lastRelayCode)
                {
                    lastRelayCode = relayCode;
                    Debug.Log($"Client detected relay code: {relayCode}. Joining game...");

                    // Klient dołącza do gry z kodem relay
                    LobbyRelayManager.Instance.ClientJoinGame(relayCode);
                }
            }
        }
        catch (LobbyServiceException e)
        {
            Debug.LogError("Błąd przy odświeżeniu lobby: " + e);
        }
    }

    private void UpdatePlayerListDisplay()
    {
        if (currentLobby == null) return;

        try
        {
            // Clear existing player list UI
            if (playerListDisplay != null)
            {
                foreach (Transform child in playerListDisplay.transform)
                {
                    Destroy(child.gameObject);
                }
            }

            // Safely access NumberOfRounds with null checking
            string numRounds = "N/A";
            if (currentLobby.Data != null && currentLobby.Data.ContainsKey("NumberOfRounds") && currentLobby.Data["NumberOfRounds"] != null)
            {
                numRounds = currentLobby.Data["NumberOfRounds"].Value;
            }

            Debug.Log("Gracze w lobby: " + currentLobby.Name + " (ID: " + currentLobby.Id + ") (Liczba rund: " + numRounds + ")");

            if (currentLobby.Players != null)
            {
                foreach (Player player in currentLobby.Players)
                {
                    try
                    {
                        string playerName = "Unknown";
                        if (player.Data != null && player.Data.ContainsKey("PlayerName") && player.Data["PlayerName"] != null)
                        {
                            playerName = player.Data["PlayerName"].Value;
                        }

                        Debug.Log("Gracz: " + playerName + " (ID: " + player.Id + ")");

                        if (playerListDisplay != null && playerNameDisplay != null)
                        {
                            var newPlayer = Instantiate(playerNameDisplay, playerListDisplay.transform);
                            newPlayer.text = playerName;
                        }
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning("Error processing player: " + e.Message);
                    }
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("Error updating player list display: " + e.Message);
        }
    }

    private async Task HandleLobbyHeartbeat()
    {
        if (hostLobby != null)
        {
            heartbeatTimer += Time.deltaTime;
            if (heartbeatTimer >= 15f)
            {
                heartbeatTimer = 0f;
                try
                {
                    await LobbyService.Instance.SendHeartbeatPingAsync(hostLobby.Id);
                }
                catch (LobbyServiceException e)
                {
                    Debug.LogError("Błąd przy heartbeat: " + e);
                }
            }
        }
    }

    private async void CreateLobby()
    {
        try
        {
            // Leave the previous lobby if you're already in one
            if (currentLobby != null)
            {
                await LeaveLobby();
            }

            string LobbyName = "TestLobby";
            int MaxPlayers = 2;
            playerCount = 0;
            readyIcons.SetActive(false);
            CreateLobbyOptions createLobbyOptions = new CreateLobbyOptions
            {
                IsPrivate = false,
                Player = GetPlayer(),
                Data = new Dictionary<string, DataObject>
                {
                    { "NumberOfRounds", new DataObject(DataObject.VisibilityOptions.Public, "5", DataObject.IndexOptions.S1) },
                    { "RelayJoinCode", new DataObject(DataObject.VisibilityOptions.Public, "", DataObject.IndexOptions.S2) }
                }
            };

            Lobby lobby = await LobbyService.Instance.CreateLobbyAsync(LobbyName, MaxPlayers, createLobbyOptions);

            hostLobby = lobby;
            currentLobby = lobby;
            isHost = true;

            Debug.Log("Stworzyłem lobby: " + lobby.Name);
            PrintPlayers(currentLobby);
            SwitchToLobbyWindow();
        }
        catch (LobbyServiceException e)
        {
            Debug.LogError("Błąd przy tworzeniu lobby: " + e);
        }
    }

    // Public method for UI button to call with window switching
    public async void CreateLobbyFromUI()
    {
        CreateLobby();
        // Wait for lobby creation to complete, then switch windows
        await System.Threading.Tasks.Task.Delay(500); // Small delay to ensure lobby is created

        if (currentLobby != null)
        {
            SwitchToLobbyWindow();
        }
    }

    private void SwitchToLobbyWindow()
    {
        ServerSearcher serverSearcher = FindFirstObjectByType<ServerSearcher>();
        if (serverSearcher != null)
        {
            if (serverSearcher.serverListWindow != null)
                serverSearcher.serverListWindow.SetActive(false);

            if (serverSearcher.lobbyWindow != null)
                serverSearcher.lobbyWindow.SetActive(true);

            Debug.Log("[CreateLobby] Switched to lobby window");
        }
        else
        {
            Debug.LogError("[CreateLobby] ServerSearcher not found in scene!");
        }
    }

    private async void ListLobbies()
    {
        try
        {
            QueryLobbiesOptions queryLobbiesOptions = new QueryLobbiesOptions
            {
                Count = 25,
                Filters = new List<QueryFilter>
                {
                    new QueryFilter(QueryFilter.FieldOptions.AvailableSlots, "0", QueryFilter.OpOptions.GT)
                },
                Order = new List<QueryOrder>
                {
                    new QueryOrder(false, QueryOrder.FieldOptions.Created)
                }
            };
            QueryResponse queryResponse = await LobbyService.Instance.QueryLobbiesAsync(queryLobbiesOptions);

            Debug.Log("Lobbies found: " + queryResponse.Results.Count);
            foreach (Lobby lobby in queryResponse.Results)
            {
                Debug.Log("Lobby: " + lobby.Name + " (Liczba rund: " + lobby.Data["NumberOfRounds"].Value + ")");
            }
        }
        catch (LobbyServiceException e)
        {
            Debug.LogError("Błąd przy liście lobby: " + e);
        }
    }

    public async Task JoinLobbyByCode(string lobbyCode)
    {
        try
        {
            JoinLobbyByCodeOptions joinOptions = new JoinLobbyByCodeOptions
            {
                Player = GetPlayer()
            };

            Lobby joinedLobby = await Lobbies.Instance.JoinLobbyByCodeAsync(lobbyCode, joinOptions);
            currentLobby = joinedLobby;
            isHost = false;

            Debug.Log("Dołączyłem do lobby: " + lobbyCode);
            PrintPlayers(currentLobby);
            UpdatePlayerListDisplay();
        }
        catch (LobbyServiceException e)
        {
            Debug.LogError("Błąd przy dołączaniu do lobby: " + e);
        }
    }

    private async void QuickJoinLobby()
    {
        try
        {
            QuickJoinLobbyOptions quickJoinLobbyOptions = new QuickJoinLobbyOptions
            {
                Player = GetPlayer()
            };
            Lobby joinedLobby = await Lobbies.Instance.QuickJoinLobbyAsync(quickJoinLobbyOptions);
            currentLobby = joinedLobby;
            isHost = false;

            Debug.Log("Dołączyłem do lobby " + joinedLobby.Name);

            PrintPlayers(joinedLobby);
            UpdatePlayerListDisplay();
        }
        catch (LobbyServiceException e)
        {
            Debug.LogError("Błąd przy szybkim dołączaniu do lobby: " + e);
        }
    }

    private async Task LeaveLobby()
    {
        try
        {
            if (currentLobby != null)
            {
                await LobbyService.Instance.RemovePlayerAsync(currentLobby.Id, AuthenticationService.Instance.PlayerId);
                Debug.Log("Opuszczono lobby: " + currentLobby.Name);
                currentLobby = null;
                hostLobby = null;
                isHost = false;
            }
            else
            {
                Debug.LogWarning("Nie jesteś w żadnym lobby.");
            }
        }
        catch (LobbyServiceException e)
        {
            Debug.LogError("Błąd przy opuszczaniu lobby: " + e);
        }
    }

    private Player GetPlayer()
    {
        return new Player
        {
            Data = new Dictionary<string, PlayerDataObject>
            {
                // Use Public visibility so all players can see each other's names
                { "PlayerName", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Public, playerName) }
            }
        };
    }

    private void PrintPlayers(Lobby lobby)
    {
        if (lobby == null) return;

        try
        {
            // Safely access NumberOfRounds with null checking
            string numRounds = "N/A";
            if (lobby.Data != null && lobby.Data.ContainsKey("NumberOfRounds") && lobby.Data["NumberOfRounds"] != null)
            {
                numRounds = lobby.Data["NumberOfRounds"].Value;
                playerCount += 1;
                Debug.Log(playerCount);
                if(playerCount == 1)
                {
                    var newPlayer = Instantiate(playerNameDisplay, playerListDisplay.transform);
                    newPlayer.text = player.Data["PlayerName"].Value.ToString();
                }
                if(playerCount == 2)
                {
                    playerNameDisplay.text = player.Data["PlayerName"].Value.ToString();
                    readyIcons.SetActive(true);
                }
            }

            Debug.Log("Gracze w lobby: " + lobby.Name + " (ID: " + lobby.Id + ") (Liczba rund: " + numRounds + ")");

            if (lobby.Players != null)
            {
                foreach (Player player in lobby.Players)
                {
                    try
                    {
                        string playerName = "Unknown";
                        if (player.Data != null && player.Data.ContainsKey("PlayerName") && player.Data["PlayerName"] != null)
                        {
                            playerName = player.Data["PlayerName"].Value;
                        }

                        Debug.Log("Gracz: " + playerName + " (ID: " + player.Id + ")");
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning("Error processing player: " + e.Message);
                    }
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("Error printing players: " + e.Message);
        }
    }

    // Wezwnae przez hosta po utworzeniu relay, aby zaktualizować lobby z kodem dołączenia
    public async Task UpdateLobbyWithRelayCode(string relayCode)
    {
        if (!isHost || currentLobby == null)
        {
            Debug.LogError("Tylko host może aktualizować lobby!");
            return;
        }

        try
        {
            UpdateLobbyOptions updateOptions = new UpdateLobbyOptions
            {
                Data = new Dictionary<string, DataObject>
                {
                    { "RelayJoinCode", new DataObject(DataObject.VisibilityOptions.Public, relayCode, DataObject.IndexOptions.S2) }  // S2
                }
            };

            currentLobby = await LobbyService.Instance.UpdateLobbyAsync(currentLobby.Id, updateOptions);
            Debug.Log($"Lobby updated with relay code: {relayCode}");
        }
        catch (LobbyServiceException e)
        {
            Debug.LogError("Błąd przy aktualizacji lobby: " + e);
        }
    }

    public async Task<List<Lobby>> GetLobbiesList()
    {
        try
        {
            QueryLobbiesOptions queryLobbiesOptions = new QueryLobbiesOptions
            {
                Count = 25,
                Filters = new List<QueryFilter>
                {
                    new QueryFilter(QueryFilter.FieldOptions.AvailableSlots, "0", QueryFilter.OpOptions.GT)
                },
                Order = new List<QueryOrder>
                {
                    new QueryOrder(false, QueryOrder.FieldOptions.Created)
                }
            };

            QueryResponse queryResponse = await LobbyService.Instance.QueryLobbiesAsync(queryLobbiesOptions);

            Debug.Log("Lobbies found: " + queryResponse.Results.Count);

            foreach (Lobby lobby in queryResponse.Results)
            {
                Debug.Log($"Lobby: {lobby.Name}, ID: {lobby.Id}, Code: {lobby.LobbyCode}");
            }

            return queryResponse.Results;
        }
        catch (LobbyServiceException e)
        {
            Debug.LogError("Błąd przy liście lobby: " + e);
            return new List<Lobby>();
        }
    }

    public async Task JoinLobbyById(string lobbyId)
    {
        try
        {
            Debug.Log("Attempting to join lobby by ID: " + lobbyId);

            // Create join options with player data
            JoinLobbyByIdOptions joinOptions = new JoinLobbyByIdOptions
            {
                Player = GetPlayer()
            };

            // Actually join the lobby with player data
            Lobby joinedLobby = await LobbyService.Instance.JoinLobbyByIdAsync(lobbyId, joinOptions);

            if (joinedLobby == null)
            {
                Debug.LogError("Error: JoinLobbyByIdAsync returned null!");
                return;
            }

            currentLobby = joinedLobby;
            isHost = false;

            Debug.Log("Dołączyłem do lobby: " + joinedLobby.Name);
            PrintPlayers(currentLobby);

            // Immediately update the player list display
            UpdatePlayerListDisplay();
        }
        catch (LobbyServiceException e)
        {
            Debug.LogError("Błąd przy dołączaniu do lobby: " + e);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Unexpected error in JoinLobbyById: " + e);
        }
    }

    // Public accessors for LobbyRelayManager
    public Lobby GetCurrentLobby() => currentLobby;
    public bool IsHost() => isHost;
    public string GetPlayerName() => playerName;

    public void JoinGameUI()
    {
        if (isHost && currentLobby != null)
        {
            LobbyRelayManager.Instance.HostStartGame(currentLobby);
        }
        else if (!isHost && currentLobby != null)
        {
            Debug.LogWarning("Czekaj aż host zaplanuje grę!");
        }
        else
        {
            Debug.LogWarning("Musisz być w lobby!");
        }
    }
}

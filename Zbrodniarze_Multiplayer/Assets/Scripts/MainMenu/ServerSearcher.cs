using UnityEngine;
using TMPro;
using UnityEngine.UI;
using Unity.Services.Core;
using Unity.Services.Lobbies.Models;
using System.Collections.Generic;

public class ServerSearcher : MonoBehaviour
{
    public GameObject serverButton;
    public Transform serverListContainer; // Assign the parent container in Inspector
    
    private List<Lobby> currentLobbies = new List<Lobby>();

    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Space))
        {
            RefreshServerDisplay();
        }
    }

    private async void Start()
    {
        try
        {
            // Initialize Unity Services if not already done
            if (!UnityServices.State.Equals(ServicesInitializationState.Initialized))
            {
                await UnityServices.InitializeAsync();
                Debug.Log("UnityServices initialized successfully");
            }

            // Wait for player authentication (TestRelay handles this)
            if (TestRelay.Instance != null)
            {
                await TestRelay.Instance.WaitForAuthentication();
                Debug.Log("Player authenticated, now querying lobbies...");
                
                // Now safely call RefreshServerDisplay to load lobbies
                RefreshServerDisplay();
            }
            else
            {
                Debug.LogWarning("TestRelay.Instance is null. Make sure TestRelay is initialized first.");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("Failed to initialize: " + e);
        }
    }

    private async void RefreshServerDisplay()
    {
        try
        {
            if (TestLobby.Instance != null)
            {
                // Get the list of lobbies from TestLobby
                currentLobbies = await TestLobby.Instance.GetLobbiesList();

                // Clear existing lobby buttons
                if (serverListContainer != null)
                {
                    foreach (Transform child in serverListContainer)
                    {
                        Destroy(child.gameObject);
                    }
                }

                Debug.Log($"Creating UI for {currentLobbies.Count} lobbies");

                // Create a button for each lobby
                foreach (Lobby lobby in currentLobbies)
                {
                    GameObject newButton = Instantiate(serverButton, serverListContainer);
                    
                    // Set the server name
                    TextMeshProUGUI serverNameDisplay = newButton.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (serverNameDisplay != null)
                    {
                        serverNameDisplay.text = lobby.Name;
                    }

                    // Set password icon visibility (check if lobby is private)
                    Image passwordIcon = newButton.transform.Find("Button/StatusIcon")?.GetComponent<Image>();
                    if (passwordIcon != null)
                    {
                        passwordIcon.color = lobby.IsPrivate ? 
                            new Color32(255, 255, 255, 100) : 
                            new Color32(255, 255, 255, 0);
                    }

                    // Set progress/player count icon
                    Image progressIcon = newButton.transform.Find("Button/PasswordIcon")?.GetComponent<Image>();
                    if (progressIcon != null)
                    {
                        bool isInProgress = lobby.AvailableSlots <= 0;
                        progressIcon.color = isInProgress ? 
                            new Color32(255, 255, 255, 100) : 
                            new Color32(255, 255, 255, 0);
                    }

                    // Add click listener to join lobby
                    Button button = newButton.GetComponent<Button>();
                    if (button != null)
                    {
                        string lobbyCode = lobby.LobbyCode;
                        button.onClick.AddListener(() => JoinLobby(lobbyCode));
                    }

                    Debug.Log($"Created button for lobby: {lobby.Name} (Players: {lobby.Players.Count}/{lobby.MaxPlayers})");
                }
            }
            else
            {
                Debug.LogWarning("TestLobby.Instance is null");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("Error refreshing server display: " + e);
        }
    }

    private async void JoinLobby(string lobbyCode)
    {
        Debug.Log($"Attempting to join lobby with code: {lobbyCode}");
        // You can implement the join logic here
        // TestLobby.Instance.JoinLobbyByCode(lobbyCode);
    }
}

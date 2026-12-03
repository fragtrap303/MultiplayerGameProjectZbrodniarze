using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Unity.Services.Core;
using Unity.Services.Lobbies.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

public class ServerSearcher : MonoBehaviour
{
    public GameObject serverButton;
    public Transform serverListContainer;
    
    [Header("UI Windows")]
    public GameObject serverListWindow;
    public GameObject lobbyWindow;
    
    private List<Lobby> currentLobbies = new List<Lobby>();
    private bool isJoining = false;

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
            if (!UnityServices.State.Equals(ServicesInitializationState.Initialized))
            {
                await UnityServices.InitializeAsync();
                Debug.Log("UnityServices initialized successfully");
            }

            if (TestRelay.Instance != null)
            {
                await TestRelay.Instance.WaitForAuthentication();
                Debug.Log("Player authenticated, now querying lobbies...");
                
                RefreshServerDisplay();
                
                if (serverListWindow != null)
                    serverListWindow.SetActive(true);
                if (lobbyWindow != null)
                    lobbyWindow.SetActive(false);
            }
            else
            {
                Debug.LogWarning("TestRelay.Instance is null");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("Failed to initialize: " + e);
        }
    }

    public async void RefreshServerDisplay()
    {
        try
        {
            if (TestLobby.Instance != null)
            {
                currentLobbies = await TestLobby.Instance.GetLobbiesList();

                if (serverListContainer != null)
                {
                    foreach (Transform child in serverListContainer)
                    {
                        Destroy(child.gameObject);
                    }
                }

                Debug.Log($"Creating UI for {currentLobbies.Count} lobbies");

                int buttonIndex = 0;
                foreach (Lobby lobby in currentLobbies)
                {
                    GameObject newButton = Instantiate(serverButton, serverListContainer);
                    newButton.name = $"LobbyButton_{buttonIndex}";
                    newButton.SetActive(true);

                    Button button = newButton.GetComponent<Button>();

                    if (button == null)
                    {
                        button = newButton.GetComponentInChildren<Button>();
                    }

                    if (button != null)
                    {
                        // Use Lobby ID instead of Code
                        string lobbyId = lobby.Id;
                        string lobbyName = lobby.Name ?? "Unnamed Lobby";

                        button.onClick.AddListener(() =>
                        {
                            if (!isJoining)
                            {
                                OnLobbyButtonClicked(lobbyId, lobbyName);
                            }
                        });

                        AddEventTrigger(button.gameObject, lobbyId, lobbyName);

                        Debug.Log($"[Setup] Lobby: {lobbyName}, ID: {lobbyId}");
                    }

                    buttonIndex++;
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("Error refreshing server display: " + e);
        }
    }

    private async void JoinLobby(string lobbyId, string lobbyName)
    {
        if (isJoining) return;

        try
        {
            isJoining = true;
            Debug.Log($"[JoinLobby] Joining lobby: {lobbyName} with ID: {lobbyId}");

            if (string.IsNullOrEmpty(lobbyId))
            {
                Debug.LogError("[JoinLobby] Error: lobbyId is null or empty!");
                return;
            }

            if (TestLobby.Instance == null)
            {
                Debug.LogError("[JoinLobby] TestLobby.Instance is null!");
                return;
            }

            Debug.Log("[JoinLobby] Calling TestLobby.JoinLobbyById...");
            await TestLobby.Instance.JoinLobbyById(lobbyId);

            Debug.Log($"[JoinLobby] ✓ Successfully joined lobby: {lobbyName}");

            // Check windows exist before trying to change them
            if (serverListWindow == null)
            {
                Debug.LogError("[JoinLobby] serverListWindow is not assigned in Inspector!");
            }
            else
            {
                serverListWindow.SetActive(false);
                Debug.Log("[JoinLobby] Closed server list window");
            }

            if (lobbyWindow == null)
            {
                Debug.LogError("[JoinLobby] lobbyWindow is not assigned in Inspector!");
            }
            else
            {
                lobbyWindow.SetActive(true);
                Debug.Log("[JoinLobby] Opened lobby window");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[JoinLobby] Exception: {e.GetType().Name}: {e.Message}");
            Debug.LogError($"[JoinLobby] Stack trace: {e.StackTrace}");
            isJoining = false;
        }
    }

    private void AddEventTrigger(GameObject buttonGO, string lobbyCode, string lobbyName)
    {
        EventTrigger trigger = buttonGO.GetComponent<EventTrigger>();
        if (trigger == null)
        {
            trigger = buttonGO.AddComponent<EventTrigger>();
        }

        EventTrigger.Entry entry = new EventTrigger.Entry();
        entry.eventID = EventTriggerType.PointerClick;
        entry.callback.AddListener((data) => 
        {
            if (!isJoining)
            {
                OnLobbyButtonClicked(lobbyCode, lobbyName);
            }
        });
        trigger.triggers.Add(entry);
    }

    private void OnLobbyButtonClicked(string lobbyCode, string lobbyName)
    {
        Debug.Log($"[Click] Attempting to join: {lobbyName}");
        JoinLobby(lobbyCode, lobbyName);
    }

    //private async void JoinLobby(string lobbyCode, string lobbyName)
    //{
    //    if (isJoining) return;
        
    //    try
    //    {
    //        isJoining = true;
    //        Debug.Log($"[JoinLobby] Joining lobby: {lobbyName} with code: {lobbyCode}");
            
    //        if (string.IsNullOrEmpty(lobbyCode))
    //        {
    //            Debug.LogError("[JoinLobby] Error: lobbyCode is null or empty!");
    //            return;
    //        }
            
    //        if (TestLobby.Instance != null)
    //        {
    //            await TestLobby.Instance.JoinLobbyByCode(lobbyCode);
                
    //            Debug.Log($"[JoinLobby] ✓ Successfully joined lobby: {lobbyName}");
                
    //            if (serverListWindow != null)
    //                serverListWindow.SetActive(false);
                
    //            if (lobbyWindow != null)
    //                lobbyWindow.SetActive(true);
    //        }
    //        else
    //        {
    //            Debug.LogError("[JoinLobby] TestLobby.Instance is null!");
    //        }
    //    }
    //    catch (Unity.Services.Lobbies.LobbyServiceException e) when (e.Message.Contains("player is already a member"))
    //    {
    //        Debug.LogWarning($"[JoinLobby] You are already in this lobby!");
            
    //        if (serverListWindow != null)
    //            serverListWindow.SetActive(false);
    //        if (lobbyWindow != null)
    //            lobbyWindow.SetActive(true);
    //    }
    //    catch (Unity.Services.Lobbies.LobbyServiceException e) when (e.Message.Contains("request_rate_limited"))
    //    {
    //        Debug.LogWarning($"[JoinLobby] API rate limited. Please wait a moment and try again.");
    //    }
    //    catch (System.Exception e)
    //    {
    //        Debug.LogError($"[JoinLobby] Error: {e.Message}");
    //    }
    //    finally
    //    {
    //        isJoining = false;
    //    }
    //}
}

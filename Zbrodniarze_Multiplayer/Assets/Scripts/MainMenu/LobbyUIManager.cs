using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LobbyUIManager : MonoBehaviour
{
    [SerializeField] private Button readyButton;
    [SerializeField] private Button startGameButton;
    [SerializeField] private Button closeLobbyButton;
    [SerializeField] private TextMeshProUGUI readyButtonText;

    private bool isPlayerReady = false;
    private float readyButtonCooldown = 0f;
    private const float READY_BUTTON_COOLDOWN = 3f; // Prevent spam - wait 3 seconds between presses

    private void Start()
    {
        if (readyButton != null)
        {
            readyButton.onClick.AddListener(OnReadyButtonClicked);
            Debug.Log("[LobbyUIManager] Ready button listener added");
        }
        else
        {
            Debug.LogError("[LobbyUIManager] Ready button is not assigned in Inspector!");
        }

        if (startGameButton != null)
        {
            startGameButton.onClick.AddListener(OnStartGameButtonClicked);
            Debug.Log("[LobbyUIManager] Start game button listener added");
        }
        else
        {
            Debug.LogError("[LobbyUIManager] Start game button is not assigned in Inspector!");
        }

        if (closeLobbyButton != null)
        {
            closeLobbyButton.onClick.AddListener(OnCloseLobbyButtonClicked);
            Debug.Log("[LobbyUIManager] Close lobby button listener added");
        }
    }

    private void Update()
    {
        // Manage ready button cooldown
        if (readyButtonCooldown > 0)
        {
            readyButtonCooldown -= Time.deltaTime;

            // Disable button during cooldown and show remaining time
            if (readyButton != null)
            {
                readyButton.interactable = false;
                if (readyButtonText != null)
                {
                    readyButtonText.text = $"WAIT {readyButtonCooldown:F1}s";
                }
            }
        }
        else
        {
            // Re-enable button after cooldown
            if (readyButton != null)
            {
                readyButton.interactable = true;
                if (readyButtonText != null)
                {
                    readyButtonText.text = isPlayerReady ? "READY " : "NOT READY ";
                }
            }
        }
    }

    private void OnReadyButtonClicked()
    {
        Debug.Log("[LobbyUIManager] Ready button pressed!");

        // Prevent spam clicking
        if (readyButtonCooldown > 0)
        {
            Debug.LogWarning($"[LobbyUIManager] Ready button on cooldown! {readyButtonCooldown:F1}s remaining");
            return;
        }

        // Start cooldown
        readyButtonCooldown = READY_BUTTON_COOLDOWN;
        readyButton.interactable = false;

        if (TestLobby.Instance != null)
        {
            Debug.Log("[LobbyUIManager] Calling TestLobby.SetPlayerReady()");
            TestLobby.Instance.SetPlayerReady();
            isPlayerReady = !isPlayerReady;

            Debug.Log($"[LobbyUIManager] Local ready state toggled to: {isPlayerReady}");
        }
        else
        {
            Debug.LogError("[LobbyUIManager] TestLobby.Instance is null!");
        }
    }

    private void OnStartGameButtonClicked()
    {
        Debug.Log("[LobbyUIManager] Start game button pressed!");

        if (TestLobby.Instance != null)
        {
            TestLobby.Instance.JoinGameUI();
        }
        else
        {
            Debug.LogError("[LobbyUIManager] TestLobby.Instance is null!");
        }
    }

    private void OnCloseLobbyButtonClicked()
    {
        Debug.Log("[LobbyUIManager] Close lobby button pressed!");

        if (TestLobby.Instance != null)
        {
            TestLobby.Instance.OnLobbyWindowClosed();
        }
        else
        {
            Debug.LogError("[LobbyUIManager] TestLobby.Instance is null!");
        }
    }
}
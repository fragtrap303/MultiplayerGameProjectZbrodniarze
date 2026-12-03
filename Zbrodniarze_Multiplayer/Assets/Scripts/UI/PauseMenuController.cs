using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenuController : MonoBehaviour
{
    [SerializeField] private GameObject pauseMenuUI;
    [SerializeField] private TestRelay relayManager;
    
    private bool isPauseMenuActive = false;

    private void Awake()
    {
        if (relayManager == null)
        {
            relayManager = FindFirstObjectByType<TestRelay>();
            if (relayManager == null)
            {
                Debug.LogError("TestRelay instance not found in the scene.");
            }
        }
    }
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePauseMenu();
        }
    }

    public void TogglePauseMenu()
    {
        isPauseMenuActive = !isPauseMenuActive;
        pauseMenuUI.SetActive(isPauseMenuActive);
        
        if (isPauseMenuActive)
        {
            UnlockCursor();
        }
        else
        {
            LockCursor();
        }
    }

    public void ContinueGame()
    {
        isPauseMenuActive = false;
        pauseMenuUI.SetActive(false);
        UnlockCursor();
    }

    public void ExitToMainMenu()
    {
        UnlockCursor();
        
        // Close relay connection if RelayManager exists
        if (relayManager != null)
        {
            relayManager.CloseConnection();
        }

        // Load MainMenu scene
        SceneManager.LoadScene("MainMenu");
    }

    private void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}

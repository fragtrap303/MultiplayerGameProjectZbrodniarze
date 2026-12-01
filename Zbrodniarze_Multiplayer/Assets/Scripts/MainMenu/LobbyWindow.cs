using UnityEngine;

public class LobbyWindow : MonoBehaviour
{
    public GameObject serverListWindow;
    public GameObject lobbyWindow;

    public void CloseWindow()
    {
        serverListWindow.SetActive(false);
    }

    public void CloseLobby()
    {
        lobbyWindow.SetActive(false);
    }
}

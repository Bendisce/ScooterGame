using UnityEngine;
using ScooterGame.Net;

public class AutoShowLobby : MonoBehaviour
{
    void Start()
    {
    #if UNITY_2023_1_OR_NEWER
        var lobby = FindFirstObjectByType<LobbyUIController>();
    #else
        var lobby = FindObjectOfType<LobbyUIController>();
    #endif
        if (lobby != null)
        {
            lobby.ShowLobby();
        }
        else
        {
            Debug.LogWarning("AutoShowLobby: LobbyUIController not found.");
        }
        Destroy(this);
    }
}

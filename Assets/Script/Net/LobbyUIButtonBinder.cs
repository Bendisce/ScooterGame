using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ScooterGame.Net;

public class LobbyUIButtonBinder : MonoBehaviour
{
    void Start()
    {
    #if UNITY_2023_1_OR_NEWER
        var lobby = FindFirstObjectByType<LobbyUIController>();
    #else
        var lobby = FindObjectOfType<LobbyUIController>();
    #endif
        if (lobby == null) return;

        Button host = FindButton("HostButton");
        Button join = FindButton("JoinButton");
        Button start = FindButton("StartGameButton");
        Button back = FindButton("BackButton");

        if (host) host.onClick.AddListener(lobby.OnClickHost);
        if (join) join.onClick.AddListener(lobby.OnClickJoin);
        if (start)
        {
            lobby.ShowLobby(); // ensure bound
            start.onClick.AddListener(lobby.OnClickStartGame);
            start.gameObject.SetActive(false);
        }
        if (back) back.onClick.AddListener(lobby.HideLobby);

        TMP_InputField room = FindInput("RoomInput");
        if (room != null && string.IsNullOrWhiteSpace(room.text)) room.text = "scootergame";
    }

    private Button FindButton(string name)
    {
        var t = GameObject.Find(name);
        if (!t) return null;
        return t.GetComponent<Button>();
    }

    private TMP_InputField FindInput(string name)
    {
        var t = GameObject.Find(name);
        if (!t) return null;
        return t.GetComponent<TMP_InputField>();
    }
}

using UnityEngine;

public class AutoOpenLobby : MonoBehaviour
{
    void Start()
    {
#if UNITY_2023_1_OR_NEWER
        var mm = FindFirstObjectByType<MainMenuController>();
#else
        var mm = FindObjectOfType<MainMenuController>();
#endif
        if (mm != null)
        {
            mm.OpenOnlineLobby();
        }
        else
        {
            Debug.LogWarning("AutoOpenLobby: MainMenuController not found.");
        }
        Destroy(this);
    }
}

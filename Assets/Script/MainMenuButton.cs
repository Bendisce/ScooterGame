using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Her bir menü butonunu ilgili MainMenuController eylemine bağlar.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public sealed class MainMenuButton : MonoBehaviour
{
    public enum MenuButtonAction
    {
        PlayOnline,
        Practice,
        Garage,
        Store,
        Settings,
        Leaderboard,
        Quit
    }

    [SerializeField] private MenuButtonAction action = MenuButtonAction.PlayOnline;
    [SerializeField] private MainMenuController menu;
    [SerializeField] private bool logClick;

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();

        if (menu == null)
        {
            menu = GetComponentInParent<MainMenuController>();
        }

        if (menu == null)
        {
            Debug.LogWarning($"MainMenuButton: '{name}' için MainMenuController bulunamadı.", this);
        }
        else
        {
            Debug.Log($"MainMenuButton Awake -> {name}, menu={menu.name}");
        }
    }

    private void OnEnable()
    {
        Debug.Log($"MainMenuButton OnEnable -> {name}");
        if (button != null)
        {
            button.onClick.AddListener(HandleClick);
            button.onClick.AddListener(PlayClickSound);
        }
    }

    private void OnDisable()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(HandleClick);
            button.onClick.RemoveListener(PlayClickSound);
        }
    }

    private void PlayClickSound()
    {
        if (ScooterGame.Systems.AudioManager.Instance != null)
        {
            ScooterGame.Systems.AudioManager.Instance.PlaySFX("Audio/SFX/ui_click", 1.0f);
        }
    }

    private void HandleClick()
    {
        Debug.Log($"MainMenuButton HandleClick -> {name}");
        if (menu == null)
        {
            return;
        }

        if (logClick)
        {
            Debug.Log($"MainMenuButton: '{name}' clicked -> {action}");
        }

        switch (action)
        {
            case MenuButtonAction.PlayOnline:
                menu.OpenOnlineLobby();
                break;
            case MenuButtonAction.Practice:
                menu.StartPracticeRun();
                break;
            case MenuButtonAction.Garage:
                menu.OpenGarage();
                break;
            case MenuButtonAction.Store:
                menu.OpenStore();
                break;
            case MenuButtonAction.Settings:
                menu.OpenSettings();
                break;
            case MenuButtonAction.Leaderboard:
                menu.OpenLeaderboard();
                break;
            case MenuButtonAction.Quit:
                menu.QuitGame();
                break;
        }
    }
}

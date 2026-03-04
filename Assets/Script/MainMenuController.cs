using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Basit ana menü mantığını yönetir: butonların sahne yüklemesi ve bildirim göstermesi.
/// </summary>
public sealed class MainMenuController : MonoBehaviour
{
    [Header("Sahne")]
    [SerializeField] private string gameplaySceneName = "Scootergame"; // Varsayılan sahne adı (Build Settings'teki ile aynı olmalı)
    [SerializeField] private string lobbySceneName = "OnlineLobby"; // Çevrimiçi lobi için ayrı sahne

    [Header("Bildirim")]
    [SerializeField] private GameObject notificationPanel;
    [SerializeField] private TMP_Text notificationLabel;
    [SerializeField] private float notificationDuration = 1.75f;

    [Header("UI References")]
    [SerializeField] private GameObject menuContainer; // Assign the root object of the menu buttons
    [SerializeField] private GameObject storePanel;

    private void Awake()
    {
        if (menuContainer == null)
        {
            // Try to find a child named "ButtonPanel" or similar, or just use this gameObject if it's the panel
            Transform btnPanel = transform.Find("ButtonPanel");
            if (btnPanel != null) menuContainer = btnPanel.gameObject;
        }

        NormalizeGameplaySceneName();
        HideNotification(true);
        CleanupLegacyLobbyPanel();
        
        EnsureAudioManager();
        EnsureStoreUI();
    }

    private void EnsureStoreUI()
    {
        // 1. If already assigned via Inspector, we are good.
        if (storePanel != null) return;

        // 2. Try to find by component in children (including inactive)
        // This is robust because it finds the panel even if renamed, as long as it has the controller.
        var storeController = GetComponentInChildren<ScooterGame.UI.StoreUIController>(true);
        if (storeController != null)
        {
            storePanel = storeController.gameObject;
            Debug.Log($"[MainMenuController] Found StorePanel via GetComponentInChildren: {storePanel.name}");
            return;
        }

        // 3. Check inside menuContainer if not found yet (in case hierarchy is separated)
        if (menuContainer != null)
        {
             var sc = menuContainer.GetComponentInChildren<ScooterGame.UI.StoreUIController>(true);
             if (sc != null) 
             {
                storePanel = sc.gameObject;
                Debug.Log($"[MainMenuController] Found StorePanel in menuContainer: {storePanel.name}");
                return;
             }
        }

        // 4. Fallback: Look for name "StorePanel" in children
        Transform found = transform.Find("StorePanel");
        if (found == null && menuContainer != null)
        {
            found = menuContainer.transform.Find("StorePanel");
        }

        if (found != null)
        {
            storePanel = found.gameObject;
            Debug.Log($"[MainMenuController] Found StorePanel by name: {storePanel.name}");
        }

        // 5. Fallback: Look globally (including inactive)
        if (storePanel == null)
        {
            var sc = FindFirstObjectByType<ScooterGame.UI.StoreUIController>(FindObjectsInactive.Include);
            if (sc != null)
            {
                storePanel = sc.gameObject;
                Debug.Log($"[MainMenuController] Found StorePanel globally: {storePanel.name}");
            }
        }
        
        // 6. If still not found, ensure StoreUiBuilder is present to create it
        if (storePanel == null)
        {
            if (GetComponent<ScooterGame.UI.StoreUiBuilder>() == null)
            {
                Debug.Log("[MainMenuController] StorePanel not found, adding StoreUiBuilder to generate it.");
                gameObject.AddComponent<ScooterGame.UI.StoreUiBuilder>();
            }
        }
    }

    public void OpenStore()
    {
        // Yeni Shop sistemi varsa onu kullan
        if (ScooterGame.Shop.ShopUIManager.Instance != null)
        {
            ScooterGame.Shop.ShopUIManager.Instance.OpenShop();
            return;
        }
        
        // Last ditch effort to find it if it wasn't found in Awake
        if (storePanel == null)
        {
            EnsureStoreUI();
        }

        // If still null, try to force creation via builder
        if (storePanel == null)
        {
            var builder = GetComponent<ScooterGame.UI.StoreUiBuilder>();
            if (builder != null)
            {
                // Force builder to run its logic immediately
                builder.CreateStorePanel();
                
                // Try to find it one more time by type, globally (including inactive).
                var sc = FindFirstObjectByType<ScooterGame.UI.StoreUIController>(FindObjectsInactive.Include);
                if (sc != null) storePanel = sc.gameObject;
            }
        }

        if (storePanel != null)
        {
            storePanel.SetActive(true);
            
            // Optional: If the menu container should be hidden when store is open
            // if (menuContainer != null) menuContainer.SetActive(false);
        }
        else
        {
            ShowNotification("Store UI not found! Please assign StorePanel in Inspector.");
            Debug.LogError("StorePanel reference is missing in MainMenuController.");
        }
    }

    private void Start()
    {
        // Play Menu Music
        if (ScooterGame.Systems.AudioManager.Instance != null)
        {
            ScooterGame.Systems.AudioManager.Instance.PlayMusic("Audio/Music/menu");
        }
        
        // Skybox Cycler'ı başlat (menü ekranında da göster)
        EnsureSkyboxCycler();
        
        // Kamerayı Skybox gösterecek şekilde ayarla
        SetupCameraForSkybox();
    }
    
    private void SetupCameraForSkybox()
    {
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCam.clearFlags = CameraClearFlags.Skybox;
            Debug.Log("[MainMenuController] Kamera clearFlags = Skybox olarak ayarlandı.");
        }
    }
    
    private void EnsureSkyboxCycler()
    {
        if (ScooterGame.Systems.SkyboxCycler.Instance == null)
        {
            // Resources'tan prefab yükle
            var prefab = Resources.Load<GameObject>("SkyboxCycler");
            if (prefab != null)
            {
                var instance = Instantiate(prefab);
                instance.name = "SkyboxCycler";
                DontDestroyOnLoad(instance);
            }
            else
            {
                // Prefab yoksa yeni oluştur ve materyalleri yükle
                var go = new GameObject("SkyboxCycler");
                var cycler = go.AddComponent<ScooterGame.Systems.SkyboxCycler>();
                DontDestroyOnLoad(go);
            }
        }
        
        // Kameranın skybox göstermesini sağla
        var mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCam.clearFlags = CameraClearFlags.Skybox;
        }
    }

    private void EnsureAudioManager()
    {
        if (ScooterGame.Systems.AudioManager.Instance == null)
        {
            GameObject obj = new GameObject("AudioManager");
            obj.AddComponent<ScooterGame.Systems.AudioManager>();
            DontDestroyOnLoad(obj);
        }
    }

    public void OpenOnlineLobby()
    {
        Debug.Log("[MainMenuController] OpenOnlineLobby ÇAĞRILDI! (Coming Soon)");
        ShowNotification("Coming Soon!");
    }

    public void StartPracticeRun()
    {
        Debug.Log("MainMenuController: Practice requested");
        LoadGameplayScene();
    }

    public void SetMenuVisibility(bool visible)
    {
        if (menuContainer != null)
            menuContainer.SetActive(visible);
    }

    public void OpenGarage()
    {
        // Ensure GarageManager exists
        if (FindFirstObjectByType<ScooterGame.Garage.GarageManager>() == null)
        {
            ShowNotification("GarageManager bulunamadı! Sahneye ekleyin.");
            return;
        }

        if (ScooterGame.Garage.GarageUIController.Instance == null)
        {
            GameObject go = new GameObject("GarageUIController");
            go.AddComponent<ScooterGame.Garage.GarageUIController>();
        }
        ScooterGame.Garage.GarageUIController.Instance.ShowGarage();
    }

    public void OpenSettings()
    {
        if (ScooterGame.UI.SettingsUIController.Instance == null)
        {
            GameObject go = new GameObject("SettingsUIController");
            go.AddComponent<ScooterGame.UI.SettingsUIController>();
        }
        ScooterGame.UI.SettingsUIController.Instance.ShowSettings();
    }

    public void OpenLeaderboard()
    {
        // LeaderboardManager'ı kontrol et
        if (ScooterGame.Systems.LeaderboardManager.Instance == null)
        {
            GameObject lmGO = new GameObject("LeaderboardManager");
            DontDestroyOnLoad(lmGO);
            lmGO.AddComponent<ScooterGame.Systems.LeaderboardManager>();
        }
        
        // LeaderboardUI'yi kontrol et
        ScooterGame.Systems.LeaderboardUI leaderboardUI = ScooterGame.Systems.LeaderboardUI.Instance;
        if (leaderboardUI == null)
        {
            GameObject uiGO = new GameObject("LeaderboardUI");
            leaderboardUI = uiGO.AddComponent<ScooterGame.Systems.LeaderboardUI>();
        }
        
        Debug.Log($"[MainMenuController] OpenLeaderboard çağrıldı, UI: {leaderboardUI}");
        leaderboardUI.Show();
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void LoadGameplayScene()
    {
        if (string.IsNullOrEmpty(gameplaySceneName))
        {
            Debug.LogWarning("MainMenuController: gameplaySceneName boş, sahne yüklenemedi.");
            ShowNotification("Sahne adı tanımlı değil.");
            return;
        }

        // Önce doğrudan deneyelim.
        if (Application.CanStreamedLevelBeLoaded(gameplaySceneName))
        {
            Debug.Log($"MainMenuController: Loading scene '{gameplaySceneName}'");
            SceneManager.LoadScene(gameplaySceneName);
            return;
        }

        // Harf duyarlılığı / yanlış yazım için Build Settings'te case-insensitive arama yap.
        string matched = FindSceneNameCaseInsensitive(gameplaySceneName);
        if (matched != null)
        {
            Debug.LogWarning($"MainMenuController: '{gameplaySceneName}' bulunamadı, fakat '{matched}' eşleşti. Onu yüklüyorum.");
            gameplaySceneName = matched; // ileride tekrar kullanmak için güncelle
            SceneManager.LoadScene(matched);
            return;
        }

        Debug.LogError($"MainMenuController: '{gameplaySceneName}' sahnesi Build Settings içinde bulunamadı.");
        ShowNotification($"'{gameplaySceneName}' Build Settings'te yok.");
    }

    private void ShowNotification(string message)
    {
        if (notificationLabel != null)
        {
            notificationLabel.text = message;
        }

        if (notificationPanel == null)
        {
            return;
        }

        if (!notificationPanel.activeSelf)
        {
            notificationPanel.SetActive(true);
        }

        CancelInvoke(nameof(HideNotificationDelayed));
        Invoke(nameof(HideNotificationDelayed), Mathf.Max(0.1f, notificationDuration));
    }

    private void HideNotificationDelayed()
    {
        HideNotification(false);
    }

    private void HideNotification(bool immediate)
    {
        CancelInvoke(nameof(HideNotificationDelayed));

        if (notificationPanel == null)
        {
            return;
        }

        if (immediate)
        {
            notificationPanel.SetActive(false);
            return;
        }

        notificationPanel.SetActive(false);
    }

    // Build Settings'teki sahne isimleri arasında case-insensitive arama yapar.
    private string FindSceneNameCaseInsensitive(string desired)
    {
        if (string.IsNullOrEmpty(desired)) return null;
        int count = SceneManager.sceneCountInBuildSettings;
        for (int i = 0; i < count; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            if (string.IsNullOrEmpty(path)) continue;
            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            if (string.Equals(name, desired, System.StringComparison.OrdinalIgnoreCase))
            {
                return name; // Orijinal doğru yazımı döndür
            }
        }
        return null;
    }

    // Awake'te sahne adını normalize eder (örn. inspector'da yanlış case girilmişse düzeltir)
    private void NormalizeGameplaySceneName()
    {
        if (string.IsNullOrEmpty(gameplaySceneName)) return;
        string matched = FindSceneNameCaseInsensitive(gameplaySceneName);
        if (matched != null && matched != gameplaySceneName)
        {
            Debug.LogWarning($"MainMenuController: Inspector'da '{gameplaySceneName}' girilmişti, gerçek sahne adı '{matched}' olarak normalize edildi.");
            gameplaySceneName = matched;
        }
    }

    // Eski lobi paneli bu sahnede kalmışsa devre dışı bırak / sil
    private void CleanupLegacyLobbyPanel()
    {
        var legacy = GameObject.Find("LobbyPanel");
        if (legacy == null) return;
        // Eğer bu objede LobbyUIController varsa ve sahne OnlineLobby değilse devre dışı bırak.
        if (SceneManager.GetActiveScene().name != lobbySceneName)
        {
            Debug.Log("MainMenuController: Legacy LobbyPanel main menü sahnesinde bulundu, devre dışı bırakılıyor.");
            legacy.SetActive(false);
        }
    }
}

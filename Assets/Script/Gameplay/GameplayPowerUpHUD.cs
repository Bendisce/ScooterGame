using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections.Generic;
using ScooterGame.Shop;

/// <summary>
/// In-game powerup HUD - shows purchased powerups with beautiful icons
/// Only visible during gameplay, not in menus
/// Keyboard shortcuts: 1=Shield, 2=Gold, 3=Magnet
/// </summary>
public class GameplayPowerUpHUD : MonoBehaviour
{
    private static GameplayPowerUpHUD instance;
    
    private GameObject hudCanvas;
    private GameObject containerPanel;
    
    // PowerUp IDs
    private const string SHIELD_ID = "shield_boost";
    private const string GOLD_MULTIPLIER_ID = "gold_multiplier";
    private const string MAGNET_ID = "magnet_duration";
    
    // Button references for updating counts
    private Dictionary<string, TextMeshProUGUI> countTexts = new Dictionary<string, TextMeshProUGUI>();
    private Dictionary<string, Button> buttons = new Dictionary<string, Button>();
    private Dictionary<string, Image> iconImages = new Dictionary<string, Image>();
    private Dictionary<string, GameObject> activeGlows = new Dictionary<string, GameObject>();
    
    // Menu scene names - don't show HUD in these
    private static readonly string[] menuScenes = { "menu", "lobby", "main", "title", "start", "home", "shop", "garage" };
    
    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        
        SceneManager.sceneLoaded += OnSceneLoaded;
    }
    
    void Start()
    {
        if (!IsMenuScene())
        {
            CreateHUD();
        }
    }
    
    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }
    
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (IsMenuScene())
        {
            if (hudCanvas != null) hudCanvas.SetActive(false);
        }
        else
        {
            if (hudCanvas == null)
            {
                CreateHUD();
            }
            else
            {
                hudCanvas.SetActive(true);
                UpdateAllCounts();
            }
        }
    }
    
    private bool IsMenuScene()
    {
        string sceneName = SceneManager.GetActiveScene().name.ToLower();
        foreach (var menuName in menuScenes)
        {
            if (sceneName.Contains(menuName)) return true;
        }
        return false;
    }
    
    /// <summary>Game Over olduğunda powerup kullanımını engelle</summary>
    private bool _gameOverActive;
    
    void Update()
    {
        if (hudCanvas == null || !hudCanvas.activeSelf) return;
        if (_gameOverActive) return; // Game Over → powerup kullanılamaz
        
        // Keyboard shortcuts
        if (Input.GetKeyDown(KeyCode.Alpha1)) UsePowerUp(SHIELD_ID);
        if (Input.GetKeyDown(KeyCode.Alpha2)) UsePowerUp(GOLD_MULTIPLIER_ID);
        if (Input.GetKeyDown(KeyCode.Alpha3)) UsePowerUp(MAGNET_ID);
    }
    
    /// <summary>Game Over olduğunda çağrılır — powerup butonlarını devre dışı bırakır</summary>
    public void OnGameOver()
    {
        _gameOverActive = true;
        foreach (var kvp in buttons)
        {
            if (kvp.Value != null) kvp.Value.interactable = false;
        }
    }
    
    /// <summary>Yeni oyun başladığında sıfırla</summary>
    public void OnGameStart()
    {
        _gameOverActive = false;
        UpdateAllCounts();
    }
    
    /// <summary>Instance'a dışarıdan erişim</summary>
    public static GameplayPowerUpHUD Instance => instance;
    
    public static void InitializePowerUpHUD()
    {
        if (instance != null)
        {
            instance._gameOverActive = false;
            instance.UpdateAllCounts();
            if (instance.hudCanvas != null)
            {
                instance.hudCanvas.SetActive(true);
            }
            return;
        }
        
        GameObject hudObj = new GameObject("GameplayPowerUpHUD");
        hudObj.AddComponent<GameplayPowerUpHUD>();
    }
    
    private void CreateHUD()
    {
        if (hudCanvas != null) return;
        
        // Create Canvas
        hudCanvas = new GameObject("PowerUpHUDCanvas");
        hudCanvas.transform.SetParent(transform);
        
        Canvas canvas = hudCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        
        CanvasScaler scaler = hudCanvas.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        
        hudCanvas.AddComponent<GraphicRaycaster>();
        
        // Main container - TOP CENTER with slight right offset
        containerPanel = new GameObject("PowerUpContainer");
        containerPanel.transform.SetParent(hudCanvas.transform, false);
        
        RectTransform containerRect = containerPanel.AddComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0.5f, 1f);  // Top center
        containerRect.anchorMax = new Vector2(0.5f, 1f);
        containerRect.pivot = new Vector2(0.5f, 1f);
        containerRect.anchoredPosition = new Vector2(200, -20);  // Slight right, from top
        containerRect.sizeDelta = new Vector2(360, 110);
        
        // Dark transparent background
        Image bgImage = containerPanel.AddComponent<Image>();
        bgImage.color = new Color(0, 0, 0, 0.6f);
        bgImage.raycastTarget = false; // Touch eventlarını engellemesin
        
        // Rounded corners effect (via child)
        GameObject bgBorder = new GameObject("Border");
        bgBorder.transform.SetParent(containerPanel.transform, false);
        RectTransform borderRect = bgBorder.AddComponent<RectTransform>();
        borderRect.anchorMin = Vector2.zero;
        borderRect.anchorMax = Vector2.one;
        borderRect.offsetMin = new Vector2(2, 2);
        borderRect.offsetMax = new Vector2(-2, -2);
        Image borderImg = bgBorder.AddComponent<Image>();
        borderImg.color = new Color(0.3f, 0.3f, 0.3f, 0.8f);
        borderImg.raycastTarget = false; // Touch eventlarını engellemesin
        
        // Horizontal layout for buttons
        HorizontalLayoutGroup layout = containerPanel.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 15;
        layout.padding = new RectOffset(15, 15, 10, 10);
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        
        // Create 3 powerup buttons with beautiful icons
        CreatePowerUpButton(SHIELD_ID, "🛡", new Color(0.2f, 0.6f, 1f), "1", CreateShieldIcon);
        CreatePowerUpButton(GOLD_MULTIPLIER_ID, "💰", new Color(1f, 0.85f, 0.1f), "2", CreateCoinIcon);
        CreatePowerUpButton(MAGNET_ID, "🧲", new Color(0.9f, 0.2f, 0.2f), "3", CreateMagnetIcon);
        
        UpdateAllCounts();
    }
    
    private void CreatePowerUpButton(string powerUpId, string iconText, Color iconColor, string keyHint, System.Action<GameObject, Color> iconCreator)
    {
        // Button container
        GameObject btnObj = new GameObject($"Btn_{powerUpId}");
        btnObj.transform.SetParent(containerPanel.transform, false);
        
        RectTransform btnRect = btnObj.AddComponent<RectTransform>();
        btnRect.sizeDelta = new Vector2(100, 90);  // BIG buttons
        
        // Button background with gradient effect
        Image btnBg = btnObj.AddComponent<Image>();
        btnBg.color = new Color(0.15f, 0.15f, 0.2f, 0.95f);
        
        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = btnBg;
        
        ColorBlock colors = btn.colors;
        colors.normalColor = new Color(0.15f, 0.15f, 0.2f, 0.95f);
        colors.highlightedColor = new Color(0.25f, 0.25f, 0.35f, 1f);
        colors.pressedColor = new Color(0.4f, 0.4f, 0.5f, 1f);
        colors.disabledColor = new Color(0.1f, 0.1f, 0.1f, 0.5f);
        btn.colors = colors;
        
        buttons[powerUpId] = btn;
        
        // Glow effect behind icon (initially hidden)
        GameObject glowObj = new GameObject("Glow");
        glowObj.transform.SetParent(btnObj.transform, false);
        RectTransform glowRect = glowObj.AddComponent<RectTransform>();
        glowRect.anchorMin = new Vector2(0.5f, 0.6f);
        glowRect.anchorMax = new Vector2(0.5f, 0.6f);
        glowRect.sizeDelta = new Vector2(70, 70);
        glowRect.anchoredPosition = Vector2.zero;
        Image glowImg = glowObj.AddComponent<Image>();
        Color glowColor = iconColor;
        glowColor.a = 0.4f;
        glowImg.color = glowColor;
        glowObj.SetActive(false);
        activeGlows[powerUpId] = glowObj;
        
        // Icon container
        GameObject iconContainer = new GameObject("IconContainer");
        iconContainer.transform.SetParent(btnObj.transform, false);
        RectTransform iconContRect = iconContainer.AddComponent<RectTransform>();
        iconContRect.anchorMin = new Vector2(0.5f, 0.55f);
        iconContRect.anchorMax = new Vector2(0.5f, 0.55f);
        iconContRect.sizeDelta = new Vector2(55, 55);
        iconContRect.anchoredPosition = Vector2.zero;
        
        // Create custom icon
        iconCreator(iconContainer, iconColor);
        
        // Count badge (bottom center)
        GameObject countBadge = new GameObject("CountBadge");
        countBadge.transform.SetParent(btnObj.transform, false);
        RectTransform countRect = countBadge.AddComponent<RectTransform>();
        countRect.anchorMin = new Vector2(0.5f, 0f);
        countRect.anchorMax = new Vector2(0.5f, 0f);
        countRect.pivot = new Vector2(0.5f, 0f);
        countRect.sizeDelta = new Vector2(80, 28);
        countRect.anchoredPosition = new Vector2(0, 5);
        
        Image countBg = countBadge.AddComponent<Image>();
        countBg.color = new Color(0, 0, 0, 0.7f);
        
        // Count text
        GameObject countTextObj = new GameObject("CountText");
        countTextObj.transform.SetParent(countBadge.transform, false);
        RectTransform countTextRect = countTextObj.AddComponent<RectTransform>();
        countTextRect.anchorMin = Vector2.zero;
        countTextRect.anchorMax = Vector2.one;
        countTextRect.offsetMin = Vector2.zero;
        countTextRect.offsetMax = Vector2.zero;
        
        TextMeshProUGUI countText = countTextObj.AddComponent<TextMeshProUGUI>();
        countText.text = "x0";
        countText.fontSize = 20;
        countText.fontStyle = FontStyles.Bold;
        countText.color = Color.white;
        countText.alignment = TextAlignmentOptions.Center;
        countTexts[powerUpId] = countText;
        
        // Key hint (top right corner)
        GameObject keyObj = new GameObject("KeyHint");
        keyObj.transform.SetParent(btnObj.transform, false);
        RectTransform keyRect = keyObj.AddComponent<RectTransform>();
        keyRect.anchorMin = new Vector2(1, 1);
        keyRect.anchorMax = new Vector2(1, 1);
        keyRect.pivot = new Vector2(1, 1);
        keyRect.sizeDelta = new Vector2(24, 24);
        keyRect.anchoredPosition = new Vector2(-3, -3);
        
        Image keyBg = keyObj.AddComponent<Image>();
        keyBg.color = new Color(0.2f, 0.2f, 0.2f, 0.9f);
        
        GameObject keyTextObj = new GameObject("KeyText");
        keyTextObj.transform.SetParent(keyObj.transform, false);
        RectTransform keyTextRect = keyTextObj.AddComponent<RectTransform>();
        keyTextRect.anchorMin = Vector2.zero;
        keyTextRect.anchorMax = Vector2.one;
        keyTextRect.offsetMin = Vector2.zero;
        keyTextRect.offsetMax = Vector2.zero;
        
        TextMeshProUGUI keyText = keyTextObj.AddComponent<TextMeshProUGUI>();
        keyText.text = keyHint;
        keyText.fontSize = 14;
        keyText.fontStyle = FontStyles.Bold;
        keyText.color = new Color(0.8f, 0.8f, 0.8f);
        keyText.alignment = TextAlignmentOptions.Center;
        
        // Button click handler
        string id = powerUpId;
        btn.onClick.AddListener(() => UsePowerUp(id));
    }
    
    // ===== CUSTOM ICON CREATORS =====
    
    private void CreateShieldIcon(GameObject parent, Color color)
    {
        // Shield shape - pentagon-like
        GameObject shield = new GameObject("Shield");
        shield.transform.SetParent(parent.transform, false);
        RectTransform shieldRect = shield.AddComponent<RectTransform>();
        shieldRect.anchorMin = Vector2.zero;
        shieldRect.anchorMax = Vector2.one;
        shieldRect.offsetMin = Vector2.zero;
        shieldRect.offsetMax = Vector2.zero;
        
        // Outer shield
        Image shieldBg = shield.AddComponent<Image>();
        shieldBg.color = color;
        
        // Inner shield (lighter)
        GameObject inner = new GameObject("Inner");
        inner.transform.SetParent(shield.transform, false);
        RectTransform innerRect = inner.AddComponent<RectTransform>();
        innerRect.anchorMin = new Vector2(0.15f, 0.15f);
        innerRect.anchorMax = new Vector2(0.85f, 0.85f);
        innerRect.offsetMin = Vector2.zero;
        innerRect.offsetMax = Vector2.zero;
        Image innerImg = inner.AddComponent<Image>();
        innerImg.color = new Color(color.r + 0.3f, color.g + 0.3f, color.b + 0.3f, 1f);
        
        // Center emblem
        GameObject emblem = new GameObject("Emblem");
        emblem.transform.SetParent(inner.transform, false);
        RectTransform emblemRect = emblem.AddComponent<RectTransform>();
        emblemRect.anchorMin = new Vector2(0.25f, 0.25f);
        emblemRect.anchorMax = new Vector2(0.75f, 0.75f);
        emblemRect.offsetMin = Vector2.zero;
        emblemRect.offsetMax = Vector2.zero;
        Image emblemImg = emblem.AddComponent<Image>();
        emblemImg.color = color;
        
        iconImages[SHIELD_ID] = shieldBg;
    }
    
    private void CreateCoinIcon(GameObject parent, Color color)
    {
        // Gold coin - circle with $ symbol
        GameObject coin = new GameObject("Coin");
        coin.transform.SetParent(parent.transform, false);
        RectTransform coinRect = coin.AddComponent<RectTransform>();
        coinRect.anchorMin = Vector2.zero;
        coinRect.anchorMax = Vector2.one;
        coinRect.offsetMin = new Vector2(3, 3);
        coinRect.offsetMax = new Vector2(-3, -3);
        
        Image coinImg = coin.AddComponent<Image>();
        coinImg.color = color; // Gold
        
        // Inner ring
        GameObject ring = new GameObject("Ring");
        ring.transform.SetParent(coin.transform, false);
        RectTransform ringRect = ring.AddComponent<RectTransform>();
        ringRect.anchorMin = new Vector2(0.1f, 0.1f);
        ringRect.anchorMax = new Vector2(0.9f, 0.9f);
        ringRect.offsetMin = Vector2.zero;
        ringRect.offsetMax = Vector2.zero;
        Image ringImg = ring.AddComponent<Image>();
        ringImg.color = new Color(0.85f, 0.65f, 0.05f, 1f); // Darker gold
        
        // $ symbol
        GameObject dollarObj = new GameObject("Dollar");
        dollarObj.transform.SetParent(ring.transform, false);
        RectTransform dollarRect = dollarObj.AddComponent<RectTransform>();
        dollarRect.anchorMin = Vector2.zero;
        dollarRect.anchorMax = Vector2.one;
        dollarRect.offsetMin = Vector2.zero;
        dollarRect.offsetMax = Vector2.zero;
        
        TextMeshProUGUI dollarText = dollarObj.AddComponent<TextMeshProUGUI>();
        dollarText.text = "$";
        dollarText.fontSize = 32;
        dollarText.fontStyle = FontStyles.Bold;
        dollarText.color = color;
        dollarText.alignment = TextAlignmentOptions.Center;
        
        iconImages[GOLD_MULTIPLIER_ID] = coinImg;
    }
    
    private void CreateMagnetIcon(GameObject parent, Color color)
    {
        // U-shaped magnet
        GameObject magnet = new GameObject("Magnet");
        magnet.transform.SetParent(parent.transform, false);
        RectTransform magnetRect = magnet.AddComponent<RectTransform>();
        magnetRect.anchorMin = Vector2.zero;
        magnetRect.anchorMax = Vector2.one;
        magnetRect.offsetMin = Vector2.zero;
        magnetRect.offsetMax = Vector2.zero;
        
        // Left pole (red)
        GameObject leftPole = new GameObject("LeftPole");
        leftPole.transform.SetParent(magnet.transform, false);
        RectTransform leftRect = leftPole.AddComponent<RectTransform>();
        leftRect.anchorMin = new Vector2(0.05f, 0.1f);
        leftRect.anchorMax = new Vector2(0.35f, 0.9f);
        leftRect.offsetMin = Vector2.zero;
        leftRect.offsetMax = Vector2.zero;
        Image leftImg = leftPole.AddComponent<Image>();
        leftImg.color = color; // Red
        
        // Right pole (blue)
        GameObject rightPole = new GameObject("RightPole");
        rightPole.transform.SetParent(magnet.transform, false);
        RectTransform rightRect = rightPole.AddComponent<RectTransform>();
        rightRect.anchorMin = new Vector2(0.65f, 0.1f);
        rightRect.anchorMax = new Vector2(0.95f, 0.9f);
        rightRect.offsetMin = Vector2.zero;
        rightRect.offsetMax = Vector2.zero;
        Image rightImg = rightPole.AddComponent<Image>();
        rightImg.color = new Color(0.2f, 0.4f, 0.9f, 1f); // Blue
        
        // Bottom connector
        GameObject bottom = new GameObject("Bottom");
        bottom.transform.SetParent(magnet.transform, false);
        RectTransform bottomRect = bottom.AddComponent<RectTransform>();
        bottomRect.anchorMin = new Vector2(0.05f, 0.0f);
        bottomRect.anchorMax = new Vector2(0.95f, 0.25f);
        bottomRect.offsetMin = Vector2.zero;
        bottomRect.offsetMax = Vector2.zero;
        Image bottomImg = bottom.AddComponent<Image>();
        bottomImg.color = new Color(0.5f, 0.5f, 0.5f, 1f); // Gray
        
        // Tips - silver caps
        CreateTip(leftPole.transform, new Vector2(0, 0.8f), new Vector2(1, 1), new Color(0.85f, 0.85f, 0.85f));
        CreateTip(rightPole.transform, new Vector2(0, 0.8f), new Vector2(1, 1), new Color(0.85f, 0.85f, 0.85f));
        
        iconImages[MAGNET_ID] = leftImg;
    }
    
    private void CreateTip(Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        GameObject tip = new GameObject("Tip");
        tip.transform.SetParent(parent, false);
        RectTransform tipRect = tip.AddComponent<RectTransform>();
        tipRect.anchorMin = anchorMin;
        tipRect.anchorMax = anchorMax;
        tipRect.offsetMin = Vector2.zero;
        tipRect.offsetMax = Vector2.zero;
        Image tipImg = tip.AddComponent<Image>();
        tipImg.color = color;
    }
    
    private void UsePowerUp(string powerUpId)
    {
        if (_gameOverActive) return; // Game Over → powerup kullanılamaz
        
        var inventory = Object.FindAnyObjectByType<ShopInventoryManager>();
        if (inventory == null)
        {
            Debug.LogWarning("[PowerUpHUD] ShopInventoryManager not found!");
            return;
        }
        
        int count = inventory.GetPowerUpCount(powerUpId);
        if (count <= 0)
        {
            Debug.Log($"[PowerUpHUD] No {powerUpId} available!");
            return;
        }
        
        // Önce PowerUp'ı aktive et, sonra envanterden düş
        if (ActivatePowerUp(powerUpId))
        {
            inventory.UsePowerUp(powerUpId);
            UpdateCount(powerUpId);
            
            // Show glow effect briefly
            if (activeGlows.TryGetValue(powerUpId, out GameObject glow))
            {
                glow.SetActive(true);
                StartCoroutine(HideGlowAfterDelay(glow, 0.5f));
            }
        }
    }
    
    private System.Collections.IEnumerator HideGlowAfterDelay(GameObject glow, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (glow != null) glow.SetActive(false);
    }
    
    private bool ActivatePowerUp(string powerUpId)
    {
        // Doğrudan PowerupManager'ı bul ve aktive et
        var powerupManager = Object.FindAnyObjectByType<ScooterGame.PowerupManager>();
        if (powerupManager == null)
        {
            Debug.LogWarning("[PowerUpHUD] PowerupManager not found in scene!");
            return false;
        }
        
        switch (powerUpId)
        {
            case SHIELD_ID:
                powerupManager.ActivatePowerup(ScooterGame.PowerupType.Shield, 12f, 0f, 1);
                Debug.Log("[PowerUpHUD] Shield activated! (12s)");
                return true;
                
            case GOLD_MULTIPLIER_ID:
                powerupManager.ActivatePowerup(ScooterGame.PowerupType.ScoreMultiplier, 30f, 2f, 1);
                Debug.Log("[PowerUpHUD] Gold Multiplier activated! (x2 for 30s)");
                return true;
                
            case MAGNET_ID:
                powerupManager.ActivatePowerup(ScooterGame.PowerupType.Magnet, 15f);
                Debug.Log("[PowerUpHUD] Magnet activated! (15s)");
                return true;
                
            default:
                return false;
        }
    }
    
    private void UpdateCount(string powerUpId)
    {
        if (!countTexts.TryGetValue(powerUpId, out TextMeshProUGUI countText)) return;
        
        var inventory = Object.FindAnyObjectByType<ShopInventoryManager>();
        int count = inventory != null ? inventory.GetPowerUpCount(powerUpId) : 0;
        countText.text = $"x{count}";
        
        // Dim button if no powerups left
        if (buttons.TryGetValue(powerUpId, out Button btn))
        {
            btn.interactable = count > 0;
        }
    }
    
    private void UpdateAllCounts()
    {
        UpdateCount(SHIELD_ID);
        UpdateCount(GOLD_MULTIPLIER_ID);
        UpdateCount(MAGNET_ID);
    }
}

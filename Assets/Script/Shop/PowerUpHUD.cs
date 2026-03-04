using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ScooterGame.Shop
{
    /// <summary>
    /// Oyun içi güçlendirme butonları HUD'u
    /// Oyuncu bu butonlara tıklayarak veya klavye tuşlarıyla satın aldığı güçlendirmeleri kullanabilir
    /// Tuşlar: 1 = Kalkan, 2 = Altın Çarpanı, 3 = Mıknatıs
    /// </summary>
    public class PowerUpHUD : MonoBehaviour
    {
        public static PowerUpHUD Instance { get; private set; }
        
        [Header("Referanslar")]
        [SerializeField] private ShopCatalog shopCatalog;
        
        [Header("Butonlar")]
        [SerializeField] private Button shieldButton;
        [SerializeField] private Button goldMultiplierButton;
        [SerializeField] private Button magnetButton;
        
        [Header("Sayaçlar")]
        [SerializeField] private TMP_Text shieldCountText;
        [SerializeField] private TMP_Text goldMultiplierCountText;
        [SerializeField] private TMP_Text magnetCountText;
        
        [Header("Klavye Tuşları")]
        [SerializeField] private KeyCode shieldKey = KeyCode.Alpha1;
        [SerializeField] private KeyCode goldMultiplierKey = KeyCode.Alpha2;
        [SerializeField] private KeyCode magnetKey = KeyCode.Alpha3;
        [SerializeField] private bool enableKeyboardInput = true;
        
        private const string SHIELD_ID = "shield_boost";
        private const string GOLD_MULTIPLIER_ID = "gold_multiplier";
        private const string MAGNET_ID = "magnet_duration";
        
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }
        
        private void Start()
        {
            SetupButtons();
            RefreshCounts();
            SubscribeToEvents();
        }
        
        private void Update()
        {
            if (!enableKeyboardInput) return;
            
            // Klavye ile güçlendirme kullanımı
            if (Input.GetKeyDown(shieldKey))
            {
                UseShield();
            }
            else if (Input.GetKeyDown(goldMultiplierKey))
            {
                UseGoldMultiplier();
            }
            else if (Input.GetKeyDown(magnetKey))
            {
                UseMagnet();
            }
        }
        
        private void OnDestroy()
        {
            UnsubscribeFromEvents();
            if (Instance == this) Instance = null;
        }
        
        private void SetupButtons()
        {
            shieldButton?.onClick.AddListener(UseShield);
            goldMultiplierButton?.onClick.AddListener(UseGoldMultiplier);
            magnetButton?.onClick.AddListener(UseMagnet);
        }
        
        private void SubscribeToEvents()
        {
            if (ShopInventoryManager.Instance != null)
            {
                ShopInventoryManager.Instance.OnPowerUpCountChanged += HandlePowerUpCountChanged;
            }
        }
        
        private void UnsubscribeFromEvents()
        {
            if (ShopInventoryManager.Instance != null)
            {
                ShopInventoryManager.Instance.OnPowerUpCountChanged -= HandlePowerUpCountChanged;
            }
        }
        
        private void HandlePowerUpCountChanged(string itemId, int count)
        {
            RefreshCounts();
        }
        
        public void RefreshCounts()
        {
            var inventory = ShopInventoryManager.Instance;
            if (inventory == null) return;
            
            UpdateButtonState(shieldButton, shieldCountText, inventory.GetPowerUpCount(SHIELD_ID));
            UpdateButtonState(goldMultiplierButton, goldMultiplierCountText, inventory.GetPowerUpCount(GOLD_MULTIPLIER_ID));
            UpdateButtonState(magnetButton, magnetCountText, inventory.GetPowerUpCount(MAGNET_ID));
        }
        
        private void UpdateButtonState(Button button, TMP_Text countText, int count)
        {
            if (countText != null)
            {
                countText.text = "x" + count;
            }
            
            if (button != null)
            {
                button.interactable = count > 0;
            }
        }
        
        private void UseShield()
        {
            if (ConsumablePowerUpManager.Instance != null)
            {
                ConsumablePowerUpManager.Instance.UseShieldBoost();
                RefreshCounts();
            }
        }
        
        private void UseGoldMultiplier()
        {
            if (ConsumablePowerUpManager.Instance != null)
            {
                ConsumablePowerUpManager.Instance.UseGoldMultiplier();
                RefreshCounts();
            }
        }
        
        private void UseMagnet()
        {
            if (ConsumablePowerUpManager.Instance != null)
            {
                ConsumablePowerUpManager.Instance.UseMagnetDuration();
                RefreshCounts();
            }
        }
    }
}

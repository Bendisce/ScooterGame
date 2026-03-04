using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ScooterGame.Shop
{
    /// <summary>
    /// Oyun başlangıcında tüm Shop sistemini başlatan ve
    /// singleton'ları oluşturan bootstrap script'i
    /// </summary>
    public class ShopSystemBootstrap : MonoBehaviour
    {
        [Header("Referanslar")]
        [SerializeField] private ShopCatalog shopCatalog;
        
        [Header("Ayarlar")]
        [SerializeField] private bool createUIOnStart = true;
        [SerializeField] private bool createPowerUpHUD = true;
        
        private static bool _initialized;
        
        private void Awake()
        {
            if (_initialized) return;
            _initialized = true;
            
            InitializeManagers();
            
            if (createUIOnStart)
            {
                InitializeShopUI();
            }
        }
        
        private void InitializeManagers()
        {
            // ShopInventoryManager
            if (ShopInventoryManager.Instance == null)
            {
                GameObject inventoryGO = new GameObject("ShopInventoryManager");
                DontDestroyOnLoad(inventoryGO);
                inventoryGO.AddComponent<ShopInventoryManager>();
            }
            
            // GameSoundManager
            if (GameSoundManager.Instance == null)
            {
                GameObject soundGO = new GameObject("GameSoundManager");
                DontDestroyOnLoad(soundGO);
                var soundManager = soundGO.AddComponent<GameSoundManager>();
                SetPrivateField(soundManager, "shopCatalog", shopCatalog);
            }
            
            // ConsumablePowerUpManager
            if (ConsumablePowerUpManager.Instance == null)
            {
                GameObject powerUpGO = new GameObject("ConsumablePowerUpManager");
                DontDestroyOnLoad(powerUpGO);
                var powerUpManager = powerUpGO.AddComponent<ConsumablePowerUpManager>();
                SetPrivateField(powerUpManager, "shopCatalog", shopCatalog);
            }
        }
        
        private void InitializeShopUI()
        {
            if (ShopUIManager.Instance == null)
            {
                GameObject builderGO = new GameObject("ShopUIBuilder");
                DontDestroyOnLoad(builderGO);
                var builder = builderGO.AddComponent<ShopUIBuilder>();
                SetPrivateField(builder, "shopCatalog", shopCatalog);
            }
            
            // NOT: PowerUpHUD artık burada oluşturulmuyor
            // GameplayPowerUpHUD oyun başladığında otomatik oluşturur
        }
        
        // NOT: CreatePowerUpHUD kaldırıldı - Artık GameplayPowerUpHUD kullanılıyor
        
        private void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, 
                System.Reflection.BindingFlags.NonPublic | 
                System.Reflection.BindingFlags.Instance);
            field?.SetValue(target, value);
        }
        
        /// <summary>
        /// Mağazayı aç
        /// </summary>
        public void OpenShop()
        {
            if (ShopUIManager.Instance != null)
            {
                ShopUIManager.Instance.OpenShop();
            }
        }
        
        /// <summary>
        /// Mağazayı kapat
        /// </summary>
        public void CloseShop()
        {
            if (ShopUIManager.Instance != null)
            {
                ShopUIManager.Instance.CloseShop();
            }
        }
        
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetInitialization()
        {
            _initialized = false;
        }
    }
}

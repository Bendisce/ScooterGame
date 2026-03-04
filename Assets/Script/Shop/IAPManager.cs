using System;
using UnityEngine;
#if UNITY_PURCHASING
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;
#endif

namespace ScooterGame.Shop
{
    /// <summary>
    /// Google Play In-App Purchase yönetimi.
    /// Altın paketleri satışı için.
    /// </summary>
    public class IAPManager : MonoBehaviour
#if UNITY_PURCHASING
        , IDetailedStoreListener
#endif
    {
        public static IAPManager Instance { get; private set; }
        
        [Header("Altın Paketleri")]
        [Tooltip("Paket tanımları")]
        [SerializeField] private GoldPackage[] goldPackages = new GoldPackage[]
        {
            new GoldPackage { productId = "gold_5000", goldAmount = 5000, priceUSD = 0.99f, bonusPercent = 0 },
            new GoldPackage { productId = "gold_25000", goldAmount = 25000, priceUSD = 4.99f, bonusPercent = 10 },
            new GoldPackage { productId = "gold_60000", goldAmount = 60000, priceUSD = 9.99f, bonusPercent = 20 },
            new GoldPackage { productId = "gold_150000", goldAmount = 150000, priceUSD = 19.99f, bonusPercent = 50 }
        };
        
#if UNITY_PURCHASING
        private static IStoreController _storeController;
        private static IExtensionProvider _extensionProvider;
#endif
        
        public event Action<string, int> OnPurchaseSuccess;
        public event Action<string, string> OnPurchaseFailed;
        
        public bool IsInitialized
        {
            get
            {
#if UNITY_PURCHASING
                return _storeController != null && _extensionProvider != null;
#else
                return false;
#endif
            }
        }
        
        public GoldPackage[] GoldPackages => goldPackages;
        
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            InitializePurchasing();
        }
        
        private void InitializePurchasing()
        {
#if UNITY_PURCHASING
            if (IsInitialized) return;
            
            var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
            
            foreach (var package in goldPackages)
            {
                builder.AddProduct(package.productId, ProductType.Consumable);
            }
            
            UnityPurchasing.Initialize(this, builder);
            Debug.Log("[IAPManager] Initializing...");
#else
            Debug.Log("[IAPManager] Unity Purchasing not installed. Running in test mode.");
#endif
        }
        
        /// <summary>
        /// Altın paketi satın al.
        /// </summary>
        public void PurchaseGoldPackage(string productId)
        {
#if UNITY_PURCHASING
            if (!IsInitialized)
            {
                Debug.LogError("[IAPManager] Not initialized!");
                OnPurchaseFailed?.Invoke(productId, "Store not initialized");
                return;
            }
            
            var product = _storeController.products.WithID(productId);
            if (product != null && product.availableToPurchase)
            {
                Debug.Log($"[IAPManager] Purchasing: {productId}");
                _storeController.InitiatePurchase(product);
            }
            else
            {
                Debug.LogError($"[IAPManager] Product not available: {productId}");
                OnPurchaseFailed?.Invoke(productId, "Product not available");
            }
#else
            // Test mode - simulate purchase
            SimulatePurchase(productId);
#endif
        }
        
        /// <summary>
        /// Paket fiyatını al (localized).
        /// </summary>
        public string GetLocalizedPrice(string productId)
        {
#if UNITY_PURCHASING
            if (!IsInitialized) return "";
            var product = _storeController.products.WithID(productId);
            return product?.metadata.localizedPriceString ?? "";
#else
            var package = GetPackage(productId);
            return package != null ? $"${package.priceUSD:F2}" : "";
#endif
        }
        
        public GoldPackage GetPackage(string productId)
        {
            foreach (var p in goldPackages)
            {
                if (p.productId == productId) return p;
            }
            return null;
        }
        
#if UNITY_PURCHASING
        // IStoreListener Implementation
        
        public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
        {
            Debug.Log("[IAPManager] Initialized successfully!");
            _storeController = controller;
            _extensionProvider = extensions;
        }
        
        public void OnInitializeFailed(InitializationFailureReason error)
        {
            Debug.LogError($"[IAPManager] Initialization failed: {error}");
        }
        
        public void OnInitializeFailed(InitializationFailureReason error, string message)
        {
            Debug.LogError($"[IAPManager] Initialization failed: {error} - {message}");
        }
        
        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
        {
            string productId = args.purchasedProduct.definition.id;
            Debug.Log($"[IAPManager] Purchase successful: {productId}");
            
            var package = GetPackage(productId);
            if (package != null)
            {
                int totalGold = package.goldAmount + (package.goldAmount * package.bonusPercent / 100);
                
                if (ShopInventoryManager.Instance != null)
                {
                    ShopInventoryManager.Instance.AddGold(totalGold);
                }
                
                OnPurchaseSuccess?.Invoke(productId, totalGold);
                Debug.Log($"[IAPManager] Added {totalGold} gold!");
            }
            
            return PurchaseProcessingResult.Complete;
        }
        
        public void OnPurchaseFailed(Product product, PurchaseFailureReason reason)
        {
            Debug.LogError($"[IAPManager] Purchase failed: {product.definition.id} - {reason}");
            OnPurchaseFailed?.Invoke(product.definition.id, reason.ToString());
        }
        
        public void OnPurchaseFailed(Product product, PurchaseFailureDescription failureDescription)
        {
            Debug.LogError($"[IAPManager] Purchase failed: {product.definition.id} - {failureDescription.message}");
            OnPurchaseFailed?.Invoke(product.definition.id, failureDescription.message);
        }
#endif
        
        // Test mode simulation
        private void SimulatePurchase(string productId)
        {
            Debug.Log($"[IAPManager] TEST MODE - Simulating purchase: {productId}");
            
            var package = GetPackage(productId);
            if (package != null)
            {
                int totalGold = package.goldAmount + (package.goldAmount * package.bonusPercent / 100);
                
                if (ShopInventoryManager.Instance != null)
                {
                    ShopInventoryManager.Instance.AddGold(totalGold);
                }
                
                OnPurchaseSuccess?.Invoke(productId, totalGold);
                Debug.Log($"[IAPManager] TEST: Added {totalGold} gold!");
            }
            else
            {
                OnPurchaseFailed?.Invoke(productId, "Invalid product");
            }
        }
        
        [ContextMenu("Test: Buy 5000 Gold")]
        private void TestBuy5000()
        {
            SimulatePurchase("gold_5000");
        }
        
        [ContextMenu("Test: Buy 25000 Gold")]
        private void TestBuy25000()
        {
            SimulatePurchase("gold_25000");
        }
    }
    
    [Serializable]
    public class GoldPackage
    {
        [Tooltip("Google Play product ID")]
        public string productId;
        
        [Tooltip("Verilecek altın miktarı")]
        public int goldAmount;
        
        [Tooltip("USD fiyatı")]
        public float priceUSD;
        
        [Tooltip("Bonus yüzdesi (örn: 10 = %10 bonus)")]
        public int bonusPercent;
        
        public int TotalGold => goldAmount + (goldAmount * bonusPercent / 100);
    }
}

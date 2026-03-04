using System.Collections.Generic;
using UnityEngine;

namespace ScooterGame.Shop
{
    /// <summary>
    /// Oyun başladığında karaktere kuşanılmış aksesuarları yükler.
    /// Bu scripti GameManager veya benzeri bir bootstrap objesiyle kullanın.
    /// </summary>
    public class AccessoryManager : MonoBehaviour
    {
        public static AccessoryManager Instance { get; private set; }
        
        [Header("Referanslar")]
        [Tooltip("Aksesuar katalog referansı")]
        [SerializeField] private ShopCatalog shopCatalog;
        
        [Tooltip("Karakter aksesuar noktaları (runtime'da otomatik bulunur)")]
        [SerializeField] private CharacterAccessoryPoints characterAccessoryPoints;
        
        [Header("Ayarlar")]
        [Tooltip("Oyun başladığında otomatik olarak kuşanılmış aksesuarları yükle")]
        [SerializeField] private bool loadOnStart = true;
        
        [Tooltip("Karakter spawn olduğunda aksesuarları yeniden yükle")]
        [SerializeField] private bool reloadOnCharacterSpawn = true;
        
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
            // Catalog yoksa Resources'dan yükle
            if (shopCatalog == null)
            {
                shopCatalog = Resources.Load<ShopCatalog>("ShopCatalog");
            }
            
            // Event'lere abone ol
            if (ShopInventoryManager.Instance != null)
            {
                ShopInventoryManager.Instance.OnAccessoryEquipped += OnAccessoryEquippedFromShop;
            }
            
            if (loadOnStart)
            {
                // Biraz gecikme ile yükle - karakter hazır olsun
                Invoke(nameof(LoadAllEquippedAccessories), 0.1f);
            }
        }
        
        private void OnDestroy()
        {
            if (ShopInventoryManager.Instance != null)
            {
                ShopInventoryManager.Instance.OnAccessoryEquipped -= OnAccessoryEquippedFromShop;
            }
            
            if (Instance == this)
                Instance = null;
        }
        
        #region Public Methods
        
        /// <summary>
        /// Tüm kuşanılmış aksesuarları karaktere yükler
        /// </summary>
        public void LoadAllEquippedAccessories()
        {
            // Karakter noktalarını bul
            if (characterAccessoryPoints == null)
            {
                characterAccessoryPoints = CharacterAccessoryPoints.Instance;
                
                if (characterAccessoryPoints == null)
                {
                    characterAccessoryPoints = FindFirstObjectByType<CharacterAccessoryPoints>();
                }
            }
            
            if (characterAccessoryPoints == null)
            {
                Debug.LogWarning("[AccessoryManager] CharacterAccessoryPoints bulunamadı!");
                return;
            }
            
            if (ShopInventoryManager.Instance == null)
            {
                Debug.LogWarning("[AccessoryManager] ShopInventoryManager bulunamadı!");
                return;
            }
            
            // Tüm kuşanılmış aksesuarları al
            var equippedAccessories = ShopInventoryManager.Instance.GetAllEquippedAccessories();
            
            Debug.Log($"[AccessoryManager] {equippedAccessories.Count} kuşanılmış aksesuar yükleniyor...");
            
            foreach (var kvp in equippedAccessories)
            {
                AccessorySlot slot = kvp.Key;
                string itemId = kvp.Value;
                
                LoadAccessoryToSlot(slot, itemId);
            }
        }
        
        /// <summary>
        /// Belirli bir slota aksesuar yükler
        /// </summary>
        public void LoadAccessoryToSlot(AccessorySlot slot, string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return;
            
            ShopItemData itemData = GetItemData(itemId);
            if (itemData == null)
            {
                Debug.LogWarning($"[AccessoryManager] Item bulunamadı: {itemId}");
                return;
            }
            
            if (itemData.accessoryPrefab == null)
            {
                Debug.LogWarning($"[AccessoryManager] Item'ın prefab'ı yok: {itemId}");
                return;
            }
            
            if (characterAccessoryPoints != null)
            {
                characterAccessoryPoints.AttachAccessory(itemData);
            }
        }
        
        /// <summary>
        /// Karakter spawn olduğunda çağrılmalı
        /// </summary>
        public void OnCharacterSpawned(CharacterAccessoryPoints newCharacterPoints)
        {
            characterAccessoryPoints = newCharacterPoints;
            
            if (reloadOnCharacterSpawn)
            {
                LoadAllEquippedAccessories();
            }
        }
        
        /// <summary>
        /// Tüm aksesuarları kaldırır
        /// </summary>
        public void RemoveAllAccessories()
        {
            if (characterAccessoryPoints != null)
            {
                characterAccessoryPoints.RemoveAllAccessories();
            }
        }
        
        #endregion
        
        #region Private Methods
        
        private ShopItemData GetItemData(string itemId)
        {
            if (shopCatalog != null)
            {
                return shopCatalog.GetItemById(itemId);
            }
            
            return null;
        }
        
        private void OnAccessoryEquippedFromShop(AccessorySlot slot, string itemId)
        {
            // Bu event CharacterAccessoryPoints tarafından da dinleniyor
            // Burada ek işlemler yapılabilir (ses efekti, particle vb.)
            
            if (!string.IsNullOrEmpty(itemId))
            {
                Debug.Log($"[AccessoryManager] Aksesuar kuşanıldı: {itemId} -> {slot}");
            }
            else
            {
                Debug.Log($"[AccessoryManager] Aksesuar çıkarıldı: {slot}");
            }
        }
        
        #endregion
        
        #region Editor Helpers
        
#if UNITY_EDITOR
        [ContextMenu("Reload All Accessories")]
        private void EditorReloadAccessories()
        {
            LoadAllEquippedAccessories();
        }
        
        [ContextMenu("Clear All Accessories")]
        private void EditorClearAccessories()
        {
            RemoveAllAccessories();
        }
#endif
        
        #endregion
    }
}

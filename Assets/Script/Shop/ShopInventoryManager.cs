using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScooterGame.Shop
{
    /// <summary>
    /// Mağaza satın alımları ve envanter yönetimi
    /// PlayerPrefs kullanarak kalıcı veri saklar
    /// </summary>
    public class ShopInventoryManager : MonoBehaviour
    {
        private const string PURCHASED_ITEMS_KEY = "Shop_PurchasedItems";
        private const string GOLD_KEY = "Player_Gold";
        private const string EQUIPPED_SCISSOR_KEY = "Equipped_ScissorSound";
        private const string EQUIPPED_ENGINE_KEY = "Equipped_EngineSound";
        private const string EQUIPPED_HORN_KEY = "Equipped_HornSound";
        private const string EQUIPPED_VOICE_KEY = "Equipped_VoiceSound";
        private const string EQUIPPED_HEAD_KEY = "Equipped_Head";
        private const string EQUIPPED_BACK_KEY = "Equipped_Back";
        private const string EQUIPPED_LEFT_HAND_KEY = "Equipped_LeftHand";
        private const string EQUIPPED_RIGHT_HAND_KEY = "Equipped_RightHand";
        private const string POWERUP_COUNT_PREFIX = "PowerUp_Count_";
        
        public static ShopInventoryManager Instance { get; private set; }
        
        [Header("Başlangıç Altını")]
        [SerializeField] private int startingGold = 500000;
        
        private HashSet<string> _purchasedItems = new HashSet<string>();
        private Dictionary<string, int> _powerUpCounts = new Dictionary<string, int>();
        
        public event Action<int> OnGoldChanged;
        public event Action<string> OnItemPurchased;
        public event Action<ShopItemType, string> OnItemEquipped;
        public event Action<AccessorySlot, string> OnAccessoryEquipped;
        public event Action<string, int> OnPowerUpCountChanged;
        
        public int CurrentGold
        {
            get => PlayerPrefs.GetInt(GOLD_KEY, startingGold);
            private set
            {
                PlayerPrefs.SetInt(GOLD_KEY, value);
                PlayerPrefs.Save();
                OnGoldChanged?.Invoke(value);
            }
        }
        
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            LoadPurchasedItems();
            LoadPowerUpCounts();
        }
        
        #region Gold Management
        
        public void AddGold(int amount)
        {
            if (amount <= 0) return;
            CurrentGold += amount;
        }
        
        public bool SpendGold(int amount)
        {
            if (amount <= 0) return true;
            if (CurrentGold < amount) return false;
            
            CurrentGold -= amount;
            return true;
        }
        
        public bool CanAfford(int amount)
        {
            return CurrentGold >= amount;
        }
        
        #endregion
        
        #region Purchase System
        
        public bool IsItemPurchased(string itemId)
        {
            return _purchasedItems.Contains(itemId);
        }
        
        public bool PurchaseItem(ShopItemData item)
        {
            if (item == null) return false;
            
            // Zaten satın alınmış mı?
            if (IsItemPurchased(item.itemId))
            {
                Debug.Log($"[ShopInventory] {item.itemId} zaten satın alınmış.");
                return false;
            }
            
            // Yeterli altın var mı?
            if (!CanAfford(item.price))
            {
                Debug.Log($"[ShopInventory] Yetersiz altın: {CurrentGold} < {item.price}");
                return false;
            }
            
            // Satın al
            SpendGold(item.price);
            _purchasedItems.Add(item.itemId);
            SavePurchasedItems();
            
            // Güçlendirme ise envantere ekle
            if (item.GetTabCategory() == ShopTabCategory.PowerUps)
            {
                AddPowerUpToInventory(item.itemId, item.usageCount);
            }
            
            OnItemPurchased?.Invoke(item.itemId);
            Debug.Log($"[ShopInventory] {item.itemName} satın alındı! Kalan altın: {CurrentGold}");
            
            return true;
        }
        
        /// <summary>
        /// Güçlendirme satın al (tekrar satın alınabilir)
        /// </summary>
        public bool PurchasePowerUp(ShopItemData item)
        {
            if (item == null || item.GetTabCategory() != ShopTabCategory.PowerUps) return false;
            
            if (!CanAfford(item.price))
            {
                Debug.Log($"[ShopInventory] Yetersiz altın: {CurrentGold} < {item.price}");
                return false;
            }
            
            SpendGold(item.price);
            AddPowerUpToInventory(item.itemId, item.usageCount);
            
            Debug.Log($"[ShopInventory] {item.itemName} güçlendirmesi satın alındı! Kullanım: {GetPowerUpCount(item.itemId)}");
            return true;
        }
        
        #endregion
        
        #region Equipment System
        
        /// <summary>
        /// Slot bazlı equipped item alır (ses için)
        /// </summary>
        public string GetEquippedItem(ShopItemType type)
        {
            return type switch
            {
                ShopItemType.ScissorSound => PlayerPrefs.GetString(EQUIPPED_SCISSOR_KEY, "default_scissor"),
                ShopItemType.EngineSound => PlayerPrefs.GetString(EQUIPPED_ENGINE_KEY, "default_engine"),
                ShopItemType.HornSound => PlayerPrefs.GetString(EQUIPPED_HORN_KEY, "default_horn"),
                ShopItemType.VoiceSound => PlayerPrefs.GetString(EQUIPPED_VOICE_KEY, ""),
                _ => ""
            };
        }
        
        /// <summary>
        /// Aksesuar slot'una göre equipped item ID'sini alır
        /// </summary>
        public string GetEquippedAccessory(AccessorySlot slot)
        {
            string key = GetAccessorySlotKey(slot);
            return string.IsNullOrEmpty(key) ? "" : PlayerPrefs.GetString(key, "");
        }
        
        private string GetAccessorySlotKey(AccessorySlot slot)
        {
            return slot switch
            {
                AccessorySlot.Head => EQUIPPED_HEAD_KEY,
                AccessorySlot.Back => EQUIPPED_BACK_KEY,
                AccessorySlot.LeftHand => EQUIPPED_LEFT_HAND_KEY,
                AccessorySlot.RightHand => EQUIPPED_RIGHT_HAND_KEY,
                _ => ""
            };
        }
        
        public void EquipItem(ShopItemData item)
        {
            if (item == null) return;
            
            // Aksesuar mı kontrol et
            if (item.IsAccessory())
            {
                EquipAccessory(item);
                return;
            }
            
            // Ses item'ı için eski sistem
            string key = item.itemType switch
            {
                ShopItemType.ScissorSound => EQUIPPED_SCISSOR_KEY,
                ShopItemType.EngineSound => EQUIPPED_ENGINE_KEY,
                ShopItemType.HornSound => EQUIPPED_HORN_KEY,
                ShopItemType.VoiceSound => EQUIPPED_VOICE_KEY,
                _ => ""
            };
            
            if (string.IsNullOrEmpty(key)) return;
            
            PlayerPrefs.SetString(key, item.itemId);
            PlayerPrefs.Save();
            
            OnItemEquipped?.Invoke(item.itemType, item.itemId);
            Debug.Log($"[ShopInventory] {item.itemName} kuşanıldı.");
        }
        
        /// <summary>
        /// Aksesuar kuşan - aynı slot'taki diğer aksesuar otomatik çıkarılır
        /// </summary>
        public void EquipAccessory(ShopItemData item)
        {
            if (item == null || !item.IsAccessory()) return;
            
            AccessorySlot slot = item.GetAccessorySlot();
            string key = GetAccessorySlotKey(slot);
            
            if (string.IsNullOrEmpty(key)) return;
            
            // Mevcut equipped item'ı kaldır (aynı slot)
            string previousItemId = PlayerPrefs.GetString(key, "");
            
            // Yeni item'ı kuşan
            PlayerPrefs.SetString(key, item.itemId);
            PlayerPrefs.Save();
            
            OnAccessoryEquipped?.Invoke(slot, item.itemId);
            OnItemEquipped?.Invoke(item.itemType, item.itemId);
            
            Debug.Log($"[ShopInventory] Aksesuar kuşanıldı: {item.itemName} (Slot: {slot})");
            
            if (!string.IsNullOrEmpty(previousItemId) && previousItemId != item.itemId)
            {
                Debug.Log($"[ShopInventory] Önceki aksesuar çıkarıldı: {previousItemId}");
            }
        }
        
        /// <summary>
        /// Aksesuar çıkar
        /// </summary>
        public void UnequipAccessory(AccessorySlot slot)
        {
            string key = GetAccessorySlotKey(slot);
            if (string.IsNullOrEmpty(key)) return;
            
            string previousItemId = PlayerPrefs.GetString(key, "");
            PlayerPrefs.SetString(key, "");
            PlayerPrefs.Save();
            
            OnAccessoryEquipped?.Invoke(slot, "");
            
            if (!string.IsNullOrEmpty(previousItemId))
            {
                Debug.Log($"[ShopInventory] Aksesuar çıkarıldı: {previousItemId} (Slot: {slot})");
            }
        }
        
        public bool IsItemEquipped(ShopItemData item)
        {
            if (item == null) return false;
            
            // Aksesuar mı?
            if (item.IsAccessory())
            {
                return GetEquippedAccessory(item.GetAccessorySlot()) == item.itemId;
            }
            
            // Ses item'ı
            return GetEquippedItem(item.itemType) == item.itemId;
        }
        
        /// <summary>
        /// Tüm kuşanılmış aksesuar ID'lerini döndürür
        /// </summary>
        public Dictionary<AccessorySlot, string> GetAllEquippedAccessories()
        {
            var result = new Dictionary<AccessorySlot, string>();
            
            foreach (AccessorySlot slot in System.Enum.GetValues(typeof(AccessorySlot)))
            {
                if (slot == AccessorySlot.None) continue;
                
                string itemId = GetEquippedAccessory(slot);
                if (!string.IsNullOrEmpty(itemId))
                {
                    result[slot] = itemId;
                }
            }
            
            return result;
        }
        
        #endregion
        
        #region PowerUp Inventory
        
        public void AddPowerUpToInventory(string itemId, int count = 1)
        {
            if (!_powerUpCounts.ContainsKey(itemId))
                _powerUpCounts[itemId] = 0;
            
            _powerUpCounts[itemId] += count;
            SavePowerUpCounts();
            
            OnPowerUpCountChanged?.Invoke(itemId, _powerUpCounts[itemId]);
        }
        
        public int GetPowerUpCount(string itemId)
        {
            return _powerUpCounts.TryGetValue(itemId, out int count) ? count : 0;
        }
        
        public bool UsePowerUp(string itemId)
        {
            if (!_powerUpCounts.TryGetValue(itemId, out int count) || count <= 0)
                return false;
            
            _powerUpCounts[itemId]--;
            SavePowerUpCounts();
            
            OnPowerUpCountChanged?.Invoke(itemId, _powerUpCounts[itemId]);
            return true;
        }
        
        #endregion
        
        #region Persistence
        
        private void LoadPurchasedItems()
        {
            _purchasedItems.Clear();
            string saved = PlayerPrefs.GetString(PURCHASED_ITEMS_KEY, "");
            
            if (!string.IsNullOrEmpty(saved))
            {
                string[] items = saved.Split(',');
                foreach (var item in items)
                {
                    if (!string.IsNullOrEmpty(item))
                        _purchasedItems.Add(item);
                }
            }
            
            Debug.Log($"[ShopInventory] {_purchasedItems.Count} satın alınmış ürün yüklendi.");
        }
        
        private void SavePurchasedItems()
        {
            string data = string.Join(",", _purchasedItems);
            PlayerPrefs.SetString(PURCHASED_ITEMS_KEY, data);
            PlayerPrefs.Save();
        }
        
        private void LoadPowerUpCounts()
        {
            _powerUpCounts.Clear();
            
            // Bilinen güçlendirme ID'lerini kontrol et
            string[] knownPowerUps = { "shield_boost", "gold_multiplier", "magnet_duration" };
            
            foreach (var id in knownPowerUps)
            {
                int count = PlayerPrefs.GetInt(POWERUP_COUNT_PREFIX + id, 0);
                if (count > 0)
                    _powerUpCounts[id] = count;
            }
        }
        
        private void SavePowerUpCounts()
        {
            foreach (var kvp in _powerUpCounts)
            {
                PlayerPrefs.SetInt(POWERUP_COUNT_PREFIX + kvp.Key, kvp.Value);
            }
            PlayerPrefs.Save();
        }
        
        #endregion
        
        #region Debug
        
        [ContextMenu("Reset All Data")]
        public void ResetAllData()
        {
            PlayerPrefs.DeleteKey(PURCHASED_ITEMS_KEY);
            PlayerPrefs.DeleteKey(GOLD_KEY);
            PlayerPrefs.DeleteKey(EQUIPPED_SCISSOR_KEY);
            PlayerPrefs.DeleteKey(EQUIPPED_ENGINE_KEY);
            PlayerPrefs.DeleteKey(EQUIPPED_HORN_KEY);
            PlayerPrefs.DeleteKey(EQUIPPED_HEAD_KEY);
            PlayerPrefs.DeleteKey(EQUIPPED_BACK_KEY);
            PlayerPrefs.DeleteKey(EQUIPPED_LEFT_HAND_KEY);
            PlayerPrefs.DeleteKey(EQUIPPED_RIGHT_HAND_KEY);
            
            foreach (var kvp in _powerUpCounts)
            {
                PlayerPrefs.DeleteKey(POWERUP_COUNT_PREFIX + kvp.Key);
            }
            
            _purchasedItems.Clear();
            _powerUpCounts.Clear();
            
            PlayerPrefs.Save();
            Debug.Log("[ShopInventory] Tüm veriler sıfırlandı.");
        }
        
        [ContextMenu("Add 1000 Gold (Debug)")]
        public void DebugAddGold()
        {
            AddGold(1000);
        }
        
        #endregion
    }
}

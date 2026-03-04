using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScooterGame.Shop
{
    /// <summary>
    /// Oyun içi kullanılabilir güçlendirmeler yöneticisi
    /// Mağazadan satın alınan güçlendirmeler burada kullanılır
    /// </summary>
    public class ConsumablePowerUpManager : MonoBehaviour
    {
        public static ConsumablePowerUpManager Instance { get; private set; }
        
        [Header("Referanslar")]
        [SerializeField] private ShopCatalog shopCatalog;
        [SerializeField] private PowerupManager powerupManager;
        
        [Header("Güçlendirme Ayarları")]
        [SerializeField] private float baseShieldDuration = 12f;
        [SerializeField] private float baseMagnetDuration = 8f;
        [SerializeField] private float baseGoldMultiplier = 1f;
        
        // Aktif güçlendirmeler
        private float _shieldBoostMultiplier = 1f;
        private float _goldMultiplierBoost = 1f;
        private float _magnetDurationBoost = 1f;
        
        public float ShieldDurationMultiplier => _shieldBoostMultiplier;
        public float GoldMultiplier => _goldMultiplierBoost;
        public float MagnetDurationMultiplier => _magnetDurationBoost;
        
        public event Action<string, float> OnPowerUpActivated;
        public event Action<string> OnPowerUpExpired;
        
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            powerupManager = powerupManager ?? FindFirstObjectByType<PowerupManager>();
        }
        
        /// <summary>
        /// Kalkan güçlendirmesini kullan
        /// </summary>
        public bool UseShieldBoost()
        {
            var item = GetPowerUpItem("shield_boost");
            if (item == null) return false;
            
            if (!ShopInventoryManager.Instance.UsePowerUp(item.itemId))
            {
                Debug.Log("[ConsumablePowerUp] Kalkan güçlendirmesi yok!");
                return false;
            }
            
            // Kalkan süresini artır
            float boostedDuration = baseShieldDuration * (1f + item.powerUpValue);
            
            if (powerupManager != null)
            {
                powerupManager.ActivatePowerup(PowerupType.Shield, boostedDuration, 0f, 1);
            }
            
            OnPowerUpActivated?.Invoke(item.itemId, boostedDuration);
            Debug.Log($"[ConsumablePowerUp] Kalkan aktif! Süre: {boostedDuration}s");
            
            return true;
        }
        
        /// <summary>
        /// Altın çarpanı güçlendirmesini kullan
        /// </summary>
        public bool UseGoldMultiplier()
        {
            var item = GetPowerUpItem("gold_multiplier");
            if (item == null) return false;
            
            if (!ShopInventoryManager.Instance.UsePowerUp(item.itemId))
            {
                Debug.Log("[ConsumablePowerUp] Altın çarpanı güçlendirmesi yok!");
                return false;
            }
            
            // Altın çarpanını aktive et
            _goldMultiplierBoost = item.powerUpValue;
            
            // 30 saniye sonra sıfırla
            CancelInvoke(nameof(ResetGoldMultiplier));
            Invoke(nameof(ResetGoldMultiplier), 30f);
            
            OnPowerUpActivated?.Invoke(item.itemId, item.powerUpValue);
            Debug.Log($"[ConsumablePowerUp] Altın çarpanı aktif! x{item.powerUpValue}");
            
            return true;
        }
        
        /// <summary>
        /// Mıknatıs süresi güçlendirmesini kullan
        /// </summary>
        public bool UseMagnetDuration()
        {
            var item = GetPowerUpItem("magnet_duration");
            if (item == null) return false;
            
            if (!ShopInventoryManager.Instance.UsePowerUp(item.itemId))
            {
                Debug.Log("[ConsumablePowerUp] Mıknatıs güçlendirmesi yok!");
                return false;
            }
            
            // Mıknatıs süresini artır
            float boostedDuration = baseMagnetDuration + item.powerUpValue;
            
            if (powerupManager != null)
            {
                powerupManager.ActivatePowerup(PowerupType.Magnet, boostedDuration);
            }
            
            OnPowerUpActivated?.Invoke(item.itemId, boostedDuration);
            Debug.Log($"[ConsumablePowerUp] Mıknatıs aktif! Süre: {boostedDuration}s");
            
            return true;
        }
        
        /// <summary>
        /// ID ile güçlendirme kullan
        /// </summary>
        public bool UsePowerUp(string itemId)
        {
            return itemId switch
            {
                "shield_boost" => UseShieldBoost(),
                "gold_multiplier" => UseGoldMultiplier(),
                "magnet_duration" => UseMagnetDuration(),
                _ => false
            };
        }
        
        /// <summary>
        /// Güçlendirme sayısını al
        /// </summary>
        public int GetPowerUpCount(string itemId)
        {
            if (ShopInventoryManager.Instance == null) return 0;
            return ShopInventoryManager.Instance.GetPowerUpCount(itemId);
        }
        
        private ShopItemData GetPowerUpItem(string itemId)
        {
            if (shopCatalog == null)
            {
                shopCatalog = Resources.Load<ShopCatalog>("ShopCatalog");
            }
            return shopCatalog?.GetItemById(itemId);
        }
        
        private void ResetGoldMultiplier()
        {
            _goldMultiplierBoost = 1f;
            OnPowerUpExpired?.Invoke("gold_multiplier");
            Debug.Log("[ConsumablePowerUp] Altın çarpanı sona erdi.");
        }
        
        /// <summary>
        /// Altın toplama için çarpan uygula
        /// </summary>
        public int ApplyGoldMultiplier(int baseGold)
        {
            return Mathf.RoundToInt(baseGold * _goldMultiplierBoost);
        }
    }
}

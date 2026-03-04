using UnityEngine;
using System;
using System.Collections.Generic;

namespace ScooterGame.Shop
{
    /// <summary>
    /// Motor/araç bazlı aksesuar offset override'ları.
    /// Bu component'i ScooterRider veya motor prefab'ına ekleyin ve
    /// her motor için özel aksesuar pozisyonlarını ayarlayın.
    /// </summary>
    [Serializable]
    public class SlotOffsetOverride
    {
        [Tooltip("Bu override hangi slot için?")]
        public AccessorySlot slot;
        
        [Tooltip("Bu slot için override aktif mi?")]
        public bool enabled = true;
        
        [Tooltip("Pozisyon offset'i (varsayılanı geçersiz kılar)")]
        public Vector3 positionOffset = Vector3.zero;
        
        [Tooltip("Rotasyon offset'i (Euler açıları, varsayılanı geçersiz kılar)")]
        public Vector3 rotationOffset = Vector3.zero;
        
        [Tooltip("Ölçek çarpanı (varsayılanı geçersiz kılar)")]
        public Vector3 scaleMultiplier = Vector3.one;
        
        [Tooltip("Varsayılan değerlere ekleme yap (true) veya tamamen değiştir (false)")]
        public bool additive = false;
    }
    
    /// <summary>
    /// Belirli bir aksesuar item'ı için override
    /// </summary>
    [Serializable]
    public class ItemOffsetOverride
    {
        [Tooltip("Bu override hangi aksesuar ID'si için? (boş bırakılırsa tüm slot aksesuarlarına uygulanır)")]
        public string itemId;
        
        [Tooltip("Bu item için override aktif mi?")]
        public bool enabled = true;
        
        [Tooltip("Pozisyon offset'i")]
        public Vector3 positionOffset = Vector3.zero;
        
        [Tooltip("Rotasyon offset'i (Euler açıları)")]
        public Vector3 rotationOffset = Vector3.zero;
        
        [Tooltip("Ölçek çarpanı")]
        public Vector3 scaleMultiplier = Vector3.one;
        
        [Tooltip("Varsayılan değerlere ekleme yap (true) veya tamamen değiştir (false)")]
        public bool additive = true;
    }
    
    /// <summary>
    /// Motor/araç prefab'ına eklenen component.
    /// Her motor için aksesuar pozisyonlarını özelleştirmenizi sağlar.
    /// </summary>
    public class AccessoryOffsetOverride : MonoBehaviour
    {
        [Header("Slot Bazlı Override'lar")]
        [Tooltip("Her slot için genel override ayarları")]
        [SerializeField] private List<SlotOffsetOverride> slotOverrides = new List<SlotOffsetOverride>();
        
        [Header("Özel Item Override'ları")]
        [Tooltip("Belirli aksesuarlar için özel override'lar (slot override'larından öncelikli)")]
        [SerializeField] private List<ItemOffsetOverride> itemOverrides = new List<ItemOffsetOverride>();
        
        /// <summary>
        /// Belirli bir slot için override var mı?
        /// </summary>
        public bool HasSlotOverride(AccessorySlot slot)
        {
            return slotOverrides.Exists(o => o.enabled && o.slot == slot);
        }
        
        /// <summary>
        /// Belirli bir item ID için override var mı?
        /// </summary>
        public bool HasItemOverride(string itemId)
        {
            return !string.IsNullOrEmpty(itemId) && 
                   itemOverrides.Exists(o => o.enabled && o.itemId == itemId);
        }
        
        /// <summary>
        /// Aksesuar için nihai offset değerlerini hesaplar.
        /// Öncelik: ItemOverride > SlotOverride > ShopItemData varsayılanları
        /// </summary>
        public void GetFinalOffsets(
            ShopItemData itemData,
            out Vector3 position,
            out Vector3 rotation,
            out Vector3 scale)
        {
            // Varsayılan değerler
            position = itemData.positionOffset;
            rotation = itemData.rotationOffset;
            scale = itemData.scaleMultiplier;
            
            AccessorySlot slot = itemData.GetAccessorySlot();
            
            // Önce slot override'ını kontrol et
            SlotOffsetOverride slotOverride = slotOverrides.Find(o => o.enabled && o.slot == slot);
            if (slotOverride != null)
            {
                if (slotOverride.additive)
                {
                    position += slotOverride.positionOffset;
                    rotation += slotOverride.rotationOffset;
                    scale = Vector3.Scale(scale, slotOverride.scaleMultiplier);
                }
                else
                {
                    position = slotOverride.positionOffset;
                    rotation = slotOverride.rotationOffset;
                    scale = slotOverride.scaleMultiplier;
                }
            }
            
            // Sonra item override'ını kontrol et (daha yüksek öncelik)
            ItemOffsetOverride itemOverride = itemOverrides.Find(
                o => o.enabled && o.itemId == itemData.itemId);
            if (itemOverride != null)
            {
                if (itemOverride.additive)
                {
                    position += itemOverride.positionOffset;
                    rotation += itemOverride.rotationOffset;
                    scale = Vector3.Scale(scale, itemOverride.scaleMultiplier);
                }
                else
                {
                    position = itemOverride.positionOffset;
                    rotation = itemOverride.rotationOffset;
                    scale = itemOverride.scaleMultiplier;
                }
            }
        }
        
        /// <summary>
        /// Editor'da kolayca ayar yapmak için varsayılan slot override'larını oluşturur
        /// </summary>
        [ContextMenu("Tüm Slotlar İçin Varsayılan Override Oluştur")]
        public void CreateDefaultSlotOverrides()
        {
            slotOverrides.Clear();
            
            foreach (AccessorySlot slot in Enum.GetValues(typeof(AccessorySlot)))
            {
                if (slot == AccessorySlot.None) continue;
                
                slotOverrides.Add(new SlotOffsetOverride
                {
                    slot = slot,
                    enabled = false, // Varsayılan olarak devre dışı
                    positionOffset = Vector3.zero,
                    rotationOffset = Vector3.zero,
                    scaleMultiplier = Vector3.one,
                    additive = true
                });
            }
            
            Debug.Log($"[AccessoryOffsetOverride] {slotOverrides.Count} slot için varsayılan override oluşturuldu.");
        }
        
#if UNITY_EDITOR
        private void OnValidate()
        {
            // Slot override'larının benzersiz olduğundan emin ol
            HashSet<AccessorySlot> seenSlots = new HashSet<AccessorySlot>();
            for (int i = slotOverrides.Count - 1; i >= 0; i--)
            {
                if (seenSlots.Contains(slotOverrides[i].slot))
                {
                    Debug.LogWarning($"[AccessoryOffsetOverride] Duplicate slot override kaldırıldı: {slotOverrides[i].slot}");
                    slotOverrides.RemoveAt(i);
                }
                else
                {
                    seenSlots.Add(slotOverrides[i].slot);
                }
            }
        }
#endif
    }
}

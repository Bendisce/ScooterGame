using UnityEngine;
using ScooterGame.Memes;

namespace ScooterGame.Shop
{
    /// <summary>
    /// Mağaza ürünü için ScriptableObject veri yapısı
    /// </summary>
    [CreateAssetMenu(fileName = "NewShopItem", menuName = "ScooterGame/Shop Item")]
    public class ShopItemData : ScriptableObject
    {
        [Header("Temel Bilgiler")]
        [Tooltip("Ürün benzersiz ID'si")]
        public string itemId;
        
        [Tooltip("Ürün adı")]
        public string itemName;
        
        [Tooltip("Ürün açıklaması")]
        [TextArea(2, 4)]
        public string description;
        
        [Tooltip("Ürün ikonu")]
        public Sprite icon;
        
        [Header("Kategori")]
        [Tooltip("Ürün tipi")]
        public ShopItemType itemType;
        
        [Header("Fiyatlandırma")]
        [Tooltip("Satın alma fiyatı (altın)")]
        public int price = 100;
        
        [Tooltip("Bu ürün varsayılan olarak açık mı?")]
        public bool isDefaultUnlocked;
        
        [Header("Ses Ayarları (Ses Ürünleri İçin)")]
        [Tooltip("Ses klibi")]
        public AudioClip audioClip;
        
        [Tooltip("Resources klasöründeki ses dosyası yolu (audioClip boşsa buradan yüklenir)")]
        public string audioResourcePath;
        
        /// <summary>
        /// AudioClip'i döndürür. audioClip boşsa audioResourcePath'ten yüklemeyi dener.
        /// </summary>
        public AudioClip GetAudioClip()
        {
            if (audioClip != null) return audioClip;
            
            if (!string.IsNullOrEmpty(audioResourcePath))
            {
                audioClip = Resources.Load<AudioClip>(audioResourcePath);
                if (audioClip != null)
                {
                    Debug.Log($"[ShopItemData] Audio yüklendi: {audioResourcePath}");
                }
            }
            
            return audioClip;
        }
        
        [Header("Güçlendirme Ayarları")]
        [Tooltip("Güçlendirme değeri (çarpan veya süre artışı)")]
        public float powerUpValue = 1f;
        
        [Tooltip("Güçlendirme kullanım sayısı")]
        public int usageCount = 1;
        
        [Header("Aksesuar Ayarları")]
        [Tooltip("Aksesuar prefab'ı")]
        public GameObject accessoryPrefab;
        
        [Tooltip("Aksesuar bağlanacak kemik/nokta adı (opsiyonel, slot'tan otomatik belirlenir)")]
        public string attachPointName;
        
        [Tooltip("Prefab'ın lokal pozisyon offset'i")]
        public Vector3 positionOffset;
        
        [Tooltip("Prefab'ın lokal rotasyon offset'i (Euler açıları)")]
        public Vector3 rotationOffset;
        
        [Tooltip("Prefab'ın lokal ölçek çarpanı")]
        public Vector3 scaleMultiplier = Vector3.one;
        
        [Header("Meme Ayarları")]
        [Tooltip("Meme popup verisi (MemePopup tipi için)")]
        public MemeData memeData;
        
        [Tooltip("Meme dil/bölge kategorisi")]
        public MemeCategory memeCategory = MemeCategory.Turkish;
        
        /// <summary>
        /// Bu aksesuar hangi slot'a ait?
        /// </summary>
        public AccessorySlot GetAccessorySlot()
        {
            return itemType switch
            {
                ShopItemType.Helmet => AccessorySlot.Head,
                ShopItemType.Cape => AccessorySlot.Back,
                ShopItemType.Bag => AccessorySlot.Back,
                ShopItemType.Shield => AccessorySlot.LeftHand,
                ShopItemType.Sword => AccessorySlot.RightHand,
                ShopItemType.Axe => AccessorySlot.RightHand,
                _ => AccessorySlot.None
            };
        }
        
        /// <summary>
        /// Bu ürün bir aksesuar mı?
        /// </summary>
        public bool IsAccessory()
        {
            return GetAccessorySlot() != AccessorySlot.None;
        }
        
        /// <summary>
        /// Bu ürün hangi sekme kategorisine ait?
        /// </summary>
        public ShopTabCategory GetTabCategory()
        {
            return itemType switch
            {
                ShopItemType.ScissorSound => ShopTabCategory.Sounds,
                ShopItemType.EngineSound => ShopTabCategory.Sounds,
                ShopItemType.HornSound => ShopTabCategory.Sounds,
                ShopItemType.VoiceSound => ShopTabCategory.Sounds,
                ShopItemType.ShuffleMode => ShopTabCategory.Sounds, // Rastgele ses çalar
                ShopItemType.Helmet => ShopTabCategory.Accessories,
                ShopItemType.Cape => ShopTabCategory.Accessories,
                ShopItemType.Bag => ShopTabCategory.Accessories,
                ShopItemType.Shield => ShopTabCategory.Accessories,
                ShopItemType.Sword => ShopTabCategory.Accessories,
                ShopItemType.Axe => ShopTabCategory.Accessories,
                ShopItemType.ShieldBoost => ShopTabCategory.PowerUps,
                ShopItemType.GoldMultiplier => ShopTabCategory.PowerUps,
                ShopItemType.MagnetDuration => ShopTabCategory.PowerUps,
                ShopItemType.MemePopup => ShopTabCategory.Memes,
                _ => ShopTabCategory.Sounds
            };
        }
    }
}

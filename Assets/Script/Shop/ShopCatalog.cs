using System.Collections.Generic;
using UnityEngine;

namespace ScooterGame.Shop
{
    /// <summary>
    /// Tüm mağaza ürünlerini içeren kütüphane
    /// </summary>
    [CreateAssetMenu(fileName = "ShopCatalog", menuName = "ScooterGame/Shop Catalog")]
    public class ShopCatalog : ScriptableObject
    {
        [Header("Sesler")]
        [SerializeField] private List<ShopItemData> soundItems = new List<ShopItemData>();
        
        [Header("Aksesuarlar")]
        [SerializeField] private List<ShopItemData> accessoryItems = new List<ShopItemData>();
        
        [Header("Güçlendirmeler")]
        [SerializeField] private List<ShopItemData> powerUpItems = new List<ShopItemData>();
        
        [Header("Meme'ler")]
        [SerializeField] private List<ShopItemData> memeItems = new List<ShopItemData>();
        
        public IReadOnlyList<ShopItemData> SoundItems => soundItems;
        public IReadOnlyList<ShopItemData> AccessoryItems => accessoryItems;
        public IReadOnlyList<ShopItemData> PowerUpItems => powerUpItems;
        public IReadOnlyList<ShopItemData> MemeItems => memeItems;
        
        /// <summary>
        /// Belirli kategorideki ürünleri döndür
        /// </summary>
        public IReadOnlyList<ShopItemData> GetItemsByCategory(ShopTabCategory category)
        {
            return category switch
            {
                ShopTabCategory.Sounds => soundItems,
                ShopTabCategory.Accessories => accessoryItems,
                ShopTabCategory.PowerUps => powerUpItems,
                ShopTabCategory.Memes => memeItems,
                _ => soundItems
            };
        }
        
        /// <summary>
        /// Meme kategorisine göre filtrelenmiş meme'leri döndür
        /// </summary>
        public List<ShopItemData> GetMemesByCategory(MemeCategory memeCategory)
        {
            var filtered = new List<ShopItemData>();
            foreach (var item in memeItems)
            {
                if (item != null && item.memeCategory == memeCategory)
                    filtered.Add(item);
            }
            return filtered;
        }
        
        /// <summary>
        /// ID ile ürün bul
        /// </summary>
        public ShopItemData GetItemById(string itemId)
        {
            foreach (var item in soundItems)
                if (item != null && item.itemId == itemId) return item;
            
            foreach (var item in accessoryItems)
                if (item != null && item.itemId == itemId) return item;
            
            foreach (var item in powerUpItems)
                if (item != null && item.itemId == itemId) return item;
            
            foreach (var item in memeItems)
                if (item != null && item.itemId == itemId) return item;
            
            return null;
        }
        
        /// <summary>
        /// Tüm ürünleri döndür
        /// </summary>
        public IEnumerable<ShopItemData> GetAllItems()
        {
            foreach (var item in soundItems)
                if (item != null) yield return item;
            
            foreach (var item in accessoryItems)
                if (item != null) yield return item;
            
            foreach (var item in powerUpItems)
                if (item != null) yield return item;
            
            foreach (var item in memeItems)
                if (item != null) yield return item;
        }
        
        /// <summary>
        /// Belirli tipteki ürünleri döndür
        /// </summary>
        public IEnumerable<ShopItemData> GetItemsByType(ShopItemType type)
        {
            foreach (var item in GetAllItems())
            {
                if (item.itemType == type)
                    yield return item;
            }
        }
    }
}

using UnityEngine;
using UnityEditor;
using ScooterGame.Data;
using ScooterGame.Shop;
using System.Collections.Generic;

/// <summary>
/// Fiyatları güncellemek için Editor aracı.
/// Makas kolay olduğu için fiyatlar yükseltildi.
/// </summary>
public class PriceUpdater : EditorWindow
{
    [MenuItem("Tools/Economy/Update All Prices")]
    public static void UpdateAllPrices()
    {
        UpdateScooterPrices();
        UpdateShopItemPrices();
        AssetDatabase.SaveAssets();
        Debug.Log("[PriceUpdater] All prices updated!");
    }
    
    [MenuItem("Tools/Economy/Update Scooter Prices")]
    public static void UpdateScooterPrices()
    {
        // Find all ScooterData assets
        string[] guids = AssetDatabase.FindAssets("t:ScooterData");
        int count = 0;
        
        // Price tiers based on scooter name or index
        // Base prices: 5000, 15000, 25000, 40000, 60000
        int[] priceTiers = { 5000, 15000, 25000, 40000, 60000, 80000, 100000 };
        
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ScooterData data = AssetDatabase.LoadAssetAtPath<ScooterData>(path);
            
            if (data == null) continue;
            
            // Assign price based on index or stats
            int tierIndex = Mathf.Min(count, priceTiers.Length - 1);
            
            // First scooter is free (default unlock)
            if (count == 0)
            {
                data.basePrice = 0; // Free starter
            }
            else
            {
                data.basePrice = priceTiers[tierIndex];
            }
            
            // Update upgrade cost
            data.upgradeCostPerLevel = 1500; // 1500 per level
            
            EditorUtility.SetDirty(data);
            count++;
            
            Debug.Log($"[PriceUpdater] {data.scooterName}: {data.basePrice} altın, upgrade: {data.upgradeCostPerLevel}/level");
        }
        
        Debug.Log($"[PriceUpdater] Updated {count} scooters");
    }
    
    [MenuItem("Tools/Economy/Update Shop Item Prices")]
    public static void UpdateShopItemPrices()
    {
        // Find all ShopItemData assets
        string[] guids = AssetDatabase.FindAssets("t:ShopItemData");
        int count = 0;
        
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ShopItemData data = AssetDatabase.LoadAssetAtPath<ShopItemData>(path);
            
            if (data == null) continue;
            
            // Price based on item type
            int newPrice = GetPriceForItemType(data);
            data.price = newPrice;
            
            EditorUtility.SetDirty(data);
            count++;
            
            Debug.Log($"[PriceUpdater] {data.itemName}: {data.price} altın");
        }
        
        Debug.Log($"[PriceUpdater] Updated {count} shop items");
    }
    
    private static int GetPriceForItemType(ShopItemData item)
    {
        // Default unlocked items are free
        if (item.isDefaultUnlocked) return 0;
        
        switch (item.itemType)
        {
            case ShopItemType.MemePopup:
                // Meme prices: 1000-3000
                return Random.Range(1, 4) * 1000;
                
            case ShopItemType.ScissorSound:
                return 2000;
                
            case ShopItemType.EngineSound:
                return 3000;
                
            case ShopItemType.HornSound:
                return 1500;
                
            case ShopItemType.VoiceSound:
                return 2500;
                
            case ShopItemType.Helmet:
            case ShopItemType.Cape:
            case ShopItemType.Bag:
            case ShopItemType.Shield:
            case ShopItemType.Sword:
            case ShopItemType.Axe:
                // Accessories: 3000-8000
                return Random.Range(3, 9) * 1000;
                
            case ShopItemType.ShieldBoost:
            case ShopItemType.GoldMultiplier:
            case ShopItemType.MagnetDuration:
                // Consumables cheaper
                return 500;
                
            default:
                return 2000;
        }
    }
    
    [MenuItem("Tools/Economy/Show Price Summary")]
    public static void ShowPriceSummary()
    {
        Debug.Log("=== PRICE SUMMARY ===");
        
        // Scooters
        string[] scooterGuids = AssetDatabase.FindAssets("t:ScooterData");
        Debug.Log($"\n--- SCOOTERS ({scooterGuids.Length}) ---");
        foreach (string guid in scooterGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ScooterData data = AssetDatabase.LoadAssetAtPath<ScooterData>(path);
            if (data != null)
            {
                Debug.Log($"  {data.scooterName}: {data.basePrice:N0} altın");
            }
        }
        
        // Shop Items
        string[] itemGuids = AssetDatabase.FindAssets("t:ShopItemData");
        Debug.Log($"\n--- SHOP ITEMS ({itemGuids.Length}) ---");
        foreach (string guid in itemGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ShopItemData data = AssetDatabase.LoadAssetAtPath<ShopItemData>(path);
            if (data != null)
            {
                Debug.Log($"  [{data.itemType}] {data.itemName}: {data.price:N0} altın");
            }
        }
    }
}

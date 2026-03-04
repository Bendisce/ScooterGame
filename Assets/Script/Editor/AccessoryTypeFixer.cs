using UnityEditor;
using UnityEngine;
using ScooterGame.Shop;

/// <summary>
/// Aksesuar itemlarının tiplerini otomatik düzelten editor scripti
/// </summary>
public class AccessoryTypeFixer : Editor
{
    [MenuItem("ScooterGame/Shop/Fix Accessory Types")]
    public static void FixAccessoryTypes()
    {
        string folderPath = "Assets/Resources/Shop";
        string[] guids = AssetDatabase.FindAssets("t:ShopItemData", new[] { folderPath });
        
        int fixedCount = 0;
        
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ShopItemData item = AssetDatabase.LoadAssetAtPath<ShopItemData>(path);
            
            if (item == null) continue;
            
            string id = item.itemId.ToLower();
            
            // PowerUp'ları atla
            if (id.Contains("gold_multiplier") || id.Contains("magnet_duration") || id.Contains("shield_boost"))
            {
                continue;
            }
            
            // Aksesuar mı kontrol et (eski tip 3 = Accessory idi)
            string name = item.itemName.ToLower();
            ShopItemType newType = item.itemType;
            bool needsFix = false;
            
            // Kask tipleri
            if (id.Contains("helmet") || name.Contains("kask") || id.Contains("cone"))
            {
                if (item.itemType != ShopItemType.Helmet)
                {
                    newType = ShopItemType.Helmet;
                    needsFix = true;
                }
            }
            // Pelerin/Cape tipleri
            else if (id.Contains("cape") || name.Contains("pelerin") || id.Contains("scarf"))
            {
                if (item.itemType != ShopItemType.Cape)
                {
                    newType = ShopItemType.Cape;
                    needsFix = true;
                }
            }
            // Çanta tipleri
            else if (id.Contains("backpack") || id.Contains("bag") || name.Contains("çanta"))
            {
                if (item.itemType != ShopItemType.Bag)
                {
                    newType = ShopItemType.Bag;
                    needsFix = true;
                }
            }
            // Kalkan tipleri
            else if (id.Contains("shield") || name.Contains("kalkan"))
            {
                if (item.itemType != ShopItemType.Shield)
                {
                    newType = ShopItemType.Shield;
                    needsFix = true;
                }
            }
            // Kılıç tipleri
            else if (id.Contains("sword") || name.Contains("kılıç"))
            {
                if (item.itemType != ShopItemType.Sword)
                {
                    newType = ShopItemType.Sword;
                    needsFix = true;
                }
            }
            // Balta tipleri
            else if (id.Contains("axe") || name.Contains("balta"))
            {
                if (item.itemType != ShopItemType.Axe)
                {
                    newType = ShopItemType.Axe;
                    needsFix = true;
                }
            }
            // Gözlük -> Kask olarak say
            else if (id.Contains("glasses") || name.Contains("gözlük"))
            {
                if (item.itemType != ShopItemType.Helmet)
                {
                    newType = ShopItemType.Helmet;
                    needsFix = true;
                }
            }
            // Bottom (etek/alt) -> Pelerin olarak say
            else if (id.Contains("bottom"))
            {
                if (item.itemType != ShopItemType.Cape)
                {
                    newType = ShopItemType.Cape;
                    needsFix = true;
                }
            }
            
            if (needsFix)
            {
                Undo.RecordObject(item, "Fix Accessory Type");
                item.itemType = newType;
                EditorUtility.SetDirty(item);
                fixedCount++;
                Debug.Log($"[AccessoryTypeFixer] {item.itemId}: {item.itemType} -> {newType}");
            }
        }
        
        if (fixedCount > 0)
        {
            AssetDatabase.SaveAssets();
            Debug.Log($"[AccessoryTypeFixer] {fixedCount} aksesuar tipi düzeltildi.");
        }
        else
        {
            Debug.Log("[AccessoryTypeFixer] Düzeltilecek aksesuar bulunamadı.");
        }
    }
    
    [MenuItem("ScooterGame/Shop/List All Accessories")]
    public static void ListAllAccessories()
    {
        string folderPath = "Assets/Resources/Shop";
        string[] guids = AssetDatabase.FindAssets("t:ShopItemData", new[] { folderPath });
        
        Debug.Log("=== AKSESUAR LİSTESİ ===");
        
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ShopItemData item = AssetDatabase.LoadAssetAtPath<ShopItemData>(path);
            
            if (item == null) continue;
            
            // Sadece aksesuarları göster
            if (item.GetTabCategory() == ShopTabCategory.Accessories)
            {
                string prefabStatus = item.accessoryPrefab != null ? "✓" : "✗";
                Debug.Log($"  {item.itemId} ({item.itemType}) - Prefab: {prefabStatus}");
            }
        }
    }
}

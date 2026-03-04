using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using ScooterGame.Memes;
using ScooterGame.Shop;

/// <summary>
/// Audio/Music klasöründeki meme ses dosyalarından otomatik MemeData ve ShopItemData asset'leri oluşturur.
/// </summary>
public class MemeAutoGenerator : EditorWindow
{
    private static readonly HashSet<string> ExcludedFiles = new HashSet<string>
    {
        "menu",
        "game"
    };
    
    // Küresel (Global) meme dosya adları - yabancı meme'leri tespit etmek için
    private static readonly HashSet<string> GlobalMemeKeywords = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase)
    {
        "john cena",
        "the rock",
        "vine boom",
        "coffin dance",
        "fbi open up",
        "no god please no",
        "emotional damage",
        "steven he",
        "why are you running",
        "huh cat",
        "chipi chipi",
        "chapa chapa",
        "pedro pedro",
        "happi happi",
        "happyhappy",
        "sad violin",
        "fail recorder",
        "wut da",
        "oooh maa gaaaad",
        "wilson lo siento",
        "oh my god",
        "oooh my god",
        "bruh momento",
        "sui football",
        "african coffin",
        "no_god_please",
        "noooooo",
        "sound effect"
    };
    
    private const string ShopFolder = "Assets/Resources/Shop";
    private const string MemeShopFolder = "Assets/Resources/Shop/Memes";
    
    [MenuItem("Tools/ScooterGame/Generate Meme Data from Audio")]
    public static void GenerateMemesFromAudio()
    {
        // Meme klasörünü oluştur
        string memeFolder = "Assets/Resources/Memes";
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }
        if (!AssetDatabase.IsValidFolder(memeFolder))
        {
            AssetDatabase.CreateFolder("Assets/Resources", "Memes");
        }
        
        // Audio/Music klasöründeki tüm ses dosyalarını bul
        string audioFolder = "Assets/Resources/Audio/Music";
        string[] audioGuids = AssetDatabase.FindAssets("t:AudioClip", new[] { audioFolder });
        
        int created = 0;
        int skipped = 0;
        
        foreach (string guid in audioGuids)
        {
            string audioPath = AssetDatabase.GUIDToAssetPath(guid);
            string fileName = Path.GetFileNameWithoutExtension(audioPath);
            
            // Hariç tutulan dosyaları atla
            if (IsExcluded(fileName))
            {
                skipped++;
                continue;
            }
            
            // Zaten var mı kontrol et
            string memePath = $"{memeFolder}/{SanitizeFileName(fileName)}.asset";
            if (AssetDatabase.LoadAssetAtPath<MemeData>(memePath) != null)
            {
                skipped++;
                continue;
            }
            
            // AudioClip'i yükle
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(audioPath);
            if (clip == null)
            {
                Debug.LogWarning($"[MemeAutoGenerator] AudioClip yüklenemedi: {audioPath}");
                continue;
            }
            
            // MemeData oluştur
            MemeData meme = ScriptableObject.CreateInstance<MemeData>();
            meme.memeName = CleanMemeName(fileName);
            meme.audioClip = clip;
            meme.sprite = null;
            meme.spriteSheet = null; // Sprite sheet linker ile sonra bağlanacak
            meme.displayDuration = 0f; // 0 = ses uzunluğu kadar (EffectiveDisplayDuration)
            meme.frameRate = 10f;
            meme.minScale = 0.8f;
            meme.maxScale = 1.1f;
            meme.weight = 5;
            meme.memeCategory = DetectMemeCategory(fileName);
            
            // Asset olarak kaydet
            AssetDatabase.CreateAsset(meme, memePath);
            created++;
            
            Debug.Log($"[MemeAutoGenerator] Meme oluşturuldu: {meme.memeName}");
        }
        
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        
        EditorUtility.DisplayDialog(
            "Meme Generator", 
            $"Tamamlandı!\n\nOluşturulan: {created}\nAtlanan (zaten var veya hariç): {skipped}\n\nSprite sheet bağlamak için:\nTools → ScooterGame → Link Sprite Sheets to Memes",
            "Tamam"
        );
        
        // Memes klasörünü aç
        if (created > 0)
        {
            Object folder = AssetDatabase.LoadAssetAtPath<Object>(memeFolder);
            Selection.activeObject = folder;
            EditorGUIUtility.PingObject(folder);
        }
    }
    
    private static bool IsExcluded(string fileName)
    {
        string lower = fileName.ToLower();
        foreach (string excluded in ExcludedFiles)
        {
            if (lower.Contains(excluded))
            {
                return true;
            }
        }
        return false;
    }
    
    private static string SanitizeFileName(string name)
    {
        // Dosya adı için geçersiz karakterleri temizle
        char[] invalid = Path.GetInvalidFileNameChars();
        foreach (char c in invalid)
        {
            name = name.Replace(c, '_');
        }
        
        // Çok uzunsa kısalt
        if (name.Length > 50)
        {
            name = name.Substring(0, 50);
        }
        
        return name;
    }
    
    private static string CleanMemeName(string fileName)
    {
        // Dosya adından güzel bir isim oluştur
        string name = fileName;
        
        // (online-video-cutter.com) gibi ekleri kaldır
        int parenIndex = name.IndexOf("(online");
        if (parenIndex > 0)
        {
            name = name.Substring(0, parenIndex).Trim();
        }
        
        // _online-video-cutter.com_ kaldır
        name = name.Replace("_online-video-cutter.com_", "");
        name = name.Replace("(online-video-cutter.com)", "");
        
        // Alt çizgileri boşluğa çevir
        name = name.Replace("_", " ").Replace("-", " ");
        
        // Çoklu boşlukları temizle
        while (name.Contains("  "))
        {
            name = name.Replace("  ", " ");
        }
        
        return name.Trim();
    }
    
    /// <summary>
    /// Dosya adından meme kategorisini (Türkçe/Küresel) otomatik tespit eder.
    /// Küresel anahtar kelimeler veya tamamen ASCII/Latin karakterler içeriyorsa Global,
    /// Türkçe karakterler veya Türkçe anahtar kelimeler içeriyorsa Turkish olarak işaretler.
    /// </summary>
    private static MemeCategory DetectMemeCategory(string fileName)
    {
        string lower = fileName.ToLower();
        
        // Küresel anahtar kelimeleri kontrol et
        foreach (string keyword in GlobalMemeKeywords)
        {
            if (lower.Contains(keyword.ToLower()))
            {
                return MemeCategory.Global;
            }
        }
        
        // Türkçe karakterler varsa Türkçe
        string turkishChars = "şğıüöçŞĞİÜÖÇ";
        foreach (char c in fileName)
        {
            if (turkishChars.IndexOf(c) >= 0)
            {
                return MemeCategory.Turkish;
            }
        }
        
        // Türkçe anahtar kelimeler
        string[] turkishKeywords = new string[]
        {
            "lan", "abi", "kardeş", "kardes", "hocam", "reis", "benim",
            "galatasaray", "nasip", "nasıp", "simit", "kurabiye", "kaderim",
            "anonim", "anlayanlar", "keşfet", "görmeden", "annee", "babağ",
            "noluyo", "açım", "acim", "birileriyiz", "çözmüşsün", "geldiler",
            "yakışanı", "hayırdır", "yapsın", "seyretme", "dana"
        };
        
        foreach (string keyword in turkishKeywords)
        {
            if (lower.Contains(keyword))
            {
                return MemeCategory.Turkish;
            }
        }
        
        // Varsayılan olarak Global (bilinmeyen dil)
        return MemeCategory.Global;
    }
    
    [MenuItem("Tools/ScooterGame/List All Meme Data")]
    public static void ListAllMemes()
    {
        MemeData[] memes = Resources.LoadAll<MemeData>("Memes");
        
        Debug.Log($"=== MEME LİSTESİ ({memes.Length} adet) ===");
        
        int withSprite = 0;
        int withoutSprite = 0;
        
        foreach (MemeData meme in memes)
        {
            string status = meme.sprite != null ? "✓" : "✗ (sprite yok)";
            Debug.Log($"  {status} {meme.memeName}");
            
            if (meme.sprite != null) withSprite++;
            else withoutSprite++;
        }
        
        Debug.Log($"===================================");
        Debug.Log($"Sprite'lı: {withSprite} | Sprite eksik: {withoutSprite}");
    }
    
    [MenuItem("Tools/ScooterGame/Generate Shop Items from Memes")]
    public static void GenerateShopItemsFromMemes()
    {
        // Shop/Memes klasörünü oluştur
        if (!AssetDatabase.IsValidFolder(ShopFolder))
        {
            AssetDatabase.CreateFolder("Assets/Resources", "Shop");
        }
        if (!AssetDatabase.IsValidFolder(MemeShopFolder))
        {
            AssetDatabase.CreateFolder(ShopFolder, "Memes");
        }
        
        // Tüm MemeData'ları yükle
        MemeData[] memes = Resources.LoadAll<MemeData>("Memes");
        
        if (memes.Length == 0)
        {
            EditorUtility.DisplayDialog("Hata", "Önce 'Generate Meme Data from Audio' çalıştırın!", "Tamam");
            return;
        }
        
        int created = 0;
        int skipped = 0;
        List<ShopItemData> newItems = new List<ShopItemData>();
        
        foreach (MemeData meme in memes)
        {
            string itemId = $"meme_{SanitizeFileName(meme.memeName).ToLower().Replace(" ", "_")}";
            string shopItemPath = $"{MemeShopFolder}/{SanitizeFileName(meme.memeName)}.asset";
            
            // Zaten var mı kontrol et
            if (AssetDatabase.LoadAssetAtPath<ShopItemData>(shopItemPath) != null)
            {
                skipped++;
                continue;
            }
            
            // ShopItemData oluştur
            ShopItemData shopItem = ScriptableObject.CreateInstance<ShopItemData>();
            shopItem.itemId = itemId;
            shopItem.itemName = meme.memeName;
            shopItem.description = $"Makas atınca '{meme.memeName}' meme'i ekranda belirir!";
            shopItem.icon = meme.GetThumbnail(); // Sprite veya ilk frame
            shopItem.itemType = ShopItemType.MemePopup;
            shopItem.price = 150; // Varsayılan fiyat
            shopItem.isDefaultUnlocked = false;
            shopItem.audioClip = meme.audioClip;
            shopItem.memeData = meme;
            shopItem.memeCategory = meme.memeCategory;
            
            // Asset olarak kaydet
            AssetDatabase.CreateAsset(shopItem, shopItemPath);
            newItems.Add(shopItem);
            created++;
            
            Debug.Log($"[MemeAutoGenerator] Shop item oluşturuldu: {shopItem.itemName}");
        }
        
        AssetDatabase.SaveAssets();
        
        // ShopCatalog'a ekle
        if (newItems.Count > 0)
        {
            AddItemsToShopCatalog(newItems);
        }
        
        AssetDatabase.Refresh();
        
        EditorUtility.DisplayDialog(
            "Meme Shop Generator", 
            $"Tamamlandı!\n\nOluşturulan: {created}\nAtlanan (zaten var): {skipped}\n\nMeme'ler ShopCatalog'a eklendi!",
            "Tamam"
        );
    }
    
    private static void AddItemsToShopCatalog(List<ShopItemData> items)
    {
        // ShopCatalog'u bul
        ShopCatalog catalog = Resources.Load<ShopCatalog>("Shop/ShopCatalog");
        
        if (catalog == null)
        {
            // Alternatif yol dene
            string[] guids = AssetDatabase.FindAssets("t:ShopCatalog");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                catalog = AssetDatabase.LoadAssetAtPath<ShopCatalog>(path);
            }
        }
        
        if (catalog == null)
        {
            Debug.LogWarning("[MemeAutoGenerator] ShopCatalog bulunamadı! Manuel olarak ekleyin.");
            return;
        }
        
        // SerializedObject ile düzenle
        SerializedObject serializedCatalog = new SerializedObject(catalog);
        SerializedProperty memeItemsProp = serializedCatalog.FindProperty("memeItems");
        
        if (memeItemsProp == null)
        {
            Debug.LogError("[MemeAutoGenerator] ShopCatalog'da 'memeItems' field'ı bulunamadı!");
            return;
        }
        
        // Mevcut item'ları kontrol et ve yenileri ekle
        HashSet<string> existingIds = new HashSet<string>();
        for (int i = 0; i < memeItemsProp.arraySize; i++)
        {
            ShopItemData existing = memeItemsProp.GetArrayElementAtIndex(i).objectReferenceValue as ShopItemData;
            if (existing != null)
            {
                existingIds.Add(existing.itemId);
            }
        }
        
        int added = 0;
        foreach (ShopItemData item in items)
        {
            if (!existingIds.Contains(item.itemId))
            {
                memeItemsProp.InsertArrayElementAtIndex(memeItemsProp.arraySize);
                memeItemsProp.GetArrayElementAtIndex(memeItemsProp.arraySize - 1).objectReferenceValue = item;
                added++;
            }
        }
        
        serializedCatalog.ApplyModifiedProperties();
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        
        Debug.Log($"[MemeAutoGenerator] ShopCatalog'a {added} meme eklendi!");
    }
    
    [MenuItem("Tools/ScooterGame/Sync Meme Sprites to Shop Items")]
    public static void SyncMemeSpritesToShopItems()
    {
        // Tüm MemeData ve ShopItemData'ları yükle
        MemeData[] memes = Resources.LoadAll<MemeData>("Memes");
        ShopItemData[] shopItems = Resources.LoadAll<ShopItemData>("Shop/Memes");
        
        int synced = 0;
        
        foreach (ShopItemData shopItem in shopItems)
        {
            if (shopItem.memeData != null)
            {
                Sprite thumb = shopItem.memeData.GetThumbnail();
                if (thumb != null && shopItem.icon != thumb)
                {
                    shopItem.icon = thumb;
                    EditorUtility.SetDirty(shopItem);
                    synced++;
                }
            }
        }
        
        AssetDatabase.SaveAssets();
        
        EditorUtility.DisplayDialog(
            "Sprite Sync", 
            $"Tamamlandı!\n\n{synced} shop item'ın sprite'ı güncellendi.",
            "Tamam"
        );
    }
    
    [MenuItem("Tools/ScooterGame/Update Meme Categories (Turkish-Global)")]
    public static void UpdateMemeCategories()
    {
        // Tüm MemeData'ları güncelle
        MemeData[] memes = Resources.LoadAll<MemeData>("Memes");
        int updatedMemes = 0;
        
        foreach (MemeData meme in memes)
        {
            // AudioClip adından tespit et
            string fileName = meme.audioClip != null ? meme.audioClip.name : meme.memeName;
            MemeCategory detected = DetectMemeCategory(fileName);
            
            if (meme.memeCategory != detected)
            {
                meme.memeCategory = detected;
                EditorUtility.SetDirty(meme);
                updatedMemes++;
                Debug.Log($"[MemeAutoGenerator] {meme.memeName} -> {detected}");
            }
        }
        
        // Tüm ShopItemData'ları güncelle
        ShopItemData[] shopItems = Resources.LoadAll<ShopItemData>("Shop/Memes");
        int updatedShop = 0;
        
        foreach (ShopItemData shopItem in shopItems)
        {
            if (shopItem.memeData != null)
            {
                if (shopItem.memeCategory != shopItem.memeData.memeCategory)
                {
                    shopItem.memeCategory = shopItem.memeData.memeCategory;
                    EditorUtility.SetDirty(shopItem);
                    updatedShop++;
                }
            }
        }
        
        AssetDatabase.SaveAssets();
        
        // İstatistik hesapla
        int turkishCount = 0;
        int globalCount = 0;
        foreach (MemeData meme in memes)
        {
            if (meme.memeCategory == MemeCategory.Turkish) turkishCount++;
            else globalCount++;
        }
        
        EditorUtility.DisplayDialog(
            "Meme Kategorileri", 
            $"Tamamlandı!\n\nGüncellenen MemeData: {updatedMemes}\nGüncellenen ShopItem: {updatedShop}\n\nTürkçe: {turkishCount}\nKüresel: {globalCount}",
            "Tamam"
        );
    }
}

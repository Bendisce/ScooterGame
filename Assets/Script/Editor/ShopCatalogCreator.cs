#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using ScooterGame.Shop;

namespace ScooterGame.Editor
{
    /// <summary>
    /// Varsayılan mağaza ürünlerini oluşturan editor aracı
    /// </summary>
    public class ShopCatalogCreator : EditorWindow
    {
        [MenuItem("ScooterGame/Shop/Create Default Catalog")]
        public static void CreateDefaultCatalog()
        {
            // Klasör oluştur
            string folderPath = "Assets/Resources/Shop";
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }
            if (!AssetDatabase.IsValidFolder(folderPath))
            {
                AssetDatabase.CreateFolder("Assets/Resources", "Shop");
            }
            
            // Catalog oluştur
            ShopCatalog catalog = ScriptableObject.CreateInstance<ShopCatalog>();
            AssetDatabase.CreateAsset(catalog, folderPath + "/ShopCatalog.asset");
            
            // Varsayılan sesler oluştur
            CreateSoundItems(folderPath);
            
            // Güçlendirmeler oluştur
            CreatePowerUpItems(folderPath);
            
            // Aksesuarlar oluştur
            CreateAccessoryItems(folderPath);
            
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            
            Debug.Log("[ShopCatalogCreator] Varsayılan mağaza kataloğu oluşturuldu: " + folderPath);
            
            // Catalog'u seç
            Selection.activeObject = catalog;
        }
        
        [MenuItem("ScooterGame/Shop/Add Shuffle Mode Item")]
        public static void AddShuffleModeItem()
        {
            string folderPath = "Assets/Resources/Shop";
            
            // Zaten var mı kontrol et
            string assetPath = $"{folderPath}/shuffle_mode.asset";
            if (AssetDatabase.LoadAssetAtPath<ShopItemData>(assetPath) != null)
            {
                Debug.Log("[ShopCatalogCreator] Shuffle Mode item zaten mevcut!");
                return;
            }
            
            // Klasör yoksa oluştur
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }
            if (!AssetDatabase.IsValidFolder(folderPath))
            {
                AssetDatabase.CreateFolder("Assets/Resources", "Shop");
            }
            
            CreateShuffleModeItem(folderPath);
            
            // ShopCatalog'a ekle
            ShopCatalog catalog = Resources.Load<ShopCatalog>("Shop/ShopCatalog");
            if (catalog != null)
            {
                ShopItemData shuffleItem = AssetDatabase.LoadAssetAtPath<ShopItemData>(assetPath);
                if (shuffleItem != null)
                {
                    // Catalog'un soundItems listesine ekle
                    SerializedObject so = new SerializedObject(catalog);
                    SerializedProperty soundItems = so.FindProperty("soundItems");
                    soundItems.arraySize++;
                    soundItems.GetArrayElementAtIndex(soundItems.arraySize - 1).objectReferenceValue = shuffleItem;
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(catalog);
                    AssetDatabase.SaveAssets();
                    Debug.Log("[ShopCatalogCreator] Shuffle Mode item ShopCatalog'a eklendi!");
                }
            }
            
            AssetDatabase.Refresh();
        }
        
        private static void CreateSoundItems(string folderPath)
        {
            // Varsayılan Makas Sesi
            CreateSoundItem(folderPath, "default_scissor", "Varsayilan Makas", 
                "Standart makas sesi", ShopItemType.ScissorSound, 0, true);
            
            // Satın alınabilir Makas Sesleri
            CreateSoundItem(folderPath, "scissor_electric", "Elektrikli Makas", 
                "Elektrikli makas sesi", ShopItemType.ScissorSound, 200, false);
            CreateSoundItem(folderPath, "scissor_laser", "Lazer Makas", 
                "Fütüristik lazer sesi", ShopItemType.ScissorSound, 500, false);
            
            // Varsayılan Motor Sesi
            CreateSoundItem(folderPath, "default_engine", "Varsayilan Motor", 
                "Standart scooter motoru", ShopItemType.EngineSound, 0, true);
            
            // Satın alınabilir Motor Sesleri
            CreateSoundItem(folderPath, "engine_sport", "Spor Motor", 
                "Güçlü spor motor sesi", ShopItemType.EngineSound, 300, false);
            CreateSoundItem(folderPath, "engine_electric", "Elektrikli Motor", 
                "Sessiz elektrikli motor", ShopItemType.EngineSound, 400, false);
            
            // Varsayılan Korna Sesi
            CreateSoundItem(folderPath, "default_horn", "Varsayilan Korna", 
                "Standart korna sesi", ShopItemType.HornSound, 0, true);
            
            // Satın alınabilir Korna Sesleri
            CreateSoundItem(folderPath, "horn_musical", "Müzikal Korna", 
                "Melodili korna sesi", ShopItemType.HornSound, 150, false);
            CreateSoundItem(folderPath, "horn_airhorn", "Havalı Korna", 
                "Güçlü havalı korna", ShopItemType.HornSound, 250, false);
            
            // Özel Ses Efektleri (VoiceSound)
            CreateSoundItemWithAudio(folderPath, "voice_herkes_kendine", "Herkes Kendine Yakisani Yapsin", 
                "Özel ses efekti", ShopItemType.VoiceSound, 300, false,
                "Audio/Music/Herkes-kendine-yakışanı-yapsın-_online-video-cutter.com_");
            CreateSoundItemWithAudio(folderPath, "voice_garibanin_yuzu", "Garibanin Yuzu Gulur mu", 
                "Özel ses efekti", ShopItemType.VoiceSound, 300, false,
                "Audio/Music/Garibanın-Yüzü-Gülür-mü-nasip-yok-_online-video-cutter.com_");
            
            // Rastgele Ses Çalar (ShuffleMode)
            CreateShuffleModeItem(folderPath);
        }
        
        private static void CreateShuffleModeItem(string folderPath)
        {
            ShopItemData item = ScriptableObject.CreateInstance<ShopItemData>();
            item.itemId = "shuffle_mode";
            item.itemName = "Rastgele Ses Calar";
            item.description = "Makas attiginda sahip oldugun tum sesleri rastgele calar!";
            item.itemType = ShopItemType.ShuffleMode;
            item.price = 1000;
            item.isDefaultUnlocked = false;
            
            string assetPath = $"{folderPath}/shuffle_mode.asset";
            AssetDatabase.CreateAsset(item, assetPath);
            Debug.Log($"[ShopCatalogCreator] Shuffle Mode item oluşturuldu: {assetPath}");
        }
        
        private static void CreatePowerUpItems(string folderPath)
        {
            // Kalkan Güçlendirmesi
            var shield = CreatePowerUpItem(folderPath, "shield_boost", "Kalkan Guclendirmesi", 
                "Kalkan süresini 2x artırır", ShopItemType.ShieldBoost, 100, 1f, 1);
            
            // Altın Çarpanı
            var gold = CreatePowerUpItem(folderPath, "gold_multiplier", "Altin Carpani", 
                "30 saniye boyunca 2x altın", ShopItemType.GoldMultiplier, 150, 2f, 1);
            
            // Mıknatıs Süresi
            var magnet = CreatePowerUpItem(folderPath, "magnet_duration", "Miknatıs Gucu", 
                "Mıknatıs süresine +5 saniye", ShopItemType.MagnetDuration, 120, 5f, 1);
        }
        
        private static void CreateAccessoryItems(string folderPath)
        {
            // Örnek aksesuarlar
            CreateAccessoryItem(folderPath, "acc_helmet_gold", "Altın Kask", 
                "Parlak altın kask", 500);
            CreateAccessoryItem(folderPath, "acc_glasses_cool", "Havalı Gözlük", 
                "Şık güneş gözlüğü", 200);
            CreateAccessoryItem(folderPath, "acc_scarf_red", "Kırmızı Atkı", 
                "Rüzgarda dalgalanan atkı", 150);
        }
        
        private static ShopItemData CreateSoundItem(string folderPath, string id, string name, 
            string desc, ShopItemType type, int price, bool isDefault)
        {
            ShopItemData item = ScriptableObject.CreateInstance<ShopItemData>();
            item.itemId = id;
            item.itemName = name;
            item.description = desc;
            item.itemType = type;
            item.price = price;
            item.isDefaultUnlocked = isDefault;
            
            AssetDatabase.CreateAsset(item, folderPath + "/" + id + ".asset");
            return item;
        }
        
        private static ShopItemData CreateSoundItemWithAudio(string folderPath, string id, string name, 
            string desc, ShopItemType type, int price, bool isDefault, string audioResourcePath)
        {
            ShopItemData item = ScriptableObject.CreateInstance<ShopItemData>();
            item.itemId = id;
            item.itemName = name;
            item.description = desc;
            item.itemType = type;
            item.price = price;
            item.isDefaultUnlocked = isDefault;
            item.audioResourcePath = audioResourcePath; // Runtime'da yüklemek için
            
            // Audio clip'i yükle (AssetDatabase ile - Editor scripti için)
            string assetPath = "Assets/Resources/" + audioResourcePath + ".ogg";
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            if (clip != null)
            {
                item.audioClip = clip;
                Debug.Log($"[ShopCatalogCreator] Audio clip yüklendi: {assetPath}");
            }
            else
            {
                Debug.LogWarning($"[ShopCatalogCreator] Audio clip bulunamadı: {assetPath}");
            }
            
            AssetDatabase.CreateAsset(item, folderPath + "/" + id + ".asset");
            return item;
        }
        
        private static ShopItemData CreatePowerUpItem(string folderPath, string id, string name, 
            string desc, ShopItemType type, int price, float value, int usageCount)
        {
            ShopItemData item = ScriptableObject.CreateInstance<ShopItemData>();
            item.itemId = id;
            item.itemName = name;
            item.description = desc;
            item.itemType = type;
            item.price = price;
            item.powerUpValue = value;
            item.usageCount = usageCount;
            item.isDefaultUnlocked = false;
            
            AssetDatabase.CreateAsset(item, folderPath + "/" + id + ".asset");
            return item;
        }
        
        private static ShopItemData CreateAccessoryItem(string folderPath, string id, string name, 
            string desc, int price, ShopItemType accessoryType = ShopItemType.Helmet)
        {
            ShopItemData item = ScriptableObject.CreateInstance<ShopItemData>();
            item.itemId = id;
            item.itemName = name;
            item.description = desc;
            item.itemType = accessoryType;
            item.price = price;
            item.isDefaultUnlocked = false;
            
            AssetDatabase.CreateAsset(item, folderPath + "/" + id + ".asset");
            return item;
        }
        
        [MenuItem("ScooterGame/Shop/Setup Catalog References")]
        public static void SetupCatalogReferences()
        {
            string folderPath = "Assets/Resources/Shop";
            
            // Catalog'u bul
            ShopCatalog catalog = AssetDatabase.LoadAssetAtPath<ShopCatalog>(folderPath + "/ShopCatalog.asset");
            if (catalog == null)
            {
                Debug.LogError("ShopCatalog bulunamadı! Önce 'Create Default Catalog' çalıştırın.");
                return;
            }
            
            // Tüm ShopItemData'ları bul
            string[] guids = AssetDatabase.FindAssets("t:ShopItemData", new[] { folderPath });
            
            var soundItems = new System.Collections.Generic.List<ShopItemData>();
            var accessoryItems = new System.Collections.Generic.List<ShopItemData>();
            var powerUpItems = new System.Collections.Generic.List<ShopItemData>();
            
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                ShopItemData item = AssetDatabase.LoadAssetAtPath<ShopItemData>(path);
                
                if (item == null) continue;
                
                switch (item.GetTabCategory())
                {
                    case ShopTabCategory.Sounds:
                        soundItems.Add(item);
                        break;
                    case ShopTabCategory.Accessories:
                        accessoryItems.Add(item);
                        break;
                    case ShopTabCategory.PowerUps:
                        powerUpItems.Add(item);
                        break;
                }
            }
            
            // Catalog'a ata
            SerializedObject so = new SerializedObject(catalog);
            
            SetListProperty(so, "soundItems", soundItems);
            SetListProperty(so, "accessoryItems", accessoryItems);
            SetListProperty(so, "powerUpItems", powerUpItems);
            
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            
            Debug.Log($"[ShopCatalogCreator] Catalog güncellendi: {soundItems.Count} ses, {accessoryItems.Count} aksesuar, {powerUpItems.Count} güçlendirme");
        }
        
        [MenuItem("ScooterGame/Shop/Fix Voice Sound Audio Clips")]
        public static void FixVoiceSoundAudioClips()
        {
            string folderPath = "Assets/Resources/Shop";
            
            // voice_herkes_kendine
            FixSoundItemAudio(folderPath + "/voice_herkes_kendine.asset", 
                "Audio/Music/Herkes-kendine-yakışanı-yapsın-_online-video-cutter.com_");
            
            // voice_garibanin_yuzu
            FixSoundItemAudio(folderPath + "/voice_garibanin_yuzu.asset", 
                "Audio/Music/Garibanın-Yüzü-Gülür-mü-nasip-yok-_online-video-cutter.com_");
            
            // Varsayılan sesler
            FixSoundItemAudio(folderPath + "/default_scissor.asset", "Audio/SFX/makas");
            FixSoundItemAudio(folderPath + "/default_engine.asset", "Audio/SFX/elektrikli_scooter");
            FixSoundItemAudio(folderPath + "/default_horn.asset", "Audio/SFX/ui_click"); // Geçici olarak
            
            AssetDatabase.SaveAssets();
            Debug.Log("[ShopCatalogCreator] Tüm ses audio clip'leri düzeltildi!");
        }
        
        private static void FixSoundItemAudio(string assetPath, string audioResourcePath)
        {
            ShopItemData item = AssetDatabase.LoadAssetAtPath<ShopItemData>(assetPath);
            if (item == null)
            {
                Debug.LogWarning($"[ShopCatalogCreator] Item bulunamadı: {assetPath}");
                return;
            }
            
            item.audioResourcePath = audioResourcePath;
            
            // Farklı uzantıları dene
            string[] extensions = { ".ogg", ".mp3", ".wav" };
            AudioClip clip = null;
            string foundPath = null;
            
            foreach (var ext in extensions)
            {
                string audioAssetPath = "Assets/Resources/" + audioResourcePath + ext;
                clip = AssetDatabase.LoadAssetAtPath<AudioClip>(audioAssetPath);
                if (clip != null)
                {
                    foundPath = audioAssetPath;
                    break;
                }
            }
            
            if (clip != null)
            {
                item.audioClip = clip;
                Debug.Log($"[ShopCatalogCreator] {item.itemName} için audio atandı: {clip.name}");
            }
            else
            {
                Debug.LogWarning($"[ShopCatalogCreator] Audio bulunamadı: Assets/Resources/{audioResourcePath}.*");
            }
            
            EditorUtility.SetDirty(item);
        }
        
        private static void SetListProperty(SerializedObject so, string propertyName, 
            System.Collections.Generic.List<ShopItemData> items)
        {
            SerializedProperty prop = so.FindProperty(propertyName);
            prop.ClearArray();
            
            for (int i = 0; i < items.Count; i++)
            {
                prop.InsertArrayElementAtIndex(i);
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }
    }
}
#endif

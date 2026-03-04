#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

namespace ScooterGame.Editor
{
    /// <summary>
    /// Skybox materyallerini Resources klasörüne kopyalar ve SkyboxCycler'ı ayarlar
    /// </summary>
    public static class SkyboxSetupEditor
    {
        private static readonly string SourcePath = "Assets/BOXOPHOBIC/Skybox Cubemap Extended/Demo/Materials";
        private static readonly string TargetPath = "Assets/Resources/Skybox";
        
        [MenuItem("ScooterGame/Setup/Setup Skybox Cycler")]
        public static void SetupSkyboxCycler()
        {
            // Resources/Skybox klasörünü oluştur
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }
            if (!AssetDatabase.IsValidFolder(TargetPath))
            {
                AssetDatabase.CreateFolder("Assets/Resources", "Skybox");
            }
            
            // BOXOPHOBIC skybox materyallerini bul
            string[] guids = AssetDatabase.FindAssets("t:Material Skybox", new[] { SourcePath });
            
            if (guids.Length == 0)
            {
                Debug.LogWarning("[SkyboxSetup] BOXOPHOBIC skybox materyalleri bulunamadı!");
                return;
            }
            
            int copiedCount = 0;
            foreach (string guid in guids)
            {
                string sourcePath = AssetDatabase.GUIDToAssetPath(guid);
                string fileName = Path.GetFileName(sourcePath);
                string targetFilePath = Path.Combine(TargetPath, fileName);
                
                // Eğer hedefte zaten varsa atla
                if (AssetDatabase.LoadAssetAtPath<Material>(targetFilePath) != null)
                {
                    Debug.Log($"[SkyboxSetup] Zaten mevcut: {fileName}");
                    continue;
                }
                
                // Materyali kopyala
                if (AssetDatabase.CopyAsset(sourcePath, targetFilePath))
                {
                    copiedCount++;
                    Debug.Log($"[SkyboxSetup] Kopyalandı: {fileName}");
                }
            }
            
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            
            Debug.Log($"[SkyboxSetup] {copiedCount} skybox materyali Resources/Skybox klasörüne kopyalandı.");
            
            // SkyboxCycler'ı sahneye ekle
            CreateSkyboxCyclerPrefab();
        }
        
        [MenuItem("ScooterGame/Setup/Create SkyboxCycler Prefab")]
        public static void CreateSkyboxCyclerPrefab()
        {
            string prefabPath = "Assets/Resources/SkyboxCycler.prefab";
            
            // Prefab zaten varsa güncelle
            GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (existingPrefab != null)
            {
                UpdateSkyboxCyclerMaterials(existingPrefab);
                Debug.Log("[SkyboxSetup] SkyboxCycler prefab'ı güncellendi.");
                return;
            }
            
            // Yeni GameObject oluştur
            GameObject go = new GameObject("SkyboxCycler");
            var cycler = go.AddComponent<ScooterGame.Systems.SkyboxCycler>();
            
            // Skybox materyallerini yükle ve ata
            Material[] materials = Resources.LoadAll<Material>("Skybox");
            if (materials.Length > 0)
            {
                SetPrivateField(cycler, "skyboxMaterials", materials);
                Debug.Log($"[SkyboxSetup] {materials.Length} skybox materyali atandı.");
            }
            
            // Prefab olarak kaydet
            PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            
            Debug.Log("[SkyboxSetup] SkyboxCycler prefab'ı oluşturuldu: " + prefabPath);
        }
        
        private static void UpdateSkyboxCyclerMaterials(GameObject prefab)
        {
            var cycler = prefab.GetComponent<ScooterGame.Systems.SkyboxCycler>();
            if (cycler == null) return;
            
            Material[] materials = Resources.LoadAll<Material>("Skybox");
            if (materials.Length > 0)
            {
                SetPrivateField(cycler, "skyboxMaterials", materials);
                EditorUtility.SetDirty(prefab);
                AssetDatabase.SaveAssets();
            }
        }
        
        [MenuItem("ScooterGame/Setup/List Available Skybox Materials")]
        public static void ListAvailableSkyboxMaterials()
        {
            // BOXOPHOBIC klasöründeki materyalleri listele
            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/BOXOPHOBIC" });
            
            Debug.Log($"[SkyboxSetup] BOXOPHOBIC klasöründe {guids.Length} materyal bulundu:");
            
            int skyboxCount = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                
                if (mat != null && mat.shader != null && mat.shader.name.Contains("Skybox"))
                {
                    skyboxCount++;
                    Debug.Log($"  [{skyboxCount}] {mat.name} - Shader: {mat.shader.name}");
                }
            }
            
            Debug.Log($"[SkyboxSetup] Toplam {skyboxCount} skybox materyali bulundu.");
        }
        
        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, 
                System.Reflection.BindingFlags.NonPublic | 
                System.Reflection.BindingFlags.Instance);
            field?.SetValue(target, value);
        }
    }
}
#endif

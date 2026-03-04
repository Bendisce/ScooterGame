using UnityEngine;
using UnityEditor;

namespace ScooterGame.Editor
{
    /// <summary>
    /// Otomatik olarak aksesuar prefab'larını analiz eder ve scale'leri düzeltir.
    /// </summary>
    public static class AccessoryScaleAutoFixer
    {
        [MenuItem("ScooterGame/Tools/Analyze Accessory Scales")]
        public static void AnalyzeAndFix()
        {
            Debug.Log("=== Aksesuar Prefab Scale Analizi Başlıyor ===");
            
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Resources/ShopPrefab" });
            
            foreach (string guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                
                if (prefab == null) continue;
                
                // Bounds hesapla - Instantiate ederek doğru bounds alalım
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                
                Bounds bounds = new Bounds(instance.transform.position, Vector3.zero);
                bool hasBounds = false;
                
                var renderers = instance.GetComponentsInChildren<Renderer>(true);
                foreach (var r in renderers)
                {
                    if (r is MeshRenderer || r is SkinnedMeshRenderer)
                    {
                        if (!hasBounds)
                        {
                            bounds = r.bounds;
                            hasBounds = true;
                        }
                        else
                        {
                            bounds.Encapsulate(r.bounds);
                        }
                    }
                }
                
                Vector3 size = bounds.size;
                float maxDimension = Mathf.Max(size.x, size.y, size.z);
                
                Debug.Log($"<color=cyan>{prefab.name}</color>: Transform.Scale={prefab.transform.localScale}, Bounds.Size={size}, MaxDim={maxDimension:F4}m");
                
                Object.DestroyImmediate(instance);
            }
            
            Debug.Log("=== Analiz Tamamlandı ===");
        }
        
        [MenuItem("ScooterGame/Tools/Fix All Accessory Scales (x100)")]
        public static void FixAllScales()
        {
            string[] assetGuids = AssetDatabase.FindAssets("t:ShopItemData", new[] { "Assets/Resources/Shop" });
            int updated = 0;
            
            foreach (string guid in assetGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var itemData = AssetDatabase.LoadAssetAtPath<ScooterGame.Shop.ShopItemData>(path);
                
                if (itemData == null) continue;
                if (!itemData.IsAccessory()) continue;
                if (itemData.accessoryPrefab == null) continue;
                
                // Scale'i 100x yap (Blender export sorunu için)
                if (itemData.scaleMultiplier == Vector3.one || itemData.scaleMultiplier.magnitude < 2f)
                {
                    itemData.scaleMultiplier = new Vector3(100f, 100f, 100f);
                    EditorUtility.SetDirty(itemData);
                    Debug.Log($"<color=green>Güncellendi:</color> {itemData.itemId} -> Scale: {itemData.scaleMultiplier}");
                    updated++;
                }
            }
            
            if (updated > 0)
            {
                AssetDatabase.SaveAssets();
                Debug.Log($"=== {updated} aksesuar scale değeri güncellendi ===");
            }
        }
    }
}

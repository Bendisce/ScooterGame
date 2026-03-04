using UnityEngine;
using UnityEditor;
using System.IO;

namespace ScooterGame.Editor
{
    /// <summary>
    /// Aksesuar prefab'larının scale sorunlarını düzeltir.
    /// </summary>
    public class AccessoryPrefabScaleFixer : EditorWindow
    {
        private float targetScale = 100f;
        private Vector2 scrollPos;
        
        [MenuItem("ScooterGame/Tools/Accessory Prefab Scale Fixer")]
        public static void ShowWindow()
        {
            GetWindow<AccessoryPrefabScaleFixer>("Accessory Scale Fixer");
        }
        
        private void OnGUI()
        {
            GUILayout.Label("Aksesuar Prefab Scale Düzeltici", EditorStyles.boldLabel);
            GUILayout.Space(10);
            
            targetScale = EditorGUILayout.FloatField("Hedef Scale", targetScale);
            
            GUILayout.Space(10);
            
            if (GUILayout.Button("Prefab Boyutlarını Analiz Et"))
            {
                AnalyzePrefabs();
            }
            
            GUILayout.Space(5);
            
            if (GUILayout.Button("ShopItemData Scale Değerlerini Güncelle"))
            {
                UpdateShopItemDataScales();
            }
            
            GUILayout.Space(10);
            GUILayout.Label("Not: Prefab'lar genellikle Blender'dan 0.01 scale ile gelir.", EditorStyles.helpBox);
        }
        
        private void AnalyzePrefabs()
        {
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Resources/ShopPrefab" });
            
            Debug.Log($"=== Aksesuar Prefab Analizi ({prefabGuids.Length} prefab) ===");
            
            foreach (string guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                
                if (prefab == null) continue;
                
                // Bounds hesapla
                Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
                bool hasBounds = false;
                
                var renderers = prefab.GetComponentsInChildren<Renderer>(true);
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
                
                Debug.Log($"{prefab.name}: Scale={prefab.transform.localScale}, Bounds Size={size}, MaxDim={maxDimension:F4}");
            }
        }
        
        private void UpdateShopItemDataScales()
        {
            string[] assetGuids = AssetDatabase.FindAssets("t:ShopItemData", new[] { "Assets/Resources/Shop" });
            int updated = 0;
            
            foreach (string guid in assetGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var itemData = AssetDatabase.LoadAssetAtPath<ScooterGame.Shop.ShopItemData>(path);
                
                if (itemData == null || itemData.accessoryPrefab == null) continue;
                if (!itemData.IsAccessory()) continue;
                
                // Prefab bounds hesapla
                Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
                bool hasBounds = false;
                
                var renderers = itemData.accessoryPrefab.GetComponentsInChildren<Renderer>(true);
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
                
                if (!hasBounds) continue;
                
                float maxDimension = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                
                // Eğer çok küçükse scale'i hesapla
                // Hedef: yaklaşık 0.5-1.0 metre civarı bir aksesuar
                float desiredSize = 0.5f; // 50cm
                
                if (maxDimension < 0.1f && maxDimension > 0.0001f)
                {
                    float requiredScale = desiredSize / maxDimension;
                    Vector3 newScale = Vector3.one * requiredScale;
                    
                    // Mevcut scale'i koru ama ekstra çarpan ekle
                    itemData.scaleMultiplier = newScale;
                    
                    EditorUtility.SetDirty(itemData);
                    Debug.Log($"{itemData.itemId}: MaxDim={maxDimension:F4}, NewScale={newScale}");
                    updated++;
                }
                else
                {
                    Debug.Log($"{itemData.itemId}: MaxDim={maxDimension:F4} - Scale değişikliği gerekmez");
                }
            }
            
            if (updated > 0)
            {
                AssetDatabase.SaveAssets();
                Debug.Log($"=== {updated} ShopItemData güncellendi ===");
            }
            else
            {
                Debug.Log("Güncellenecek ShopItemData bulunamadı.");
            }
        }
    }
}

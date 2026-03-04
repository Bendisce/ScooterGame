#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

namespace ScooterGame.EditorTools
{
    /// <summary>
    /// Trafik araçlarına ve engellere CrashableCollider komponenti ekler.
    /// Bu komponent olmadan CrashPenalty çarpışma algılayamaz.
    /// </summary>
    public static class CrashableColliderSetup
    {
        [MenuItem("Tools/Traffic/Setup All Crashable Colliders", priority = 30)]
        public static void SetupAllCrashables()
        {
            int successCount = 0;
            
            // Traffic prefabları
            string[] trafficPaths = new string[]
            {
                "Assets/Resources/Traffic/TrafficCar_Sedan.prefab",
                "Assets/Resources/Traffic/TrafficCar_Oncoming.prefab"
            };
            
            foreach (var path in trafficPaths)
            {
                if (SetupPrefab(path, "Traffic"))
                {
                    successCount++;
                }
            }
            
            // Obstacle prefabları
            string[] obstaclePaths = System.IO.Directory.GetFiles(
                "Assets/Resources/Obstacles", "*.prefab", System.IO.SearchOption.AllDirectories);
            
            foreach (var path in obstaclePaths)
            {
                string unityPath = path.Replace("\\", "/");
                if (SetupPrefab(unityPath, "Traffic")) // Obstacles de "Traffic" tag almalı
                {
                    successCount++;
                }
            }
            
            // Ek: TrackChunks içindeki engeller
            if (System.IO.Directory.Exists("Assets/Prefabs/TrackChunks"))
            {
                string[] chunkPaths = System.IO.Directory.GetFiles(
                    "Assets/Prefabs/TrackChunks", "*.prefab", System.IO.SearchOption.AllDirectories);
                    
                foreach (var path in chunkPaths)
                {
                    string unityPath = path.Replace("\\", "/");
                    if (SetupPrefab(unityPath, "Traffic", checkForObstacle: true))
                    {
                        successCount++;
                    }
                }
            }
            
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[CrashableColliderSetup] {successCount} prefab güncellendi.");
        }
        
        [MenuItem("Tools/Traffic/Setup Traffic Prefabs Only")]
        public static void SetupTrafficOnly()
        {
            string[] trafficPaths = new string[]
            {
                "Assets/Resources/Traffic/TrafficCar_Sedan.prefab",
                "Assets/Resources/Traffic/TrafficCar_Oncoming.prefab"
            };
            
            int count = 0;
            foreach (var path in trafficPaths)
            {
                if (SetupPrefab(path, "Traffic"))
                {
                    count++;
                }
            }
            
            AssetDatabase.SaveAssets();
            Debug.Log($"[CrashableColliderSetup] {count} trafik prefabı güncellendi.");
        }
        
        private static bool SetupPrefab(string prefabPath, string tag, bool checkForObstacle = false)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                return false;
            }

            using (var editScope = new PrefabUtility.EditPrefabContentsScope(prefabPath))
            {
                var root = editScope.prefabContentsRoot;
                bool modified = false;
                string prefabName = root.name;
                
                // checkForObstacle ise sadece TrafficVehicle veya "Obstacle" içeren prefabları işle
                if (checkForObstacle)
                {
                    bool hasTraffic = root.GetComponent<TrafficVehicle>() != null;
                    bool isObstacle = prefabName.ToLower().Contains("obstacle") || 
                                     prefabName.ToLower().Contains("barrier") ||
                                     prefabName.ToLower().Contains("cone");
                    if (!hasTraffic && !isObstacle) return false;
                }
                
                // Tag'i ayarla
                if (root.tag != tag)
                {
                    root.tag = tag;
                    modified = true;
                    Debug.Log($"[CrashableColliderSetup] {prefabName}: Tag = '{tag}' ayarlandı.");
                }
                
                // Root'a veya collider'lara CrashableCollider ekle
                // Önce root'ta var mı kontrol et
                if (root.GetComponent<CrashableCollider>() == null)
                {
                    // Non-trigger collider'ları bul
                    Collider[] colliders = root.GetComponentsInChildren<Collider>(includeInactive: false);
                    List<Collider> bodyColliders = new List<Collider>();
                    
                    foreach (var col in colliders)
                    {
                        if (col != null && !col.isTrigger)
                        {
                            bodyColliders.Add(col);
                        }
                    }
                    
                    if (bodyColliders.Count > 0)
                    {
                        // İlk non-trigger collider'a veya root'a CrashableCollider ekle
                        // En iyisi root'a eklemek (allowParentMarker sayesinde çalışır)
                        root.AddComponent<CrashableCollider>();
                        modified = true;
                        Debug.Log($"[CrashableColliderSetup] {prefabName}: CrashableCollider eklendi.");
                    }
                    else
                    {
                        Debug.LogWarning($"[CrashableColliderSetup] {prefabName}: Non-trigger collider bulunamadı!");
                    }
                }
                else
                {
                    Debug.Log($"[CrashableColliderSetup] {prefabName}: CrashableCollider zaten var.");
                }
                
                if (modified)
                {
                    EditorUtility.SetDirty(root);
                }
                
                return modified;
            }
        }
    }
}
#endif

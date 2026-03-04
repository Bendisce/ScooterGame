using UnityEngine;
using UnityEditor;

namespace ScooterGame.Editor
{
    /// <summary>
    /// Obstacle prefab'larına BoxCollider ekler.
    /// MeshCollider, Physics.ComputePenetration ile güvenilir çalışmadığı için
    /// tüm obstacle'lara BoxCollider eklenmeli.
    /// </summary>
    public static class ObstacleColliderSetup
    {
        [MenuItem("Tools/Obstacles/Add BoxColliders to All Obstacles")]
        public static void AddBoxCollidersToObstacles()
        {
            string[] obstaclePaths = new string[]
            {
                "Assets/Resources/Obstacles/SM_Env_WaterEdge_Pipe_01.prefab"
            };

            int modified = 0;

            foreach (string path in obstaclePaths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    Debug.LogWarning($"[ObstacleColliderSetup] Prefab bulunamadı: {path}");
                    continue;
                }

                // Prefab'ı düzenleme modunda aç
                string assetPath = AssetDatabase.GetAssetPath(prefab);
                GameObject instance = PrefabUtility.LoadPrefabContents(assetPath);

                bool changed = false;

                // Root objeye BoxCollider ekle (yoksa)
                if (instance.GetComponent<BoxCollider>() == null)
                {
                    // Tüm renderer'ların bounds'unu hesapla
                    Bounds combinedBounds = new Bounds(instance.transform.position, Vector3.zero);
                    bool hasBounds = false;

                    Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
                    foreach (var renderer in renderers)
                    {
                        if (hasBounds)
                        {
                            combinedBounds.Encapsulate(renderer.bounds);
                        }
                        else
                        {
                            combinedBounds = renderer.bounds;
                            hasBounds = true;
                        }
                    }

                    // MeshCollider'lardan da bounds al
                    MeshCollider[] meshColliders = instance.GetComponentsInChildren<MeshCollider>();
                    foreach (var mc in meshColliders)
                    {
                        if (hasBounds)
                        {
                            combinedBounds.Encapsulate(mc.bounds);
                        }
                        else
                        {
                            combinedBounds = mc.bounds;
                            hasBounds = true;
                        }
                    }

                    if (hasBounds)
                    {
                        BoxCollider box = instance.AddComponent<BoxCollider>();
                        // Local space'e çevir
                        box.center = instance.transform.InverseTransformPoint(combinedBounds.center);
                        box.size = combinedBounds.size;
                        box.isTrigger = false; // Fiziksel çarpışma için
                        
                        Debug.Log($"[ObstacleColliderSetup] {prefab.name}: BoxCollider eklendi. Center={box.center}, Size={box.size}");
                        changed = true;
                    }
                }
                else
                {
                    Debug.Log($"[ObstacleColliderSetup] {prefab.name}: Zaten BoxCollider var.");
                }

                // CrashableCollider marker ekle (yoksa)
                if (instance.GetComponent<CrashableCollider>() == null)
                {
                    instance.AddComponent<CrashableCollider>();
                    Debug.Log($"[ObstacleColliderSetup] {prefab.name}: CrashableCollider eklendi.");
                    changed = true;
                }

                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(instance, assetPath);
                    modified++;
                }

                PrefabUtility.UnloadPrefabContents(instance);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[ObstacleColliderSetup] Tamamlandı. {modified} prefab güncellendi.");
        }

        [MenuItem("Tools/Obstacles/Add BoxCollider to SM_Env_WaterEdge_Pipe_01")]
        public static void AddBoxColliderToPipe()
        {
            string path = "Assets/Resources/Obstacles/SM_Env_WaterEdge_Pipe_01.prefab";
            
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogError($"[ObstacleColliderSetup] Prefab bulunamadı: {path}");
                return;
            }

            string assetPath = AssetDatabase.GetAssetPath(prefab);
            GameObject instance = PrefabUtility.LoadPrefabContents(assetPath);

            // Mevcut BoxCollider'ları kontrol et
            BoxCollider existingBox = instance.GetComponent<BoxCollider>();
            if (existingBox != null)
            {
                Debug.Log($"[ObstacleColliderSetup] {prefab.name}: Zaten root'ta BoxCollider var. Size={existingBox.size}");
            }
            else
            {
                // Tüm child MeshCollider'ların bounds'unu hesapla
                Bounds combinedBounds = new Bounds(Vector3.zero, Vector3.zero);
                bool hasBounds = false;

                MeshCollider[] meshColliders = instance.GetComponentsInChildren<MeshCollider>();
                Debug.Log($"[ObstacleColliderSetup] {prefab.name}: {meshColliders.Length} MeshCollider bulundu.");

                foreach (var mc in meshColliders)
                {
                    if (mc.sharedMesh != null)
                    {
                        Bounds localBounds = mc.sharedMesh.bounds;
                        // World space'e çevir
                        Vector3 worldCenter = mc.transform.TransformPoint(localBounds.center);
                        Vector3 worldSize = Vector3.Scale(localBounds.size, mc.transform.lossyScale);
                        Bounds worldBounds = new Bounds(worldCenter, worldSize);

                        if (hasBounds)
                        {
                            combinedBounds.Encapsulate(worldBounds);
                        }
                        else
                        {
                            combinedBounds = worldBounds;
                            hasBounds = true;
                        }
                    }
                }

                if (hasBounds)
                {
                    BoxCollider box = instance.AddComponent<BoxCollider>();
                    // Root'un local space'ine çevir
                    box.center = instance.transform.InverseTransformPoint(combinedBounds.center);
                    // Size'ı local scale'e göre ayarla
                    Vector3 localSize = combinedBounds.size;
                    if (instance.transform.lossyScale.x != 0) localSize.x /= instance.transform.lossyScale.x;
                    if (instance.transform.lossyScale.y != 0) localSize.y /= instance.transform.lossyScale.y;
                    if (instance.transform.lossyScale.z != 0) localSize.z /= instance.transform.lossyScale.z;
                    box.size = localSize;
                    box.isTrigger = false;
                    
                    Debug.Log($"[ObstacleColliderSetup] {prefab.name}: BoxCollider eklendi. Center={box.center}, Size={box.size}");
                }
                else
                {
                    // Manuel değerler kullan
                    BoxCollider box = instance.AddComponent<BoxCollider>();
                    box.center = new Vector3(0, 0.5f, 0);
                    box.size = new Vector3(2f, 1f, 2f);
                    box.isTrigger = false;
                    Debug.Log($"[ObstacleColliderSetup] {prefab.name}: Manuel BoxCollider eklendi (bounds hesaplanamadı).");
                }
            }

            // CrashableCollider marker ekle (yoksa)
            if (instance.GetComponent<CrashableCollider>() == null)
            {
                instance.AddComponent<CrashableCollider>();
                Debug.Log($"[ObstacleColliderSetup] {prefab.name}: CrashableCollider eklendi.");
            }

            PrefabUtility.SaveAsPrefabAsset(instance, assetPath);
            PrefabUtility.UnloadPrefabContents(instance);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[ObstacleColliderSetup] SM_Env_WaterEdge_Pipe_01 güncellendi.");
        }
    }
}

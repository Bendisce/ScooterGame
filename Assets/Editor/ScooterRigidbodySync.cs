#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ScooterGame.EditorTools
{
    /// <summary>
    /// Tüm Net prefablarının Rigidbody ayarlarını NetPlayerScooter ile senkronize eder.
    /// Bu titremeyi azaltmak için kritik.
    /// </summary>
    public static class ScooterRigidbodySync
    {
        [MenuItem("Tools/Net/Sync Rigidbody Settings (Fix Shake)", priority = 25)]
        public static void SyncAllRigidbodies()
        {
            // NetPlayerScooter ayarları (referans):
            // m_UseGravity: 0
            // m_IsKinematic: 1
            // m_Interpolate: 0 (None)
            // m_CollisionDetection: varsayılan veya ContinuousSpeculative

            string[] prefabPaths = new string[]
            {
                "Assets/Resources/Net/Vehicle01_Vespa.prefab",
                "Assets/Resources/Net/C125 - MM.prefab",
                "Assets/Resources/Net/SuperMotors_2_.prefab",
                "Assets/Resources/Net/SuperMotors_8_.prefab",
                "Assets/Resources/Net/SuperMotors_9_.prefab"
            };

            int fixedCount = 0;
            foreach (var path in prefabPaths)
            {
                if (FixPrefabRigidbody(path))
                {
                    fixedCount++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ScooterRigidbodySync] {fixedCount} prefab'ın Rigidbody ayarları düzeltildi.");
        }

        private static bool FixPrefabRigidbody(string prefabPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[ScooterRigidbodySync] Prefab bulunamadı: {prefabPath}");
                return false;
            }

            using (var editScope = new PrefabUtility.EditPrefabContentsScope(prefabPath))
            {
                var root = editScope.prefabContentsRoot;
                var rb = root.GetComponent<Rigidbody>();

                if (rb == null)
                {
                    Debug.LogWarning($"[ScooterRigidbodySync] Rigidbody bulunamadı: {prefabPath}");
                    return false;
                }

                bool modified = false;
                string prefabName = root.name;

                // NetPlayerScooter ile aynı ayarları uygula
                if (rb.useGravity != false)
                {
                    rb.useGravity = false;
                    modified = true;
                }

                if (rb.isKinematic != true)
                {
                    rb.isKinematic = true;
                    modified = true;
                }

                // Interpolate = None (0) - kritik titreme düzeltmesi!
                if (rb.interpolation != RigidbodyInterpolation.None)
                {
                    rb.interpolation = RigidbodyInterpolation.None;
                    modified = true;
                }

                // CollisionDetection = ContinuousSpeculative (en güvenli)
                if (rb.collisionDetectionMode != CollisionDetectionMode.ContinuousSpeculative)
                {
                    rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                    modified = true;
                }

                if (modified)
                {
                    EditorUtility.SetDirty(root);
                    Debug.Log($"[ScooterRigidbodySync] {prefabName}: Rigidbody ayarları senkronize edildi (UseGravity=false, Interpolate=None)");
                }
                else
                {
                    Debug.Log($"[ScooterRigidbodySync] {prefabName}: Zaten doğru ayarlanmış.");
                }

                return modified;
            }
        }
    }
}
#endif

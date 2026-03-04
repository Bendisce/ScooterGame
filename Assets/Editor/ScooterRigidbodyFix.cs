#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ScooterGame.EditorTools
{
    /// <summary>
    /// Net prefablarındaki Rigidbody ayarlarını NetPlayerScooter ile uyumlu hale getirir.
    /// </summary>
    public static class ScooterRigidbodyFix
    {
        [MenuItem("Tools/Net/Fix All Scooter Rigidbodies", priority = 25)]
        public static void FixAllRigidbodies()
        {
            string[] prefabPaths = new string[]
            {
                "Assets/Resources/Net/Vehicle01_Vespa.prefab",
                "Assets/Resources/Net/SuperMotors_2_.prefab",
                "Assets/Resources/Net/SuperMotors_8_.prefab",
                "Assets/Resources/Net/SuperMotors_9_.prefab"
            };

            int successCount = 0;
            foreach (var path in prefabPaths)
            {
                if (FixPrefabRigidbody(path))
                {
                    successCount++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ScooterRigidbodyFix] {successCount}/{prefabPaths.Length} prefab Rigidbody düzeltildi.");
        }

        private static bool FixPrefabRigidbody(string prefabPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[ScooterRigidbodyFix] Prefab bulunamadı: {prefabPath}");
                return false;
            }

            using (var editScope = new PrefabUtility.EditPrefabContentsScope(prefabPath))
            {
                var root = editScope.prefabContentsRoot;
                var rb = root.GetComponent<Rigidbody>();

                if (rb == null)
                {
                    Debug.LogError($"[ScooterRigidbodyFix] Rigidbody bulunamadı: {prefabPath}");
                    return false;
                }

                bool modified = false;

                // NetPlayerScooter ile aynı ayarlar:
                // m_Mass: 1
                // m_IsKinematic: true
                // m_CollisionDetection: ContinuousDynamic (3)

                if (rb.mass != 1f)
                {
                    rb.mass = 1f;
                    modified = true;
                    Debug.Log($"[ScooterRigidbodyFix] {root.name}: mass = 1");
                }

                if (!rb.isKinematic)
                {
                    rb.isKinematic = true;
                    modified = true;
                    Debug.Log($"[ScooterRigidbodyFix] {root.name}: isKinematic = true");
                }

                if (rb.collisionDetectionMode != CollisionDetectionMode.ContinuousDynamic)
                {
                    rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                    modified = true;
                    Debug.Log($"[ScooterRigidbodyFix] {root.name}: collisionDetection = ContinuousDynamic");
                }

                // Ek Rigidbody ayarları (NetPlayerScooter'dan)
                if (rb.interpolation != RigidbodyInterpolation.Interpolate)
                {
                    rb.interpolation = RigidbodyInterpolation.Interpolate;
                    modified = true;
                    Debug.Log($"[ScooterRigidbodyFix] {root.name}: interpolation = Interpolate");
                }

                if (!modified)
                {
                    Debug.Log($"[ScooterRigidbodyFix] {root.name}: Zaten doğru ayarlanmış.");
                }

                return true;
            }
        }
    }
}
#endif

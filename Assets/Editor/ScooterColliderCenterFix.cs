#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ScooterGame.EditorTools
{
    /// <summary>
    /// Scooter prefablarının BoxCollider center değerlerini düzeltir.
    /// Collider merkezi yerden yukarıda olmalı (y > 0) aksi halde çarpışma algılanmaz.
    /// </summary>
    public static class ScooterColliderCenterFix
    {
        // NetPlayerScooter referans değerleri
        private const float TARGET_CENTER_Y = 0.5f;
        
        [MenuItem("Tools/Net/Fix Collider Centers (Collision Fix)", priority = 27)]
        public static void FixAllColliderCenters()
        {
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
                if (FixPrefabColliderCenter(path))
                {
                    fixedCount++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ScooterColliderCenterFix] {fixedCount} prefab'ın collider merkezi düzeltildi.");
        }

        private static bool FixPrefabColliderCenter(string prefabPath)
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

                // Root'taki BoxCollider'ı bul (non-trigger olan)
                var boxColliders = root.GetComponents<BoxCollider>();
                BoxCollider bodyCollider = null;
                
                foreach (var col in boxColliders)
                {
                    if (!col.isTrigger)
                    {
                        bodyCollider = col;
                        break;
                    }
                }

                if (bodyCollider == null)
                {
                    // Child'larda ara
                    var childColliders = root.GetComponentsInChildren<BoxCollider>(includeInactive: false);
                    foreach (var col in childColliders)
                    {
                        if (!col.isTrigger)
                        {
                            bodyCollider = col;
                            break;
                        }
                    }
                }

                if (bodyCollider == null)
                {
                    Debug.LogWarning($"[ScooterColliderCenterFix] {prefabName}: Non-trigger BoxCollider bulunamadı.");
                    return false;
                }

                Vector3 center = bodyCollider.center;
                Vector3 size = bodyCollider.size;
                
                // Y merkezi çok düşükse düzelt
                // Hedef: center.y yaklaşık 0.5 olmalı (araç yerden yukarıda)
                if (center.y < 0.3f)
                {
                    float oldY = center.y;
                    center.y = TARGET_CENTER_Y;
                    bodyCollider.center = center;
                    modified = true;
                    Debug.Log($"[ScooterColliderCenterFix] {prefabName}: Collider center.y düzeltildi: {oldY:F2} -> {TARGET_CENTER_Y:F2}");
                }
                else
                {
                    Debug.Log($"[ScooterColliderCenterFix] {prefabName}: Collider center.y = {center.y:F2} (OK)");
                }

                if (modified)
                {
                    EditorUtility.SetDirty(bodyCollider);
                }

                return modified;
            }
        }
    }
}
#endif

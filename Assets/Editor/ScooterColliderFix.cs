#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ScooterGame.EditorTools
{
    /// <summary>
    /// Net prefablarındaki BoxCollider ayarlarını NetPlayerScooter ile uyumlu hale getirir.
    /// </summary>
    public static class ScooterColliderFix
    {
        [MenuItem("Tools/Net/Fix All Scooter Colliders", priority = 26)]
        public static void FixAllColliders()
        {
            string[] prefabPaths = new string[]
            {
                "Assets/Resources/Net/SuperMotors_2_.prefab",
                "Assets/Resources/Net/SuperMotors_8_.prefab",
                "Assets/Resources/Net/SuperMotors_9_.prefab"
            };

            int successCount = 0;
            foreach (var path in prefabPaths)
            {
                if (FixPrefabCollider(path))
                {
                    successCount++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ScooterColliderFix] {successCount}/{prefabPaths.Length} prefab BoxCollider düzeltildi.");
        }

        private static bool FixPrefabCollider(string prefabPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[ScooterColliderFix] Prefab bulunamadı: {prefabPath}");
                return false;
            }

            using (var editScope = new PrefabUtility.EditPrefabContentsScope(prefabPath))
            {
                var root = editScope.prefabContentsRoot;
                var boxCollider = root.GetComponent<BoxCollider>();

                if (boxCollider == null)
                {
                    Debug.LogError($"[ScooterColliderFix] BoxCollider bulunamadı: {prefabPath}");
                    return false;
                }

                bool modified = false;

                // NetPlayerScooter ile uyumlu ayarlar:
                // Center Y değeri en az Size.y / 2 olmalı ki yol ile çakışmasın
                // NetPlayerScooter: Size (0.21, 1, 1.1), Center (0, 0.5, 0.25)
                
                Vector3 currentCenter = boxCollider.center;
                Vector3 currentSize = boxCollider.size;
                
                // Y center'ı düzelt - collider yolun üstünde olmalı
                // Minimum Y center = size.y / 2 (collider'ın alt yüzü tam yerde olur)
                // Ama biraz daha yukarıda olması iyi - 0.4-0.5 ideal
                float minYCenter = currentSize.y / 2f;
                float idealYCenter = Mathf.Max(0.4f, minYCenter);
                
                // X ve Z center'ı da düzelt - merkezde olmalı (NetPlayerScooter gibi)
                bool needsXZFix = Mathf.Abs(currentCenter.x) > 0.1f || Mathf.Abs(currentCenter.z) > 0.3f;
                
                if (currentCenter.y < idealYCenter || needsXZFix)
                {
                    Vector3 oldCenter = currentCenter;
                    currentCenter.y = Mathf.Max(currentCenter.y, idealYCenter);
                    
                    // X'i sıfırla, Z'yi makul aralıkta tut
                    if (Mathf.Abs(currentCenter.x) > 0.1f)
                    {
                        currentCenter.x = 0f;
                    }
                    if (Mathf.Abs(currentCenter.z) > 0.3f)
                    {
                        currentCenter.z = Mathf.Clamp(currentCenter.z, -0.25f, 0.25f);
                    }
                    
                    boxCollider.center = currentCenter;
                    modified = true;
                    Debug.Log($"[ScooterColliderFix] {root.name}: center düzeltildi: {oldCenter} -> {currentCenter}");
                }

                // Size kontrolü - çok küçükse NetPlayerScooter'a yakınlaştır
                if (currentSize.y < 0.8f)
                {
                    currentSize.y = 1f;
                    boxCollider.size = currentSize;
                    modified = true;
                    Debug.Log($"[ScooterColliderFix] {root.name}: size.y = 1");
                }

                if (!modified)
                {
                    Debug.Log($"[ScooterColliderFix] {root.name}: Zaten doğru ayarlanmış. Center: {boxCollider.center}, Size: {boxCollider.size}");
                }
                else
                {
                    Debug.Log($"[ScooterColliderFix] {root.name}: Center: {boxCollider.center}, Size: {boxCollider.size}");
                }

                return true;
            }
        }
    }
}
#endif

#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ScooterGame.EditorTools
{
    /// <summary>
    /// Net prefablarındaki BoxCollider ayarlarını orijinal haline döndürür.
    /// </summary>
    public static class ScooterColliderRevert
    {
        [MenuItem("Tools/Net/Revert All Scooter Colliders to Original", priority = 27)]
        public static void RevertAllColliders()
        {
            // Orijinal değerler (ilk dosya okumalarından)
            RevertPrefabCollider("Assets/Resources/Net/SuperMotors_2_.prefab", 
                new Vector3(0.5f, 0.8f, 1.5f), new Vector3(0, 0, 0));
            
            RevertPrefabCollider("Assets/Resources/Net/SuperMotors_8_.prefab", 
                new Vector3(0.4869202f, 0.67230886f, 1.6296734f), new Vector3(-0.5623444f, -0.046792526f, -0.49287128f));
            
            RevertPrefabCollider("Assets/Resources/Net/SuperMotors_9_.prefab", 
                new Vector3(0.5f, 0.5741303f, 1.624057f), new Vector3(0, 0.015476346f, -0.003291294f));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ScooterColliderRevert] Tüm collider'lar orijinal haline döndürüldü.");
        }

        private static void RevertPrefabCollider(string prefabPath, Vector3 originalSize, Vector3 originalCenter)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[ScooterColliderRevert] Prefab bulunamadı: {prefabPath}");
                return;
            }

            using (var editScope = new PrefabUtility.EditPrefabContentsScope(prefabPath))
            {
                var root = editScope.prefabContentsRoot;
                var boxCollider = root.GetComponent<BoxCollider>();

                if (boxCollider == null)
                {
                    Debug.LogError($"[ScooterColliderRevert] BoxCollider bulunamadı: {prefabPath}");
                    return;
                }

                boxCollider.size = originalSize;
                boxCollider.center = originalCenter;
                Debug.Log($"[ScooterColliderRevert] {root.name}: Size={originalSize}, Center={originalCenter}");
            }
        }
    }
}
#endif

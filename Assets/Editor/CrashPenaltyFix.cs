#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ScooterGame.EditorTools
{
    /// <summary>
    /// CrashPenalty'nin scooter referansını kendi prefab'ındaki ScooterController'a ayarlar.
    /// Bu olmadan çarpışma algılama düzgün çalışmaz.
    /// </summary>
    public static class CrashPenaltyFix
    {
        [MenuItem("Tools/Net/Fix CrashPenalty References", priority = 26)]
        public static void FixAllCrashPenaltyReferences()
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
                if (FixPrefabCrashPenalty(path))
                {
                    fixedCount++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[CrashPenaltyFix] {fixedCount} prefab'ın CrashPenalty referansları düzeltildi.");
        }

        private static bool FixPrefabCrashPenalty(string prefabPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[CrashPenaltyFix] Prefab bulunamadı: {prefabPath}");
                return false;
            }

            using (var editScope = new PrefabUtility.EditPrefabContentsScope(prefabPath))
            {
                var root = editScope.prefabContentsRoot;
                var crashPenalty = root.GetComponent<CrashPenalty>();
                var scooterController = root.GetComponent<ScooterController>();

                if (crashPenalty == null)
                {
                    Debug.LogWarning($"[CrashPenaltyFix] CrashPenalty bulunamadı: {prefabPath}");
                    return false;
                }

                if (scooterController == null)
                {
                    Debug.LogWarning($"[CrashPenaltyFix] ScooterController bulunamadı: {prefabPath}");
                    return false;
                }

                bool modified = false;
                string prefabName = root.name;

                // SerializedObject kullanarak private/serialized field'ları düzenle
                var so = new SerializedObject(crashPenalty);
                
                var scooterProp = so.FindProperty("scooter");
                if (scooterProp != null)
                {
                    // Mevcut referansı kontrol et
                    if (scooterProp.objectReferenceValue != scooterController)
                    {
                        scooterProp.objectReferenceValue = scooterController;
                        modified = true;
                        Debug.Log($"[CrashPenaltyFix] {prefabName}: scooter referansı kendi ScooterController'a ayarlandı.");
                    }
                    else
                    {
                        Debug.Log($"[CrashPenaltyFix] {prefabName}: scooter referansı zaten doğru.");
                    }
                }

                // matchController, scoreManager, powerupManager, cameraFollow'u null yap
                // Bunlar runtime'da FindFirstObjectByType ile bulunacak
                var matchProp = so.FindProperty("matchController");
                if (matchProp != null && matchProp.objectReferenceValue != null)
                {
                    matchProp.objectReferenceValue = null;
                    modified = true;
                }

                var scoreProp = so.FindProperty("scoreManager");
                if (scoreProp != null && scoreProp.objectReferenceValue != null)
                {
                    scoreProp.objectReferenceValue = null;
                    modified = true;
                }

                var powerupProp = so.FindProperty("powerupManager");
                if (powerupProp != null && powerupProp.objectReferenceValue != null)
                {
                    powerupProp.objectReferenceValue = null;
                    modified = true;
                }

                var cameraProp = so.FindProperty("cameraFollow");
                if (cameraProp != null && cameraProp.objectReferenceValue != null)
                {
                    cameraProp.objectReferenceValue = null;
                    modified = true;
                }

                if (modified)
                {
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(root);
                }

                return modified;
            }
        }
    }
}
#endif

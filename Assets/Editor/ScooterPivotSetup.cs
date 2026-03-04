#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

namespace ScooterGame.EditorTools
{
    /// <summary>
    /// Net prefablarındaki ScooterController'ın bodyPivot ve steeringPivot değerlerini ayarlar.
    /// </summary>
    public static class ScooterPivotSetup
    {
        [MenuItem("Tools/Net/Setup All Scooter Pivots", priority = 20)]
        public static void SetupAllPivots()
        {
            string[] prefabPaths = new string[]
            {
                "Assets/Resources/Net/Vehicle01_Vespa.prefab",
                "Assets/Resources/Net/C125 - MM.prefab",
                "Assets/Resources/Net/SuperMotors_2_.prefab",
                "Assets/Resources/Net/SuperMotors_8_.prefab",
                "Assets/Resources/Net/SuperMotors_9_.prefab"
            };

            int successCount = 0;
            foreach (var path in prefabPaths)
            {
                if (SetupPrefabPivots(path))
                {
                    successCount++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ScooterPivotSetup] {successCount}/{prefabPaths.Length} prefab başarıyla güncellendi.");
        }

        [MenuItem("Tools/Net/Setup Vehicle01_Vespa Pivots")]
        public static void SetupVespa() => SetupPrefabPivots("Assets/Resources/Net/Vehicle01_Vespa.prefab", true);

        [MenuItem("Tools/Net/Setup C125-MM Pivots")]
        public static void SetupC125() => SetupPrefabPivots("Assets/Resources/Net/C125 - MM.prefab", true);

        [MenuItem("Tools/Net/Setup SuperMotors_2_ Pivots")]
        public static void SetupSM2() => SetupPrefabPivots("Assets/Resources/Net/SuperMotors_2_.prefab", true);

        [MenuItem("Tools/Net/Setup SuperMotors_8_ Pivots")]
        public static void SetupSM8() => SetupPrefabPivots("Assets/Resources/Net/SuperMotors_8_.prefab", true);

        [MenuItem("Tools/Net/Setup SuperMotors_9_ Pivots")]
        public static void SetupSM9() => SetupPrefabPivots("Assets/Resources/Net/SuperMotors_9_.prefab", true);

        private static bool SetupPrefabPivots(string prefabPath, bool saveImmediately = false)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[ScooterPivotSetup] Prefab bulunamadı: {prefabPath}");
                return false;
            }

            // Prefab içeriğini açalım
            string prefabContentsPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(prefab);
            using (var editScope = new PrefabUtility.EditPrefabContentsScope(prefabPath))
            {
                var root = editScope.prefabContentsRoot;
                var scooter = root.GetComponent<ScooterController>();

                if (scooter == null)
                {
                    Debug.LogError($"[ScooterPivotSetup] ScooterController bulunamadı: {prefabPath}");
                    return false;
                }

                bool modified = false;
                string prefabName = root.name;

                // Prefab'a göre pivot objelerini bul veya oluştur
                Transform bodyPivot = null;
                Transform steeringPivot = null;

                switch (prefabName)
                {
                    case "Vehicle01_Vespa":
                        bodyPivot = FindChildRecursive(root.transform, "Helper_MainBody");
                        steeringPivot = FindChildRecursive(root.transform, "Helper_Steering");
                        break;

                    case "C125 - MM":
                        bodyPivot = FindChildRecursive(root.transform, "C125_body");
                        steeringPivot = FindChildRecursive(root.transform, "C125_handle");
                        break;

                    case "SuperMotors_2_":
                    case "SuperMotors_8_":
                    case "SuperMotors_9_":
                        // Bu modellerde pivot objeleri yok, oluşturmalıyız
                        bodyPivot = FindOrCreatePivot(root.transform, "BodyPivot", Vector3.zero);
                        steeringPivot = FindOrCreatePivot(root.transform, "SteeringPivot", new Vector3(0, 0.5f, 0.4f));
                        
                        // Steering pivot'u body pivot'un child'ı yapmalıyız
                        if (steeringPivot.parent != bodyPivot)
                        {
                            steeringPivot.SetParent(bodyPivot);
                            steeringPivot.localPosition = new Vector3(0, 0.5f, 0.4f);
                            steeringPivot.localRotation = Quaternion.identity;
                        }
                        
                        // Tüm mesh objelerini BodyPivot'un altına taşı (eğer taşınmamışsa)
                        MoveVisualChildrenUnderPivot(root.transform, bodyPivot);
                        break;

                    default:
                        Debug.LogWarning($"[ScooterPivotSetup] Bilinmeyen prefab: {prefabName}");
                        return false;
                }

                // SerializedObject kullanarak private field'ları ayarla
                var so = new SerializedObject(scooter);
                
                var bodyPivotProp = so.FindProperty("bodyPivot");
                var steeringPivotProp = so.FindProperty("steeringPivot");

                if (bodyPivotProp != null && bodyPivot != null)
                {
                    if (bodyPivotProp.objectReferenceValue != bodyPivot)
                    {
                        bodyPivotProp.objectReferenceValue = bodyPivot;
                        modified = true;
                        Debug.Log($"[ScooterPivotSetup] {prefabName}: bodyPivot = {bodyPivot.name}");
                    }
                }

                if (steeringPivotProp != null && steeringPivot != null)
                {
                    if (steeringPivotProp.objectReferenceValue != steeringPivot)
                    {
                        steeringPivotProp.objectReferenceValue = steeringPivot;
                        modified = true;
                        Debug.Log($"[ScooterPivotSetup] {prefabName}: steeringPivot = {steeringPivot.name}");
                    }
                }

                if (modified)
                {
                    so.ApplyModifiedProperties();
                }

                if (!modified)
                {
                    Debug.Log($"[ScooterPivotSetup] {prefabName}: Zaten doğru ayarlanmış.");
                }

                return true;
            }
        }

        private static Transform FindChildRecursive(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name == name)
                    return child;

                var found = FindChildRecursive(child, name);
                if (found != null)
                    return found;
            }
            return null;
        }

        private static Transform FindOrCreatePivot(Transform root, string pivotName, Vector3 localPosition)
        {
            var existing = FindChildRecursive(root, pivotName);
            if (existing != null)
                return existing;

            var pivotGO = new GameObject(pivotName);
            pivotGO.transform.SetParent(root);
            pivotGO.transform.localPosition = localPosition;
            pivotGO.transform.localRotation = Quaternion.identity;
            pivotGO.transform.localScale = Vector3.one;
            
            Debug.Log($"[ScooterPivotSetup] Yeni pivot oluşturuldu: {pivotName}");
            return pivotGO.transform;
        }

        private static void MoveVisualChildrenUnderPivot(Transform root, Transform bodyPivot)
        {
            // Root'un doğrudan child'larını topla (BodyPivot hariç)
            List<Transform> childrenToMove = new List<Transform>();
            
            foreach (Transform child in root)
            {
                // BodyPivot, SteeringPivot ve özel objeler hariç
                if (child == bodyPivot) continue;
                if (child.name == "BodyPivot" || child.name == "SteeringPivot") continue;
                if (child.name.Contains("NearMiss") || child.name.Contains("SeatAnchor")) continue;
                if (child.name == "GameObject") continue; // Collider veya diğer yardımcı objeler
                
                // Sadece MeshRenderer veya SkinnedMeshRenderer olan objeleri taşı
                if (child.GetComponent<MeshRenderer>() != null || 
                    child.GetComponent<SkinnedMeshRenderer>() != null ||
                    child.GetComponentInChildren<MeshRenderer>() != null)
                {
                    childrenToMove.Add(child);
                }
            }

            foreach (var child in childrenToMove)
            {
                child.SetParent(bodyPivot);
            }

            if (childrenToMove.Count > 0)
            {
                Debug.Log($"[ScooterPivotSetup] {childrenToMove.Count} mesh objesi BodyPivot altına taşındı.");
            }
        }
    }
}
#endif

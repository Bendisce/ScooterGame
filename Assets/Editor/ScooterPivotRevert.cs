#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

namespace ScooterGame.EditorTools
{
    /// <summary>
    /// ScooterPivotSetup tarafından yapılan değişiklikleri geri alır.
    /// BodyPivot/SteeringPivot referanslarını null yapar ve oluşturulan pivot objelerini siler,
    /// mesh'leri tekrar root'un doğrudan child'ları yapar.
    /// </summary>
    public static class ScooterPivotRevert
    {
        [MenuItem("Tools/Net/Revert All Pivot Changes (Full Reset)", priority = 28)]
        public static void RevertAllPivots()
        {
            string[] prefabPaths = new string[]
            {
                "Assets/Resources/Net/SuperMotors_2_.prefab",
                "Assets/Resources/Net/SuperMotors_8_.prefab",
                "Assets/Resources/Net/SuperMotors_9_.prefab",
                "Assets/Resources/Net/Vehicle01_Vespa.prefab",
                "Assets/Resources/Net/C125 - MM.prefab"
            };

            int successCount = 0;
            foreach (var path in prefabPaths)
            {
                if (RevertPrefabPivots(path))
                {
                    successCount++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ScooterPivotRevert] {successCount}/{prefabPaths.Length} prefab pivot değişiklikleri geri alındı.");
        }

        private static bool RevertPrefabPivots(string prefabPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[ScooterPivotRevert] Prefab bulunamadı: {prefabPath}");
                return false;
            }

            using (var editScope = new PrefabUtility.EditPrefabContentsScope(prefabPath))
            {
                var root = editScope.prefabContentsRoot;
                var scooter = root.GetComponent<ScooterController>();

                if (scooter == null)
                {
                    Debug.LogError($"[ScooterPivotRevert] ScooterController bulunamadı: {prefabPath}");
                    return false;
                }

                // 1. BodyPivot'u bul
                Transform bodyPivot = root.transform.Find("BodyPivot");
                Transform steeringPivot = bodyPivot?.Find("SteeringPivot");
                
                if (bodyPivot == null)
                {
                    Debug.Log($"[ScooterPivotRevert] {root.name}: BodyPivot bulunamadı, zaten temiz.");
                    // Yine de ScooterController referanslarını temizle
                    ClearScooterPivotReferences(scooter);
                    return true;
                }

                // 2. BodyPivot'un child'larını root'a taşı (SteeringPivot hariç)
                List<Transform> childrenToMove = new List<Transform>();
                foreach (Transform child in bodyPivot)
                {
                    if (child.name != "SteeringPivot")
                    {
                        childrenToMove.Add(child);
                    }
                }

                foreach (var child in childrenToMove)
                {
                    child.SetParent(root.transform, true); // worldPositionStays = true
                }
                Debug.Log($"[ScooterPivotRevert] {root.name}: {childrenToMove.Count} mesh objesi root'a taşındı.");

                // 3. SteeringPivot'u sil
                if (steeringPivot != null)
                {
                    Object.DestroyImmediate(steeringPivot.gameObject);
                    Debug.Log($"[ScooterPivotRevert] {root.name}: SteeringPivot silindi.");
                }

                // 4. BodyPivot'u sil
                Object.DestroyImmediate(bodyPivot.gameObject);
                Debug.Log($"[ScooterPivotRevert] {root.name}: BodyPivot silindi.");

                // 5. ScooterController referanslarını null yap
                ClearScooterPivotReferences(scooter);

                return true;
            }
        }

        private static void ClearScooterPivotReferences(ScooterController scooter)
        {
            var so = new SerializedObject(scooter);
            var bodyPivotProp = so.FindProperty("bodyPivot");
            var steeringPivotProp = so.FindProperty("steeringPivot");

            if (bodyPivotProp != null)
            {
                bodyPivotProp.objectReferenceValue = null;
            }
            if (steeringPivotProp != null)
            {
                steeringPivotProp.objectReferenceValue = null;
            }
            so.ApplyModifiedProperties();
            Debug.Log($"[ScooterPivotRevert] ScooterController pivot referansları temizlendi.");
        }
    }
}
#endif

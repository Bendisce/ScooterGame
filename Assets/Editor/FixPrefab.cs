using UnityEngine;
using UnityEditor;

public class FixPrefab
{
    [MenuItem("Tools/FixSuperMotors7")]
    public static void Fix()
    {
        string path = "Assets/Resources/Net/SuperMotors_7_.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            Debug.LogError("Prefab not found at " + path);
            return;
        }

        using (var editScope = new PrefabUtility.EditPrefabContentsScope(path))
        {
            GameObject root = editScope.prefabContentsRoot;
            if (root != null)
            {
                BoxCollider box = root.GetComponent<BoxCollider>();
                if (box == null)
                {
                    box = root.AddComponent<BoxCollider>();
                }

                if (box != null)
                {
                    // Fix values: Lift center up so it doesn't spawn underground
                    box.center = new Vector3(0, 0.75f, 0);
                    box.size = new Vector3(0.6f, 1.5f, 2.0f);
                    Debug.Log("Fixed SuperMotors_7_ Collider!");
                }
            }
        }
    }
}
using UnityEngine;
using UnityEditor;
using Fusion;
using ScooterGame;
using System.IO;

public class AutoSetupScooters : EditorWindow
{
    [MenuItem("Tools/Auto Setup Scooters")]
    public static void Setup()
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Resources/Net" });
        Debug.Log($"Found {guids.Length} prefabs in Assets/Resources/Net");

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject contents = PrefabUtility.LoadPrefabContents(path);

            bool changed = false;

            // 1. NetworkObject
            if (contents.GetComponent<NetworkObject>() == null)
            {
                contents.AddComponent<NetworkObject>();
                Debug.Log($"Added NetworkObject to {contents.name}");
                changed = true;
            }

            // 2. Rigidbody
            if (contents.GetComponent<Rigidbody>() == null)
            {
                var rb = contents.AddComponent<Rigidbody>();
                rb.mass = 150f;
                // Unity 6 compatibility: drag -> linearDamping
                rb.linearDamping = 0.1f;
                rb.angularDamping = 0.05f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
                Debug.Log($"Added Rigidbody to {contents.name}");
                changed = true;
            }

            // 3. BoxCollider
            if (contents.GetComponent<BoxCollider>() == null)
            {
                var col = contents.AddComponent<BoxCollider>();
                col.center = new Vector3(0, 0.5f, 0);
                col.size = new Vector3(0.5f, 1f, 2f);
                Debug.Log($"Added BoxCollider to {contents.name}");
                changed = true;
            }

            // 4. ScooterController
            if (contents.GetComponent<ScooterController>() == null)
            {
                contents.AddComponent<ScooterController>();
                Debug.Log($"Added ScooterController to {contents.name}");
                changed = true;
            }

            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                Debug.Log($"Saved changes to {contents.name}");
            }

            PrefabUtility.UnloadPrefabContents(contents);
        }
        
        AssetDatabase.Refresh();
    }
}

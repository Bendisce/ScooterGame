using UnityEngine;
using UnityEditor;
using Fusion;
using ScooterGame;
using ScooterGame.Net;
using System.Collections.Generic;

public class ScooterSetupTool : EditorWindow
{
    [MenuItem("Tools/Setup Scooters for Network")]
    public static void ShowWindow()
    {
        GetWindow<ScooterSetupTool>("Scooter Setup");
    }

    private void OnGUI()
    {
        if (GUILayout.Button("Setup All Scooters in Resources/Net"))
        {
            SetupScooters();
        }
    }

    private static void SetupScooters()
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Resources/Net" });
        int count = 0;

        foreach (var guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (prefab == null) continue;

            // We need to instantiate the prefab to modify it safely, or use PrefabUtility
            // Using PrefabUtility.LoadPrefabContents is the modern way
            GameObject contents = PrefabUtility.LoadPrefabContents(path);

            bool modified = false;

            // 1. Rigidbody
            if (!contents.GetComponent<Rigidbody>())
            {
                var rb = contents.AddComponent<Rigidbody>();
                rb.mass = 150f; // Reasonable bike mass
                rb.linearDamping = 0.1f;
                rb.angularDamping = 0.05f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                modified = true;
            }

            // 2. BoxCollider
            if (!contents.GetComponent<Collider>())
            {
                var col = contents.AddComponent<BoxCollider>();
                // Try to estimate bounds
                Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
                bool hasBounds = false;
                foreach (var renderer in contents.GetComponentsInChildren<Renderer>())
                {
                    if (!hasBounds)
                    {
                        bounds = renderer.bounds;
                        hasBounds = true;
                    }
                    else
                    {
                        bounds.Encapsulate(renderer.bounds);
                    }
                }

                if (hasBounds)
                {
                    // Convert world bounds to local space is tricky without parenting.
                    // Simple approximation:
                    col.center = new Vector3(0, 0.5f, 0);
                    col.size = new Vector3(0.5f, 1f, 2f);
                }
                else
                {
                    col.center = new Vector3(0, 0.5f, 0);
                    col.size = new Vector3(0.5f, 1f, 2f);
                }
                modified = true;
            }

            // 3. ScooterController
            if (!contents.GetComponent<ScooterController>())
            {
                contents.AddComponent<ScooterController>();
                modified = true;
            }

            // 4. NetworkObject
            if (!contents.GetComponent<NetworkObject>())
            {
                contents.AddComponent<NetworkObject>();
                modified = true;
            }

            // 5. NetworkScooter
            if (!contents.GetComponent<NetworkScooter>())
            {
                contents.AddComponent<NetworkScooter>();
                modified = true;
            }

            if (modified)
            {
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                Debug.Log($"Updated prefab: {prefab.name}");
                count++;
            }

            PrefabUtility.UnloadPrefabContents(contents);
        }

        Debug.Log($"Finished setup. Updated {count} prefabs.");
    }
}

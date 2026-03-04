using UnityEngine;
using UnityEditor;
using ScooterGame.Data;
using System.IO;
using System.Collections.Generic;

[InitializeOnLoad]
public class ScooterImporter
{
    static ScooterImporter()
    {
        EditorApplication.delayCall += ImportScooters;
    }

    [MenuItem("Tools/Import Scooters")]
    public static void ImportScooters()
    {
        string libraryPath = "Assets/Resources/ScooterLibrary.asset";
        var library = AssetDatabase.LoadAssetAtPath<ScooterLibrary>(libraryPath);
        if (library == null) 
        {
            Debug.LogError("ScooterLibrary not found at " + libraryPath);
            return;
        }

        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Resources/Net" });
        
        // Ensure the directory exists
        string dataDir = "Assets/Resources/Scooters";
        if (!Directory.Exists(dataDir))
        {
            Directory.CreateDirectory(dataDir);
        }

        foreach (var guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;

            string assetName = prefab.name + "_Data.asset";
            string assetPath = Path.Combine(dataDir, assetName).Replace("\\", "/");

            ScooterData data = AssetDatabase.LoadAssetAtPath<ScooterData>(assetPath);
            
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<ScooterData>();
                AssetDatabase.CreateAsset(data, assetPath);
            }

            data.scooterName = prefab.name;
            data.scooterID = prefab.name.Replace(" ", "_").ToLower();
            data.scooterPrefab = prefab;
            
            if (data.baseSpeed == 0) data.baseSpeed = 15;
            if (data.baseAcceleration == 0) data.baseAcceleration = 8;
            if (data.basePrice == 0) data.basePrice = 10000; // Yeni fiyat (altın)
            if (data.upgradeCostPerLevel == 0) data.upgradeCostPerLevel = 1500; // Upgrade maliyeti

            EditorUtility.SetDirty(data);
            
            if (!library.scooters.Contains(data))
            {
                library.scooters.Add(data);
            }
        }

        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
        Debug.Log($"Imported scooters. Total count: {library.scooters.Count}");
    }
}

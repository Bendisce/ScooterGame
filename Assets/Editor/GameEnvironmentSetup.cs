using UnityEngine;
using UnityEditor;
using ScooterGame;
using ScooterGame.Gameplay;
using System.IO;

public class GameEnvironmentSetup : EditorWindow
{
    [MenuItem("Tools/Setup Game Environment")]
    public static void Setup()
    {
        SetupCoinSystem();
        SetupObstacleSystem();
        SetupTrafficSystem();
        SetupMenuBackground();
    }

    private static void SetupMenuBackground()
    {
        ScooterGame.UI.MenuBackgroundController bg = FindFirstObjectByType<ScooterGame.UI.MenuBackgroundController>();
        if (bg == null)
        {
            GameObject bgObj = new GameObject("MenuBackground");
            bg = bgObj.AddComponent<ScooterGame.UI.MenuBackgroundController>();
            Undo.RegisterCreatedObjectUndo(bgObj, "Create Menu Background");
            Debug.Log("MenuBackground created.");
        }
    }

    private static void SetupCoinSystem()
    {
        SetupCoinPrefab();
        SetupCoinSpawner();
    }

    private static void SetupObstacleSystem()
    {
        SetupObstaclePrefab();
        SetupObstacleSpawner();
    }

    private static void SetupTrafficSystem()
    {
        TrafficSpawner spawner = FindFirstObjectByType<TrafficSpawner>();
        if (spawner == null)
        {
            GameObject spawnerObj = new GameObject("TrafficSpawner");
            spawner = spawnerObj.AddComponent<TrafficSpawner>();
            Undo.RegisterCreatedObjectUndo(spawnerObj, "Create Traffic Spawner");
            Debug.Log("TrafficSpawner created in scene.");
        }
    }

    #region Coin Setup
    private static void SetupCoinPrefab()
    {
        string prefabPath = "Assets/Prefabs/Coin.prefab";
        string materialPath = "Assets/Materials/CoinMaterial.mat";
        EnsureDirectories();

        GameObject coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

        if (coinPrefab == null)
        {
            GameObject coinObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            coinObj.name = "Coin";
            coinObj.transform.localScale = new Vector3(1f, 0.1f, 1f);
            coinObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            coinObj.AddComponent<Coin>();
            
            Collider col = coinObj.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;

            Material coinMat = GetOrCreateMaterial(materialPath, Color.yellow);
            Renderer renderer = coinObj.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = coinMat;

            PrefabUtility.SaveAsPrefabAsset(coinObj, prefabPath);
            GameObject.DestroyImmediate(coinObj);
            Debug.Log("Coin Prefab created.");
        }
    }

    private static void SetupCoinSpawner()
    {
        CoinSpawner spawner = FindFirstObjectByType<CoinSpawner>();
        if (spawner == null)
        {
            GameObject spawnerObj = new GameObject("CoinSpawner");
            spawner = spawnerObj.AddComponent<CoinSpawner>();
            Undo.RegisterCreatedObjectUndo(spawnerObj, "Create Coin Spawner");
        }

        SerializedObject serializedSpawner = new SerializedObject(spawner);
        SerializedProperty coinPrefabProp = serializedSpawner.FindProperty("coinPrefab");

        if (coinPrefabProp.objectReferenceValue == null)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Coin.prefab");
            if (prefab != null)
            {
                coinPrefabProp.objectReferenceValue = prefab;
                serializedSpawner.ApplyModifiedProperties();
            }
        }
    }
    #endregion

    #region Obstacle Setup
    private static void SetupObstaclePrefab()
    {
        string prefabPath = "Assets/Prefabs/Obstacle.prefab";
        string materialPath = "Assets/Materials/ObstacleMaterial.mat";
        EnsureDirectories();

        GameObject obstaclePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

        if (obstaclePrefab == null)
        {
            GameObject obsObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obsObj.name = "Obstacle";
            obsObj.transform.localScale = new Vector3(2f, 1f, 1f); // Wide barrier

            obsObj.AddComponent<Obstacle>();
            
            Collider col = obsObj.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;

            Material obsMat = GetOrCreateMaterial(materialPath, Color.red);
            Renderer renderer = obsObj.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = obsMat;

            PrefabUtility.SaveAsPrefabAsset(obsObj, prefabPath);
            GameObject.DestroyImmediate(obsObj);
            Debug.Log("Obstacle Prefab created.");
        }
    }

    private static void SetupObstacleSpawner()
    {
        ObstacleSpawner spawner = FindFirstObjectByType<ObstacleSpawner>();
        if (spawner == null)
        {
            GameObject spawnerObj = new GameObject("ObstacleSpawner");
            spawner = spawnerObj.AddComponent<ObstacleSpawner>();
            Undo.RegisterCreatedObjectUndo(spawnerObj, "Create Obstacle Spawner");
        }

        SerializedObject serializedSpawner = new SerializedObject(spawner);
        SerializedProperty prefabProp = serializedSpawner.FindProperty("obstaclePrefab");

        if (prefabProp.objectReferenceValue == null)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Obstacle.prefab");
            if (prefab != null)
            {
                prefabProp.objectReferenceValue = prefab;
                serializedSpawner.ApplyModifiedProperties();
            }
        }
    }
    #endregion

    private static void EnsureDirectories()
    {
        if (!Directory.Exists("Assets/Prefabs")) Directory.CreateDirectory("Assets/Prefabs");
        if (!Directory.Exists("Assets/Materials")) Directory.CreateDirectory("Assets/Materials");
    }

    private static Material GetOrCreateMaterial(string path, Color color)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            if (mat.shader.name == "Hidden/InternalErrorShader")
            {
                 mat = new Material(Shader.Find("Standard"));
            }
            mat.color = color;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", 0.5f);
            mat.SetFloat("_Smoothness", 0.5f);
            
            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }
}

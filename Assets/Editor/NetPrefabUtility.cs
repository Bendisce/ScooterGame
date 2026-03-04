#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Fusion;

namespace ScooterGame.EditorTools
{
    public static class NetPrefabUtility
    {
        [MenuItem("Tools/Net/Create NetPlayerScooter Prefab", priority = 10)]
        public static void CreateNetPlayerScooterPrefab()
        {
            var go = GameObject.Find("PlayerScooter");
            if (go == null)
            {
                Debug.LogError("NetPrefabUtility: Scene'de 'PlayerScooter' bulunamadı. Scootergame sahnesini açık tutun.");
                return;
            }

            // Ensure required components
            if (go.GetComponent<NetworkObject>() == null)
            {
                go.AddComponent<NetworkObject>();
            }

            var ns = go.GetComponent<ScooterGame.Net.NetworkScooter>();
            if (ns == null)
            {
                ns = go.AddComponent<ScooterGame.Net.NetworkScooter>();
            }

            // Ensure output folder
            const string folder = "Assets/Resources/Net";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder("Assets/Resources", "Net");
            }

            const string path = folder + "/NetPlayerScooter.prefab";
            PrefabUtility.SaveAsPrefabAssetAndConnect(go, path, InteractionMode.UserAction);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"NetPrefabUtility: Prefab oluşturuldu: {path}");
        }
    }
}
#endif

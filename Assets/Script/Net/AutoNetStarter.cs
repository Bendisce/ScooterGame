using UnityEngine;

namespace ScooterGame.Net
{
    /// <summary>
    /// Oyun sahnesi yüklendiğinde PlayerPrefs'ten NET_MODE okuyup otomatik Host/Client başlatır.
    /// Basit bir bootstrap; sahnede yoksa otomatik bir GameObject oluşturur.
    /// </summary>
    public class AutoNetStarter : MonoBehaviour
    {
        private const string PrefKey = "NET_MODE";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            // Prevent duplicates
            if (FindFirstObjectByType<AutoNetStarter>() != null) return; // Yeni API
            var holder = new GameObject("AutoNetStarter");
            holder.AddComponent<AutoNetStarter>();
            DontDestroyOnLoad(holder);
        }

        private void Start()
        {
            string mode = PlayerPrefs.GetString(PrefKey, string.Empty);
            if (string.IsNullOrEmpty(mode)) return;

            // Tüket ve temizle
            PlayerPrefs.DeleteKey(PrefKey);
            PlayerPrefs.Save();

            // Network runner holder oluştur
            var go = new GameObject("NetworkBootstrapHolder");
            var bootstrap = go.AddComponent<NetworkBootstrap>();
            go.AddComponent<FusionRunnerCallbacks>();

            if (mode == "HOST")
            {
                Debug.Log("[AutoNetStarter] NET_MODE=HOST -> StartHost() çağrılıyor.");
                bootstrap.StartHost();
            }
            else if (mode == "CLIENT")
            {
                Debug.Log("[AutoNetStarter] NET_MODE=CLIENT -> StartClient() çağrılıyor.");
                bootstrap.StartClient();
            }
            else
            {
                Debug.LogWarning($"[AutoNetStarter] NET_MODE bilinmeyen değer: {mode}");
            }
        }
    }
}

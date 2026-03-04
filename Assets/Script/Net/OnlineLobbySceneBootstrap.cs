using UnityEngine;
using UnityEngine.SceneManagement;

namespace ScooterGame.Net
{
    /// <summary>
    /// Ensures the OnlineLobby scene always has a NetworkBootstrap + LobbyUIController present
    /// even when the scene asset is empty. This keeps the online button functional without
    /// relying on manual scene wiring.
    /// </summary>
    internal static class OnlineLobbySceneBootstrap
    {
        private const string LobbySceneName = "OnlineLobby";
        private static bool _installed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (_installed) return;
            _installed = true;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!string.Equals(scene.name, LobbySceneName, System.StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            EnsureLobbySystems();
        }

        private static void EnsureLobbySystems()
        {
            var bootstrap = Object.FindFirstObjectByType<NetworkBootstrap>();
            if (bootstrap == null)
            {
                var holder = new GameObject("NetworkBootstrap_Auto");
                bootstrap = holder.AddComponent<NetworkBootstrap>();
                holder.AddComponent<FusionRunnerCallbacks>();
            }

            var lobbyUI = Object.FindFirstObjectByType<LobbyUIController>();
            if (lobbyUI == null)
            {
                var lobbyGO = new GameObject("LobbyUIController");
                lobbyUI = lobbyGO.AddComponent<LobbyUIController>();
            }

            lobbyUI.ShowLobby();
        }
    }
}

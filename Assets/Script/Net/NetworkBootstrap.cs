using UnityEngine;
using Fusion;
using Fusion.Sockets;

namespace ScooterGame.Net
{
    /// <summary>
    /// Photon Fusion için başlangıç/bağlan akışını başlatan basit bir başlatıcı.
    /// Fusion paketi yüklü değilse kullanıcıya yönerge loglar.
    /// </summary>
    public class NetworkBootstrap : MonoBehaviour
    {
    [SerializeField] private NetworkConfigSO config;
    private Fusion.NetworkRunner _runner;
    private Fusion.Sockets.NetAddress _preferredRegion;
        public static bool GameStartRequested; // Host oyunu başlatınca true
        public static string PendingRoomName;  // Lobby'de girilen oda adı
        private bool _forceScootergameActive = false; // Scootergame'i zorla aktif tut

        private void Awake()
        {
            // GameObject'i sahneden ayır ve DontDestroyOnLoad scene'ine taşı
            if (transform.parent != null)
            {
                transform.SetParent(null);
            }
            DontDestroyOnLoad(gameObject);
            
            if (config == null)
            {
                // Resources altından bir ayar aramayı dene
                config = Resources.Load<NetworkConfigSO>("NetworkConfig");
            }

            // Ensure CustomHornManager exists
            if (CustomHornManager.Instance == null)
            {
                GameObject go = new GameObject("CustomHornManager");
                go.AddComponent<CustomHornManager>();
            }

            // Ensure EconomyManager exists
            if (ScooterGame.Systems.EconomyManager.Instance == null)
            {
                Debug.Log("[NetworkBootstrap] Creating EconomyManager...");
                GameObject go = new GameObject("EconomyManager");
                go.AddComponent<ScooterGame.Systems.EconomyManager>();
            }
        }
        
        private void Update()
        {
            // Eğer oyun başladıysa ve aktif sahne Scootergame değilse, zorla aktif yap
            if (_forceScootergameActive)
            {
                var currentActive = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                if (currentActive.name != "Scootergame")
                {
                    var scootergame = UnityEngine.SceneManagement.SceneManager.GetSceneByName("Scootergame");
                    if (scootergame.IsValid() && scootergame.isLoaded)
                    {
                        UnityEngine.SceneManagement.SceneManager.SetActiveScene(scootergame);
                        Debug.Log($"[NetworkBootstrap] Update(): Zorla Scootergame aktif yapıldı! (eski: {currentActive.name})");
                    }
                }
            }
        }

    public async void StartHost()
    {
            if (!EnsureRunner()) return;
            
            // Şu anki sahneyi kontrol et - eğer zaten OnlineLobby'deyse Scene parametresi verme
            var currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            SceneRef? sceneToLoad = null;
            
            if (currentScene.name != "OnlineLobby")
            {
                sceneToLoad = SceneRef.FromIndex(1); // OnlineLobby'ye git
                Debug.Log("NetworkBootstrap: Host will load OnlineLobby scene.");
            }
            else
            {
                Debug.Log("NetworkBootstrap: Already in OnlineLobby, staying in current scene.");
            }
            
            var args = new Fusion.StartGameArgs
            {
                GameMode = Fusion.GameMode.Host,
                SessionName = string.IsNullOrWhiteSpace(PendingRoomName) ? GetRoomName() : PendingRoomName,
                CustomLobbyName = null,
                Scene = sceneToLoad,
                SceneManager = _runner.GetComponent<Fusion.NetworkSceneManagerDefault>()
            };
            var result = await _runner.StartGame(args);
            if (result.Ok)
            {
                Debug.Log($"NetworkBootstrap: Host started successfully. Session: {_runner.SessionInfo.Name}");
                if (CustomHornManager.Instance != null) CustomHornManager.Instance.RegisterRunner(_runner);
            }
            else
            {
                Debug.LogError($"NetworkBootstrap: Failed to start host: {result.ShutdownReason}");
            }
        }

        public async void StartClient()
        {
            if (!EnsureRunner()) return;
            
            // Şu anki sahneyi kontrol et - eğer zaten OnlineLobby'deyse Scene parametresi verme
            var currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            SceneRef? sceneToLoad = null;
            
            if (currentScene.name != "OnlineLobby")
            {
                sceneToLoad = SceneRef.FromIndex(1); // OnlineLobby'ye git
                Debug.Log("NetworkBootstrap: Client will load OnlineLobby scene.");
            }
            else
            {
                Debug.Log("NetworkBootstrap: Already in OnlineLobby, staying in current scene.");
            }
            
            var args = new Fusion.StartGameArgs
            {
                GameMode = Fusion.GameMode.Client,
                SessionName = string.IsNullOrWhiteSpace(PendingRoomName) ? GetRoomName() : PendingRoomName,
                CustomLobbyName = null,
                Scene = sceneToLoad,
                SceneManager = _runner.GetComponent<Fusion.NetworkSceneManagerDefault>()
            };
            var result = await _runner.StartGame(args);
            if (result.Ok)
            {
                Debug.Log($"NetworkBootstrap: Client joined successfully. Session: {_runner.SessionInfo.Name}");
                if (CustomHornManager.Instance != null) CustomHornManager.Instance.RegisterRunner(_runner);
            }
            else
            {
                Debug.LogError($"NetworkBootstrap: Failed to join: {result.ShutdownReason}");
            }
        }

        public void StartGameplayScene()
        {
            if (_runner == null || !_runner.IsServer)
            {
                Debug.LogWarning("NetworkBootstrap: StartGameplayScene sadece Host tarafından çağrılmalı.");
                return;
            }
            GameStartRequested = true;
            Debug.Log("NetworkBootstrap: Broadcasting LOAD_SCENE to all clients...");
            
            // Tüm client'lara LOAD_SCENE mesajı gönder (host hariç)
            var messageData = new byte[] { 0x2 }; // LoadSceneMessageId = 0x2
            foreach (var player in _runner.ActivePlayers)
            {
                // Host'un kendisine mesaj gönderme, sadece diğer oyunculara
                if (player != _runner.LocalPlayer)
                {
                    _runner.SendReliableDataToPlayer(player, ReliableKey.FromInts(99, 0), messageData);
                    Debug.Log($"NetworkBootstrap: Sent LOAD_SCENE to Player {player}");
                }
            }
            
            // Host için coroutine başlat
            StartCoroutine(LoadScootergameForHost());
        }

        private System.Collections.IEnumerator LoadScootergameForHost()
        {
            Debug.Log("[NetworkBootstrap] HOST: Scootergame yükleniyor (Coroutine)...");
            
            // Scootergame'i ADDITIVE olarak yükle
            var asyncOp = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Scootergame", UnityEngine.SceneManagement.LoadSceneMode.Additive);
            yield return asyncOp;
            
            Debug.Log("[NetworkBootstrap] HOST: Scootergame yüklendi!");
            
            // Scootergame'i aktif yap
            var scootergame = UnityEngine.SceneManagement.SceneManager.GetSceneByName("Scootergame");
            if (scootergame.IsValid() && scootergame.isLoaded)
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scootergame);
                Debug.Log($"[NetworkBootstrap] HOST: Scootergame AKTİF YAPILDI! Aktif sahne: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
            }
            
            // 1 frame bekle
            yield return null;
            
            // OnlineLobby'yi unload et
            var onlineLobby = UnityEngine.SceneManagement.SceneManager.GetSceneByName("OnlineLobby");
            if (onlineLobby.isLoaded)
            {
                Debug.Log("[NetworkBootstrap] HOST: OnlineLobby unload ediliyor...");
                var unloadOp = UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(onlineLobby);
                yield return unloadOp;
                Debug.Log("[NetworkBootstrap] HOST: OnlineLobby UNLOAD EDİLDİ!");
                
                // Tekrar Scootergame'i aktif yap
                var sg = UnityEngine.SceneManagement.SceneManager.GetSceneByName("Scootergame");
                if (sg.IsValid() && sg.isLoaded)
                {
                    UnityEngine.SceneManagement.SceneManager.SetActiveScene(sg);
                    Debug.Log($"[NetworkBootstrap] HOST: OnlineLobby unload sonrası Scootergame TEKRAR aktif! Aktif sahne: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
                }
            }
            else
            {
                Debug.LogWarning("[NetworkBootstrap] HOST: OnlineLobby zaten yüklü değil!");
            }
            
            // UI_MainMenu'yü deaktif et
            var mainMenu = UnityEngine.SceneManagement.SceneManager.GetSceneByName("UI_MainMenu");
            if (mainMenu.isLoaded)
            {
                Debug.Log("[NetworkBootstrap] HOST: UI_MainMenu objeleri deaktif ediliyor...");
                var rootObjects = mainMenu.GetRootGameObjects();
                foreach (var obj in rootObjects)
                {
                    obj.SetActive(false);
                }
                Debug.Log("[NetworkBootstrap] HOST: UI_MainMenu gizlendi!");
                
                // UI_MainMenu objelerini deaktif ettikten SONRA tekrar Scootergame'i aktif yap
                var sg2 = UnityEngine.SceneManagement.SceneManager.GetSceneByName("Scootergame");
                if (sg2.IsValid() && sg2.isLoaded)
                {
                    UnityEngine.SceneManagement.SceneManager.SetActiveScene(sg2);
                    Debug.Log($"[NetworkBootstrap] HOST: UI_MainMenu deaktif sonrası Scootergame TEKRAR aktif! Aktif sahne: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
                }
            }
            
            // Şimdi zorla aktif tutma modunu aç - her frame kontrol edecek
            _forceScootergameActive = true;
            Debug.Log("[NetworkBootstrap] HOST: Scootergame zorla aktif tutma modu AÇILDI!");

            // Spawn işlemini tetikle
            var callbacks = FusionRunnerCallbacks.Instance;
            if (callbacks != null)
            {
                Debug.Log("[NetworkBootstrap] HOST: Triggering Spawn via Instance...");
                callbacks.TriggerSpawn();
            }
            else
            {
                Debug.LogError("[NetworkBootstrap] HOST: FusionRunnerCallbacks instance not found! Cannot trigger spawn.");
            }
            
            Debug.Log($"[NetworkBootstrap] HOST: FINAL aktif sahne: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
        }

        private bool EnsureRunner()
        {
            // Eğer runner var ve kullanılabilir durumdaysa kullan
            if (_runner != null && _runner.IsRunning)
            {
                return true;
            }
            
            // Eski runner'ı temizle
            if (_runner != null)
            {
                Debug.Log("NetworkBootstrap: Destroying old NetworkRunner...");
                Destroy(_runner.gameObject);
                _runner = null;
            }
            
            // Yeni runner yarat
            var go = new GameObject("NetworkRunner");
            _runner = go.AddComponent<Fusion.NetworkRunner>();
            _runner.ProvideInput = true;
            go.AddComponent<Fusion.NetworkSceneManagerDefault>();
            
            // Runner callbacks bağla (aynı GameObject'te bir handler varsa)
            var callbacks = GetComponent<FusionRunnerCallbacks>();
            if (callbacks != null)
            {
                _runner.AddCallbacks(callbacks);
                callbacks.SetRunner(_runner);
            }
            
            TryApplyRegion();
            DontDestroyOnLoad(go); // Sahne değişikliğinde NetworkRunner'ı koru
            return _runner != null;
        }

        public Fusion.NetworkRunner GetRunner() => _runner;

        public async void JoinLobbyForListing()
        {
            if (!EnsureRunner()) return;
            Debug.Log("NetworkBootstrap: JoinSessionLobby çağrılıyor...");
            try
            {
                await _runner.JoinSessionLobby(SessionLobby.Shared);
                Debug.Log("NetworkBootstrap: JoinSessionLobby başarılı, oda listesi güncellenecek.");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"NetworkBootstrap: JoinSessionLobby failed: {e.Message}");
            }
        }

        private void TryApplyRegion()
        {
            // Not: Fusion/PhotonAppSettings ile ayarlanması tercih edilir; burada region string'i Runner üzerinden doğrudan set etmiyoruz.
            // Photon'un region seçimi AppSettings üzerinden yapılır. Bu sınıf sadece config'i taşır.
        }

        private string GetRoomName()
        {
            if (config != null && !string.IsNullOrWhiteSpace(config.defaultRoomName))
                return config.defaultRoomName;
            return "scootergame";
        }

    private void LogFusionMissing() { }
    }
}

using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ScooterGame
{
    /// <summary>
    /// Applies the launch context when the gameplay scene opens so that practice and online modes initialise correctly.
    /// Only runs in the Scootergame scene – prevents gameplay systems from spawning in Menu or Lobby scenes.
    /// </summary>
    public sealed class GameplayRuntimeInitializer : MonoBehaviour
    {
        private const string GameplaySceneName = "Scootergame";

        [Header("Optional References")]
        [SerializeField] private MatchController matchController;
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private TrafficSpawner trafficSpawner;
        [SerializeField] private TrafficSystem trafficSystem;
        [SerializeField] private Gameplay.CoinSpawner coinSpawner;
        [SerializeField] private Gameplay.ObstacleSpawner obstacleSpawner;
        [SerializeField] private Systems.CurvedWorldController curvedWorldController;

        private void Awake()
        {
            // Safety: only initialise gameplay systems when in the gameplay scene
            string activeScene = SceneManager.GetActiveScene().name;
            if (!string.Equals(activeScene, GameplaySceneName, StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogWarning($"GameplayRuntimeInitializer: Skipping – active scene is '{activeScene}', not '{GameplaySceneName}'.");
                return;
            }

            CacheDependencies();
            EnsureMatchController();
            EnsureAudioManager();
            EnsureCoinSpawner();
            EnsureObstacleSpawner();
            EnsurePlayerSpawner();
            EnsureTrafficSystem();
            EnsureCurvedWorldController();
            EnsurePauseManager();
            EnsureAnnouncerSystem();
            EnsureSkyboxCycler();
            ApplyLaunchContext();
            EnsureScooterAudio();
            EnsureNitroSystem();
        }
        
        private void EnsureSkyboxCycler()
        {
            if (Systems.SkyboxCycler.Instance == null)
            {
                var prefab = Resources.Load<GameObject>("SkyboxCycler");
                if (prefab != null)
                {
                    var instance = Instantiate(prefab);
                    instance.name = "SkyboxCycler";
                    DontDestroyOnLoad(instance);
                    Debug.Log("GameplayRuntimeInitializer: Created SkyboxCycler from prefab.");
                }
                else
                {
                    GameObject obj = new GameObject("SkyboxCycler");
                    obj.AddComponent<Systems.SkyboxCycler>();
                    DontDestroyOnLoad(obj);
                    Debug.Log("GameplayRuntimeInitializer: Created SkyboxCycler dynamically.");
                }
            }
            else
            {
                // SkyboxCycler zaten var, sadece kameraları güncelle
                Systems.SkyboxCycler.Instance.SetupAllCamerasForSkybox();
            }
            
            // Main Camera'nın skybox göstermesini sağla
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.Skybox;
                Debug.Log($"GameplayRuntimeInitializer: Camera '{mainCam.name}' set to Skybox mode.");
            }
        }

        private void EnsureMatchController()
        {
            if (matchController == null)
            {
                matchController = FindFirstObjectByType<MatchController>();
            }

            if (matchController == null)
            {
                GameObject obj = new GameObject("MatchController");
                matchController = obj.AddComponent<MatchController>();
                Debug.Log("GameplayRuntimeInitializer: Created missing MatchController.");
            }
        }

        private void EnsureTrafficSystem()
        {
            if (trafficSpawner != null || trafficSystem != null) return;

            // Double check
            if (FindFirstObjectByType<TrafficSpawner>() != null) return;
            if (FindFirstObjectByType<TrafficSystem>() != null) return;

            GameObject obj = new GameObject("TrafficSystem");
            trafficSystem = obj.AddComponent<TrafficSystem>();
            Debug.Log("GameplayRuntimeInitializer: Created missing TrafficSystem.");
        }

        private void EnsurePauseManager()
        {
            if (FindFirstObjectByType<PauseManager>() == null)
            {
                GameObject obj = new GameObject("PauseManager");
                obj.AddComponent<PauseManager>();
                Debug.Log("GameplayRuntimeInitializer: Created PauseManager.");
            }
        }

        private void EnsureAnnouncerSystem()
        {
            if (Systems.AnnouncerSystem.Instance == null)
            {
                GameObject obj = new GameObject("AnnouncerSystem");
                obj.AddComponent<Systems.AnnouncerSystem>();
                Debug.Log("GameplayRuntimeInitializer: Created AnnouncerSystem.");
            }
        }

        private void EnsureAudioManager()
        {
            if (Systems.AudioManager.Instance == null)
            {
                GameObject obj = new GameObject("AudioManager");
                obj.AddComponent<Systems.AudioManager>();
                // obj.AddComponent<Systems.MusicPlaylist>(); // Disabled for specific track logic
                Debug.Log("GameplayRuntimeInitializer: Created AudioManager.");
            }
            
            // Play Game Music
            Systems.AudioManager.Instance.PlayMusic("Audio/Music/game");
        }

        private void EnsureScooterAudio()
        {
            var scooter = FindFirstObjectByType<ScooterController>();
            if (scooter != null)
            {
                if (scooter.GetComponent<Systems.ScooterAudioController>() == null)
                {
                    scooter.gameObject.AddComponent<Systems.ScooterAudioController>();
                }
                
                if (scooter.GetComponent<Systems.ScooterVfxController>() == null)
                {
                    scooter.gameObject.AddComponent<Systems.ScooterVfxController>();
                }

                if (scooter.GetComponent<Systems.SpeedEffectController>() == null)
                {
                    scooter.gameObject.AddComponent<Systems.SpeedEffectController>();
                }
            }
        }

        private void CacheDependencies()
        {
            matchController ??= FindFirstObjectByType<MatchController>();
            levelManager ??= FindFirstObjectByType<LevelManager>();
            trafficSpawner ??= FindFirstObjectByType<TrafficSpawner>();
            trafficSystem ??= FindFirstObjectByType<TrafficSystem>();
            coinSpawner ??= FindFirstObjectByType<Gameplay.CoinSpawner>();
            obstacleSpawner ??= FindFirstObjectByType<Gameplay.ObstacleSpawner>();
            curvedWorldController ??= FindFirstObjectByType<Systems.CurvedWorldController>();
        }

        private void EnsureCoinSpawner()
        {
            if (coinSpawner == null)
            {
                GameObject obj = new GameObject("CoinSpawner");
                coinSpawner = obj.AddComponent<Gameplay.CoinSpawner>();
                Debug.Log("GameplayRuntimeInitializer: Created missing CoinSpawner.");
            }
        }

        private void EnsureObstacleSpawner()
        {
            if (obstacleSpawner == null)
            {
                GameObject obj = new GameObject("ObstacleSpawner");
                obstacleSpawner = obj.AddComponent<Gameplay.ObstacleSpawner>();
                Debug.Log("GameplayRuntimeInitializer: Created missing ObstacleSpawner.");
            }
        }

        private void EnsurePlayerSpawner()
        {
            if (FindFirstObjectByType<Gameplay.PlayerSpawner>() == null)
            {
                GameObject obj = new GameObject("PlayerSpawner");
                obj.AddComponent<Gameplay.PlayerSpawner>();
                Debug.Log("GameplayRuntimeInitializer: Created missing PlayerSpawner.");
            }
        }

        private void EnsureCurvedWorldController()
        {
            if (curvedWorldController == null)
            {
                GameObject obj = new GameObject("CurvedWorldController");
                curvedWorldController = obj.AddComponent<Systems.CurvedWorldController>();
                // Set default strength
                curvedWorldController.curveStrength = 0.001f; 
                Debug.Log("GameplayRuntimeInitializer: Created missing CurvedWorldController.");
            }
        }

        private void ApplyLaunchContext()
        {
            int seed = GameplayLaunchContext.HasPendingLaunch
                ? GameplayLaunchContext.Seed
                : GenerateFallbackSeed();

            ApplySeed(seed);
            ApplyScooterStats();

            switch (GameplayLaunchContext.Mode)
            {
                case GameplayMode.Practice:
                    EnsurePracticeDefaults();
                    break;
                case GameplayMode.Online:
                    PrepareForOnlineMatch();
                    break;
                default:
                    EnsurePracticeDefaults();
                    break;
            }

            GameplayLaunchContext.ClearPendingLaunch();
            
            SetupFog();
            // CreateGroundFiller(); // Devre dışı - skybox'ı kapatıyordu
        }

        private void CreateGroundFiller()
        {
            // Check if already exists
            if (GameObject.Find("WorldGroundFiller") != null) return;

            // Create a custom high-res mesh for smooth curving
            GameObject ground = new GameObject("WorldGroundFiller");
            ground.transform.position = new Vector3(0, -20f, 0); 

            // Add Follower Script
            var follower = ground.AddComponent<Systems.GroundFollower>();
            follower.fixedY = -20f;

            MeshFilter mf = ground.AddComponent<MeshFilter>();
            MeshRenderer mr = ground.AddComponent<MeshRenderer>();

            // Generate Mesh
            Mesh mesh = new Mesh();
            mesh.name = "HighResGroundMesh";

            float width = 2000f;
            float length = 3000f;
            int widthSegments = 100;
            int lengthSegments = 150;

            Vector3[] vertices = new Vector3[(widthSegments + 1) * (lengthSegments + 1)];
            Vector2[] uvs = new Vector2[vertices.Length];
            int[] triangles = new int[widthSegments * lengthSegments * 6];

            for (int z = 0; z <= lengthSegments; z++)
            {
                for (int x = 0; x <= widthSegments; x++)
                {
                    int index = z * (widthSegments + 1) + x;
                    float xPos = (x / (float)widthSegments - 0.5f) * width;
                    float zPos = (z / (float)lengthSegments) * length - 500f; // Start slightly behind (-500) and go far forward
                    
                    vertices[index] = new Vector3(xPos, 0, zPos);
                    uvs[index] = new Vector2(x / (float)widthSegments, z / (float)lengthSegments);
                }
            }

            int triIndex = 0;
            for (int z = 0; z < lengthSegments; z++)
            {
                for (int x = 0; x < widthSegments; x++)
                {
                    int vertIndex = z * (widthSegments + 1) + x;
                    
                    triangles[triIndex + 0] = vertIndex;
                    triangles[triIndex + 1] = vertIndex + widthSegments + 1;
                    triangles[triIndex + 2] = vertIndex + 1;
                    
                    triangles[triIndex + 3] = vertIndex + 1;
                    triangles[triIndex + 4] = vertIndex + widthSegments + 1;
                    triangles[triIndex + 5] = vertIndex + widthSegments + 2;
                    
                    triIndex += 6;
                }
            }

            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            
            mf.mesh = mesh;

            // Create material - direkt curved shader ile oluştur (en temiz yöntem)
            Shader curvedShader = Shader.Find("Custom/CurvedSimpleLit");
            Material groundMat = new Material(curvedShader != null ? curvedShader : Shader.Find("Universal Render Pipeline/Lit"));
            groundMat.SetColor("_BaseColor", new Color(0.15f, 0.18f, 0.15f)); // Darker Green/Grey
            
            mr.material = groundMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            Debug.Log("GameplayRuntimeInitializer: Created Ground Filler and Setup Fog.");
        }

        private void SetupFog()
        {
            // Increase camera far clip plane to see further
            if (Camera.main != null)
            {
                Camera.main.farClipPlane = 1000f;
            }

            // Fog'u kapat - skybox'ı kapatıyordu
            RenderSettings.fog = false;
        }

        private void ApplyScooterStats()
        {
            var economy = ScooterGame.Systems.EconomyManager.Instance;
            if (economy != null)
            {
                var (speed, accel, handling, nitro) = economy.GetCurrentScooterStats();
                var scooter = FindFirstObjectByType<ScooterController>();
                if (scooter != null)
                {
                    scooter.ConfigureStats(speed, accel, handling, nitro);
                }
            }
            else
            {
                Debug.LogWarning("GameplayRuntimeInitializer: EconomyManager not found, using default scooter stats.");
            }
        }
        
        /// <summary>
        /// NitroSystem ve NitroHUD'u her zaman oluşturur (scooter bağımsız).
        /// Scooter sonradan spawn olduğunda NitroSystem kendisi bulacak.
        /// </summary>
        private void EnsureNitroSystem()
        {
            // 1) NitroSystem oluştur
            if (ScooterGame.Systems.NitroSystem.Instance == null)
            {
                GameObject nitroGO = new GameObject("NitroSystem");
                nitroGO.AddComponent<ScooterGame.Systems.NitroSystem>();
                Debug.Log("[GameplayRuntimeInitializer] NitroSystem oluşturuldu");
            }
            
            // Scooter varsa hemen bağla
            var scooter = FindFirstObjectByType<ScooterController>();
            if (scooter != null)
            {
                ScooterGame.Systems.NitroSystem.Instance?.SetScooter(scooter);
            }
            
            // 2) NitroHUD oluştur
            if (FindFirstObjectByType<ScooterGame.UI.NitroHUD>() == null)
            {
                GameObject nitroHudGO = new GameObject("NitroHUD");
                var nitroHud = nitroHudGO.AddComponent<ScooterGame.UI.NitroHUD>();
                Debug.Log("[GameplayRuntimeInitializer] NitroHUD oluşturuldu");
            }
        }

        private void ApplySeed(int seed)
        {
            if (levelManager != null)
            {
                levelManager.SetSeed(seed);
            }

            if (trafficSpawner != null)
            {
                trafficSpawner.SetSeed(seed);
            }

            if (trafficSystem != null)
            {
                trafficSystem.SetSeed(seed);
            }

            UnityEngine.Random.InitState(seed);
        }

        private void EnsurePracticeDefaults()
        {
            if (matchController != null && !matchController.IsRunning)
            {
                matchController.StartMatch();
            }
        }

        private void PrepareForOnlineMatch()
        {
            if (matchController != null && !matchController.IsRunning)
            {
                // Until the networking layer hooks in, we still start immediately so designers can test the scene.
                matchController.StartMatch();
            }
        }

        private static int GenerateFallbackSeed()
        {
            return Environment.TickCount;
        }
    }
}

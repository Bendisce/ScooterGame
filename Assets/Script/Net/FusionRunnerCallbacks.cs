using Fusion;
using Fusion.Sockets;
using UnityEngine;
using System.Linq; // ActivePlayers Count() için
using System.Collections.Generic;
using System;
using System.Threading;
using ScooterGame.Data;
using ScooterGame.Systems;

namespace ScooterGame.Net
{
    /// <summary>
    /// Fusion Runner callback'leri: oyuncu katılınca player prefab spawn eder.
    /// Bu component'i NetworkBootstrap ile aynı GameObject'e ekleyin.
    /// </summary>
    public class FusionRunnerCallbacks : MonoBehaviour, INetworkRunnerCallbacks
    {
        [SerializeField] private NetworkObject playerPrefab;
        private NetworkRunner _runner;
        private static HashSet<PlayerRef> _spawnedPlayers = new HashSet<PlayerRef>();
#pragma warning disable 414
        private static bool _spawnedAfterGameStart;
#pragma warning restore 414

        // Session list broadcast (oda listesi)
        public static List<SessionInfo> LatestSessions { get; private set; } = new List<SessionInfo>();
        public static Action<List<SessionInfo>> SessionsUpdated;

        // Ready state (local only simplified)
        public static Action ReadyStatesChanged;
        public static readonly Dictionary<PlayerRef, bool> ReadyStates = new Dictionary<PlayerRef, bool>();

        private static FusionRunnerCallbacks _instance;

        private const byte ReadyMessageId = 0x1;
        private const byte LoadSceneMessageId = 0x2;
        private static int _readyMessageCounter;
        public static FusionRunnerCallbacks Instance => _instance;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Debug.LogWarning("[FusionRunnerCallbacks] Duplicate instance detected. Destroying this one.");
                Destroy(gameObject);
                return;
            }

            _instance = this;
            // Only reset statics if we are the primary instance initializing
            if (_spawnedPlayers == null) _spawnedPlayers = new HashSet<PlayerRef>();
            // Do NOT clear _spawnedPlayers here blindly, as it might persist across scene loads if DDOL
            // But we want to clear it on a fresh game start.
            // Let's rely on OnShutdown/OnDisconnected to clear it.
            // ResetStatics(); 
        }

        public void SetRunner(NetworkRunner runner) => _runner = runner;

        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            Debug.Log($"[FusionRunnerCallbacks] OnPlayerJoined server-side. PlayerRef={player} CurrentPlayers={runner.ActivePlayers.Count()}");
            if (!ReadyStates.ContainsKey(player))
            {
                ReadyStates[player] = false;
                ReadyStatesChanged?.Invoke();
            }
            if (runner.IsServer)
            {
                // Host sends current readiness snapshot to the new peer so UI matches immediately.
                var snapshot = ReadyStates.ToList();
                foreach (var kvp in snapshot)
                {
                    SendReadyStateToPlayer(runner, player, kvp.Key, kvp.Value);
                }
                // Try spawn for this specific player if game is already running
                if (NetworkBootstrap.GameStartRequested)
                {
                    SpawnForPlayer(runner, player);
                }
            }
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            if (ReadyStates.ContainsKey(player))
            {
                ReadyStates.Remove(player);
                ReadyStatesChanged?.Invoke();
            }
            if (_spawnedPlayers.Contains(player))
            {
                _spawnedPlayers.Remove(player);
                // Despawn logic if needed, usually Fusion handles object destruction on disconnect if ownership is correct
                // But if we spawned it as server, we might want to despawn it manually or let Fusion handle it.
                // For now, just remove from set.
            }
        }

    public void OnConnectedToServer(NetworkRunner runner) { }
        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
        {
            ReadyStates.Clear();
            ReadyStatesChanged?.Invoke();
            ResetStatics();
        }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
        public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
        {
            ReadyStates.Clear();
            ReadyStatesChanged?.Invoke();
            ResetStatics();
            _instance = null; // Clear instance on shutdown
        }
        
        private void ResetStatics()
        {
            _spawnedAfterGameStart = false;
            _spawnedPlayers.Clear();
            // NetworkBootstrap.GameStartRequested = false; // This is static in Bootstrap, handle there or here? 
            // Better not touch Bootstrap static here to avoid confusion, but Bootstrap should handle its own reset.
            Debug.Log("[FusionRunnerCallbacks] Statics reset.");
        }

        public void TriggerSpawn()
        {
            Debug.Log("[FusionRunnerCallbacks] TriggerSpawn called manually.");
            if (_runner == null)
            {
                Debug.LogWarning("[FusionRunnerCallbacks] Runner is null in TriggerSpawn! Attempting to find...");
                _runner = FindRunnerFallback();
            }
            TrySpawnDeferred(_runner);
        }
        
        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)
        {
            Debug.Log($"[FusionRunnerCallbacks] OnSessionListUpdated çağrıldı! Oda sayısı: {sessionList?.Count ?? 0}");
            LatestSessions = sessionList ?? new List<SessionInfo>();
            if (sessionList != null && sessionList.Count > 0)
            {
                foreach (var s in sessionList)
                {
                    Debug.Log($"  - Oda: {s.Name}, Oyuncu: {s.PlayerCount}/{s.MaxPlayers}, IsOpen: {s.IsOpen}, IsVisible: {s.IsVisible}");
                }
            }
            SessionsUpdated?.Invoke(LatestSessions);
        }
        public void OnCustomAuthenticationResponse(NetworkRunner runner, System.Collections.Generic.Dictionary<string, object> data) { }
        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef sourcePlayer, ReliableKey key, ArraySegment<byte> data)
        {
            if (data.Count <= 0 || data.Array == null) return;
            var buffer = data.Array;
            int offset = data.Offset;
            byte messageId = buffer[offset];
            
            if (messageId == ReadyMessageId)
            {
                bool ready = data.Count > 1 && buffer[offset + 1] != 0;
                if (runner.IsServer)
                {
                    ApplyReadyState(sourcePlayer, ready, propagateNetwork: false);
                    BroadcastReadyState(runner, sourcePlayer, ready);
                }
                else
                {
                    if (data.Count < 4) return;
                    int playerId = buffer[offset + 2] | (buffer[offset + 3] << 8);
                    if (TryGetPlayerById(runner, playerId, out var target))
                    {
                        ApplyReadyState(target, ready, propagateNetwork: false);
                    }
                }
            }
            else if (messageId == LoadSceneMessageId)
            {
                // LOAD_SCENE mesajı - tüm client'lar sahneyi yüklesin
                Debug.Log("[FusionRunnerCallbacks] LOAD_SCENE mesajı alındı, Scootergame yüklenecek...");
                UnityEngine.SceneManagement.SceneManager.LoadScene("Scootergame");
                Debug.Log("[FusionRunnerCallbacks] Scootergame sahnesi yüklendi (Client).");
            }
        }

        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
        public void OnSceneLoadStart(NetworkRunner runner) { }
        public void OnSceneLoadDone(NetworkRunner runner)
        {
            // Oyun sahnesi yüklendiğinde ve host GameStartRequested işaretini koyduysa spawnları yap.
            // Note: Since we use manual loading in Bootstrap, this might not fire for the gameplay scene on Host.
            
            // Remove any existing single-player scooter if present
            var existingPlayer = GameObject.Find("PlayerScooter");
            if (existingPlayer != null)
            {
                Debug.Log("[FusionRunnerCallbacks] Destroying existing single-player 'PlayerScooter' to avoid duplication.");
                Destroy(existingPlayer);
            }

            TrySpawnDeferred(runner);
        }

        private void TrySpawnDeferred(NetworkRunner runner)
        {
            if (runner == null)
            {
                Debug.LogError("[FusionRunnerCallbacks] TrySpawnDeferred aborted: Runner is null.");
                return;
            }
            if (!runner.IsServer)
            {
                Debug.LogWarning("[FusionRunnerCallbacks] TrySpawnDeferred aborted: Not Server.");
                return;
            }
            if (!NetworkBootstrap.GameStartRequested)
            {
                Debug.Log("[FusionRunnerCallbacks] TrySpawnDeferred skipped: GameStartRequested is false.");
                return; 
            }

            Debug.Log($"[FusionRunnerCallbacks] TrySpawnDeferred executing. ActivePlayers: {runner.ActivePlayers.Count()}");

            foreach (var player in runner.ActivePlayers)
            {
                SpawnForPlayer(runner, player);
            }
            _spawnedAfterGameStart = true;
        }

        private void SpawnForPlayer(NetworkRunner runner, PlayerRef player)
        {
            if (_spawnedPlayers.Contains(player))
            {
                Debug.LogWarning($"[FusionRunnerCallbacks] Player {player} already spawned. Skipping. (Set contains: {string.Join(",", _spawnedPlayers)})");
                return;
            }

            // Determine which prefab to spawn
            NetworkObject prefabToSpawn = playerPrefab;

            // Attempt to load selected scooter for local player (Host)
            // Note: For remote clients, we would need to receive their selection via RPC first.
            if (player == runner.LocalPlayer)
            {
                if (EconomyManager.Instance != null)
                {
                    var data = EconomyManager.Instance.GetSelectedScooterData();
                    if (data != null)
                    {
                        Debug.Log($"[FusionRunnerCallbacks] Selected scooter data: {data.scooterName} (ID: {data.scooterID})");
                        if (data.scooterPrefab != null)
                        {
                            var netObj = data.scooterPrefab.GetComponent<NetworkObject>();
                            if (netObj != null)
                            {
                                prefabToSpawn = netObj;
                                Debug.Log($"[FusionRunnerCallbacks] Using custom prefab: {data.scooterPrefab.name}");
                            }
                            else
                            {
                                Debug.LogError($"[FusionRunnerCallbacks] Prefab {data.scooterPrefab.name} missing NetworkObject!");
                            }
                        }
                        else
                        {
                            Debug.LogError($"[FusionRunnerCallbacks] Data {data.scooterName} has null prefab!");
                        }
                    }
                    else
                    {
                        Debug.LogWarning("[FusionRunnerCallbacks] GetSelectedScooterData returned null!");
                    }
                }
                else
                {
                    Debug.LogError("[FusionRunnerCallbacks] EconomyManager.Instance is null!");
                }
            }

            if (prefabToSpawn == null)
            {
                prefabToSpawn = Resources.Load<NetworkObject>("Net/NetPlayerScooter");
                if (prefabToSpawn == null)
                {
                    Debug.LogError("[FusionRunnerCallbacks] Failed to load 'Net/NetPlayerScooter' from Resources!");
                    return;
                }
            }

            // Basit spawn pozisyonu: yan yana dizilme
            int index = _spawnedPlayers.Count;
            Vector3 spawnPos = new Vector3(index * 2.0f, 0.5f, 0f); 
            Quaternion rot = Quaternion.identity;

            Debug.Log($"[FusionRunnerCallbacks] Spawning for {player} at {spawnPos}...");
            try
            {
                var spawned = runner.Spawn(prefabToSpawn, spawnPos, rot, player);
                if (spawned != null)
                {
                    Debug.Log($"[FusionRunnerCallbacks] Spawned successfully. NetId={spawned.Id}");
                    _spawnedPlayers.Add(player);
                }
                else
                {
                    Debug.LogError($"[FusionRunnerCallbacks] runner.Spawn returned null for {player}!");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[FusionRunnerCallbacks] Exception during spawn for {player}: {e}");
            }
        }
        public void OnInput(NetworkRunner runner, NetworkInput input)
        {
            float steer = 0f;
            bool wheelie = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) steer -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) steer += 1f;
            wheelie = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.RightShift);
#endif
            var data = new NetworkInputData
            {
                Steer = Mathf.Clamp(steer, -1f, 1f),
                Buttons = NetworkInputData.MakeButtons(wheelie)
            };
            input.Set(data);
        }
        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnObjectExit(NetworkRunner runner, NetworkObject obj) { }
        public void OnObjectEnter(NetworkRunner runner, NetworkObject obj) { }

        // Public helpers
        public static bool AllPlayersReady(int minPlayers)
        {
            // Simplified: sadece oyuncu sayısı kontrolü
            var runner = Instance?._runner ?? FindRunnerFallback();
            if (runner == null) return false;
            int count = 0;
            foreach (var player in runner.ActivePlayers)
            {
                count++;
                if (!ReadyStates.TryGetValue(player, out bool ready) || !ready)
                {
                    return false;
                }
            }
            return count >= minPlayers;
        }

        public static void ToggleLocalReady()
        {
            var runner = Instance?._runner ?? FindRunnerFallback();
            if (runner == null) return;
            PlayerRef local = runner.LocalPlayer;
            bool current = ReadyStates.ContainsKey(local) && ReadyStates[local];
            ApplyReadyState(local, !current, propagateNetwork: true);
        }

        private static void ApplyReadyState(PlayerRef player, bool ready, bool propagateNetwork)
        {
            bool changed = !ReadyStates.ContainsKey(player) || ReadyStates[player] != ready;
            ReadyStates[player] = ready;
            if (changed)
            {
                ReadyStatesChanged?.Invoke();
            }

            if (!propagateNetwork)
            {
                return;
            }

            var runner = Instance?._runner ?? FindRunnerFallback();
            if (runner == null) return;

            if (runner.IsServer)
            {
                BroadcastReadyState(runner, player, ready);
            }
            else
            {
                SendReadyStateToServer(runner, ready);
            }
        }

        private static void SendReadyStateToServer(NetworkRunner runner, bool ready)
        {
            var payload = new byte[2];
            payload[0] = ReadyMessageId;
            payload[1] = ready ? (byte)1 : (byte)0;
            runner.SendReliableDataToServer(NextReadyKey(), payload);
        }

        private static void BroadcastReadyState(NetworkRunner runner, PlayerRef player, bool ready)
        {
            foreach (var target in runner.ActivePlayers)
            {
                if (target == runner.LocalPlayer) continue;
                SendReadyStateToPlayer(runner, target, player, ready);
            }
        }

        private static void SendReadyStateToPlayer(NetworkRunner runner, PlayerRef target, PlayerRef subject, bool ready)
        {
            var payload = new byte[4];
            payload[0] = ReadyMessageId;
            payload[1] = ready ? (byte)1 : (byte)0;
            ushort playerId = (ushort)subject.PlayerId;
            payload[2] = (byte)(playerId & 0xFF);
            payload[3] = (byte)((playerId >> 8) & 0xFF);
            runner.SendReliableDataToPlayer(target, NextReadyKey(), payload);
        }

        private static bool TryGetPlayerById(NetworkRunner runner, int playerId, out PlayerRef playerRef)
        {
            foreach (var player in runner.ActivePlayers)
            {
                if (player.PlayerId == playerId)
                {
                    playerRef = player;
                    return true;
                }
            }
            playerRef = default;
            return false;
        }

        private static NetworkRunner FindRunnerFallback()
        {
#if UNITY_2023_1_OR_NEWER
            return UnityEngine.Object.FindFirstObjectByType<NetworkRunner>();
#else
            return UnityEngine.Object.FindObjectOfType<NetworkRunner>();
#endif
        }

        private static ReliableKey NextReadyKey()
        {
            int counter = Interlocked.Increment(ref _readyMessageCounter);
            return ReliableKey.FromInts(counter, 0, 0, 0);
        }
    }
}
 

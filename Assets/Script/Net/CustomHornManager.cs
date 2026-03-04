using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Fusion;
using Fusion.Sockets;
using UnityEngine.Networking;
using System.Linq;

namespace ScooterGame.Net
{
    public class CustomHornManager : MonoBehaviour, INetworkRunnerCallbacks
    {
        public static CustomHornManager Instance { get; private set; }

        private Dictionary<PlayerRef, AudioClip> _playerHorns = new Dictionary<PlayerRef, AudioClip>();
        private Dictionary<PlayerRef, AudioReceiveBuffer> _receiveBuffers = new Dictionary<PlayerRef, AudioReceiveBuffer>();

        private class AudioReceiveBuffer
        {
            public byte[] FullData;
            public int ReceivedChunks;
            public int TotalChunks;
            public int Frequency;
            public int Channels;
        }

        private const int CHUNK_SIZE = 1024 * 4; // 4KB
        private const int MAX_CLIP_SECONDS = 5;
        private const int SAMPLE_RATE = 11025;
        
        // Message Types
        private const byte MSG_INFO = 1;
        private const byte MSG_CHUNK = 2;
        private const byte MSG_PLAY = 3;

        private NetworkRunner _runner;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        public void RegisterRunner(NetworkRunner runner)
        {
            _runner = runner;
            _runner.AddCallbacks(this);
        }

        public void UnregisterRunner()
        {
            if (_runner != null)
            {
                _runner.RemoveCallbacks(this);
                _runner = null;
            }
        }

        // --- Upload Logic ---

        public void UploadLocalAudio(string path)
        {
            StartCoroutine(LoadAndUploadRoutine(path));
        }

        private IEnumerator LoadAndUploadRoutine(string path)
        {
            string url = "file://" + path;
            using (UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip(url, AudioType.UNKNOWN))
            {
                yield return www.SendWebRequest();

                if (www.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError($"Failed to load audio: {www.error}");
                    yield break;
                }

                AudioClip clip = DownloadHandlerAudioClip.GetContent(www);
                if (clip == null) yield break;

                // Process
                float[] samples = ProcessAudio(clip);
                byte[] bytes = ConvertSamplesToBytes(samples);

                // Store locally
                if (_runner != null)
                    SetPlayerHorn(_runner.LocalPlayer, CreateClip(samples, SAMPLE_RATE, 1));

                // Send Info
                SendAudioInfo(bytes.Length, SAMPLE_RATE, 1);

                // Send Chunks
                int totalChunks = Mathf.CeilToInt((float)bytes.Length / CHUNK_SIZE);
                for (int i = 0; i < totalChunks; i++)
                {
                    int offset = i * CHUNK_SIZE;
                    int count = Mathf.Min(CHUNK_SIZE, bytes.Length - offset);
                    byte[] chunk = new byte[count];
                    Array.Copy(bytes, offset, chunk, 0, count);

                    SendAudioChunk(i, chunk);
                    yield return null; // Throttle
                }
                
                Debug.Log("Audio Upload Complete!");
            }
        }

        // --- Audio Processing ---

        private float[] ProcessAudio(AudioClip original)
        {
            float[] originalSamples = new float[original.samples * original.channels];
            original.GetData(originalSamples, 0);

            float ratio = (float)original.frequency / SAMPLE_RATE;
            int targetLength = Mathf.CeilToInt(originalSamples.Length / ratio / original.channels);
            int maxSamples = MAX_CLIP_SECONDS * SAMPLE_RATE;
            if (targetLength > maxSamples) targetLength = maxSamples;

            float[] newSamples = new float[targetLength];
            for (int i = 0; i < targetLength; i++)
            {
                int originalIndex = Mathf.FloorToInt(i * ratio * original.channels);
                if (originalIndex < originalSamples.Length)
                {
                    newSamples[i] = originalSamples[originalIndex];
                }
            }
            return newSamples;
        }

        private byte[] ConvertSamplesToBytes(float[] samples)
        {
            byte[] bytes = new byte[samples.Length * 2]; // 16-bit PCM
            for (int i = 0; i < samples.Length; i++)
            {
                short val = (short)(Mathf.Clamp(samples[i], -1f, 1f) * 32767);
                byte[] b = BitConverter.GetBytes(val);
                bytes[i * 2] = b[0];
                bytes[i * 2 + 1] = b[1];
            }
            return bytes;
        }

        private float[] ConvertBytesToSamples(byte[] bytes)
        {
            float[] samples = new float[bytes.Length / 2];
            for (int i = 0; i < samples.Length; i++)
            {
                short val = BitConverter.ToInt16(bytes, i * 2);
                samples[i] = val / 32767f;
            }
            return samples;
        }

        private AudioClip CreateClip(float[] samples, int frequency, int channels)
        {
            AudioClip clip = AudioClip.Create("CustomHorn", samples.Length, channels, frequency, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void SetPlayerHorn(PlayerRef player, AudioClip clip)
        {
            if (_playerHorns.ContainsKey(player)) _playerHorns[player] = clip;
            else _playerHorns.Add(player, clip);
        }

        // --- Networking ---

        private void SendAudioInfo(int totalBytes, int freq, int channels)
        {
            if (_runner == null) return;
            
            // Protocol: [Type(1), TotalBytes(4), Freq(4), Channels(4)]
            byte[] data = new byte[13];
            data[0] = MSG_INFO;
            BitConverter.GetBytes(totalBytes).CopyTo(data, 1);
            BitConverter.GetBytes(freq).CopyTo(data, 5);
            BitConverter.GetBytes(channels).CopyTo(data, 9);

            // To send to all, loop active players.
            foreach (var p in _runner.ActivePlayers)
            {
                if (p != _runner.LocalPlayer)
                    _runner.SendReliableDataToPlayer(p, default(ReliableKey), data);
            }
        }

        private void SendAudioChunk(int index, byte[] chunkData)
        {
            if (_runner == null) return;

            // Protocol: [Type(1), Index(4), Data...]
            byte[] data = new byte[5 + chunkData.Length];
            data[0] = MSG_CHUNK;
            BitConverter.GetBytes(index).CopyTo(data, 1);
            Array.Copy(chunkData, 0, data, 5, chunkData.Length);

            foreach (var p in _runner.ActivePlayers)
            {
                if (p != _runner.LocalPlayer)
                    _runner.SendReliableDataToPlayer(p, default(ReliableKey), data);
            }
        }

        public void BroadcastPlayHorn(Vector3 position)
        {
            if (_runner == null) return;
            
            // Protocol: [Type(1), PosX(4), PosY(4), PosZ(4)]
            byte[] data = new byte[13];
            data[0] = MSG_PLAY;
            BitConverter.GetBytes(position.x).CopyTo(data, 1);
            BitConverter.GetBytes(position.y).CopyTo(data, 5);
            BitConverter.GetBytes(position.z).CopyTo(data, 9);

            foreach (var p in _runner.ActivePlayers)
            {
                if (p != _runner.LocalPlayer)
                    _runner.SendReliableDataToPlayer(p, default(ReliableKey), data);
            }
            
            // Play locally too
            if (_runner != null)
                PlayHornLocally(_runner.LocalPlayer, position);
        }

        // --- Callbacks ---

        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data)
        {
            byte[] array = data.Array;
            int offset = data.Offset;
            if (array == null || data.Count < 1) return;

            byte msgType = array[offset];

            if (msgType == MSG_INFO)
            {
                if (data.Count < 13) return;
                int totalBytes = BitConverter.ToInt32(array, offset + 1);
                int freq = BitConverter.ToInt32(array, offset + 5);
                int channels = BitConverter.ToInt32(array, offset + 9);

                _receiveBuffers[player] = new AudioReceiveBuffer
                {
                    FullData = new byte[totalBytes],
                    ReceivedChunks = 0,
                    TotalChunks = Mathf.CeilToInt((float)totalBytes / CHUNK_SIZE),
                    Frequency = freq,
                    Channels = channels
                };
                Debug.Log($"Receiving audio info from {player}: {totalBytes} bytes");
            }
            else if (msgType == MSG_CHUNK)
            {
                if (data.Count < 5) return;
                if (!_receiveBuffers.ContainsKey(player)) return;

                int index = BitConverter.ToInt32(array, offset + 1);
                int chunkLen = data.Count - 5;
                int bufferOffset = index * CHUNK_SIZE;
                
                var buffer = _receiveBuffers[player];
                if (bufferOffset + chunkLen <= buffer.FullData.Length)
                {
                    Array.Copy(array, offset + 5, buffer.FullData, bufferOffset, chunkLen);
                    buffer.ReceivedChunks++; // Naive count
                }

                if (index == buffer.TotalChunks - 1)
                {
                    Debug.Log($"Audio transfer complete for {player}");
                    float[] samples = ConvertBytesToSamples(buffer.FullData);
                    AudioClip clip = CreateClip(samples, buffer.Frequency, buffer.Channels);
                    SetPlayerHorn(player, clip);
                    _receiveBuffers.Remove(player);
                }
            }
            else if (msgType == MSG_PLAY)
            {
                if (data.Count < 13) return;
                float x = BitConverter.ToSingle(array, offset + 1);
                float y = BitConverter.ToSingle(array, offset + 5);
                float z = BitConverter.ToSingle(array, offset + 9);
                Vector3 pos = new Vector3(x, y, z);
                
                PlayHornLocally(player, pos);
            }
        }

        private void PlayHornLocally(PlayerRef player, Vector3 position)
        {
            if (_playerHorns.TryGetValue(player, out AudioClip clip))
            {
                AudioSource.PlayClipAtPoint(clip, position);
            }
        }

        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }

        // Unused Callbacks
        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player) { }
        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) { _playerHorns.Remove(player); _receiveBuffers.Remove(player); }
        public void OnInput(NetworkRunner runner, NetworkInput input) { }
        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) { }
        public void OnConnectedToServer(NetworkRunner runner) { }
        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
        public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
        public void OnSceneLoadDone(NetworkRunner runner) { }
        public void OnSceneLoadStart(NetworkRunner runner) { }
        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    }
}

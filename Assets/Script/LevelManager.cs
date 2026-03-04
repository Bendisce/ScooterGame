using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using ScooterGame.Systems;

namespace ScooterGame
{
    /// <summary>
    /// Sonsuz yolu, biyom geçişlerini ve chunk havuzlarını yönetir.
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        private static readonly string[] DefaultCityChunks =
        {
            "Chunks/City/Sehirparca1",
            "Chunks/City/Sehirparca2",
            "Chunks/City/Sehirparca3",
            "Chunks/City/Sehirparca4",
            "Chunks/City/Sehirparca5",
            "Chunks/City/Sehirparca6",
            "Chunks/City/Sehirparca7"
        };
        private static readonly string[] DefaultWinterChunks =
        {
            "Chunks/Winter/Winter1",
            "Chunks/Winter/Winter2",
            "Chunks/Winter/Winter3",
            "Chunks/Winter/Winter4",
            "Chunks/Winter/Winter5",
            "Chunks/Winter/Winter6"
        };
        // Village chunk'ı kaldırıldı - sadece City ve Winter kullanılıyor

        [SerializeField] private MatchController matchController;
        [SerializeField] private ScooterController scooter;
        [SerializeField] private List<BiomePhase> phases = new();
        [SerializeField] private int initialChunkCount = 80; // Increased for longer horizon
		[SerializeField] private float recycleThreshold = -300f; // Keep chunks longer behind
		[SerializeField] private float spawnLeadDistance = 1500f; // Ensure we spawn far ahead
		[SerializeField] private float spawnLeadTime = 5f;
		[Header("UI")]
		[SerializeField] private TextMeshProUGUI distanceText;
		[SerializeField] private TextMeshProUGUI goldText;


        private readonly List<LevelChunk> _activeChunks = new();
        private readonly Dictionary<LevelChunk, Queue<LevelChunk>> _chunkPools = new();
        private readonly Dictionary<LevelChunk, LevelChunk> _instanceToPrefab = new();

        private float _nextSpawnZ;
        private int _currentPhaseIndex;
        private float _phaseElapsed;
        private BiomePhase _currentPhase;
        private bool _hasLoggedMissingRefs;
        private Shader _curvedShader;

        public BiomePhase CurrentPhase => _currentPhase;
        public float ScrollSpeed
        {
            get
            {
                if (scooter == null)
                {
                    scooter = FindFirstObjectByType<ScooterController>();
                }
                return scooter != null ? scooter.ForwardSpeed : 20f;
            }
        }
		public float Distance { get; private set; }
		public int Gold { get; private set; }

		public void AddGold(int amount)
		{
			Gold += amount;
            // Save immediately and update global economy
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddMoney(amount);
            }
		}
        public void SetSeed(int seed)
        {
            UnityEngine.Random.InitState(seed);
        }

        private void Awake()
        {
            // Optimized values: Aggressively reduced for max performance
            initialChunkCount = 12;
            spawnLeadDistance = 200f;
            recycleThreshold = -50f;

            if (matchController == null)
            {
                matchController = FindFirstObjectByType<MatchController>();
            }

            if (scooter == null)
            {
                scooter = FindFirstObjectByType<ScooterController>();
            }

            if (!_hasLoggedMissingRefs && (matchController == null || scooter == null))
            {
                Debug.LogWarning("LevelManager: MatchController veya ScooterController eksik, kaydırma hızı yanlış olabilir.");
                _hasLoggedMissingRefs = true;
            }
        }

        private void Start()
        {
            if (matchController != null)
            {
                matchController.MatchEnded += OnMatchEnded;
            }

            EnsurePhases();
            EnsureSkyboxCycler();

            if (phases.Count == 0)
            {
                Debug.LogWarning("LevelManager: Biyom phase listesi boş.");
                enabled = false;
                return;
            }

            _currentPhaseIndex = 0;
            _currentPhase = phases[_currentPhaseIndex];
            _phaseElapsed = 0f;

            EnsureMatchRunning();
            SpawnInitialChunks();
        }
        
        private void EnsureSkyboxCycler()
        {
            if (SkyboxCycler.Instance == null)
            {
                // Resources'tan prefab yükle
                var prefab = Resources.Load<GameObject>("SkyboxCycler");
                if (prefab != null)
                {
                    var instance = Instantiate(prefab);
                    instance.name = "SkyboxCycler";
                    DontDestroyOnLoad(instance);
                    Debug.Log("[LevelManager] SkyboxCycler oluşturuldu.");
                }
                else
                {
                    // Prefab yoksa yeni oluştur
                    var go = new GameObject("SkyboxCycler");
                    go.AddComponent<SkyboxCycler>();
                    DontDestroyOnLoad(go);
                    Debug.Log("[LevelManager] SkyboxCycler dinamik olarak oluşturuldu.");
                }
            }
        }

        private void Update()
        {
            if (matchController != null && !matchController.IsRunning)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            float scroll = ScrollSpeed * deltaTime;

			Distance += scroll;

            MoveActiveChunks(scroll);
            RecycleFarChunks();
            EnsureRoadAhead();
            UpdatePhase(deltaTime);
			UpdateUI();
        }

        private void EnsureRoadAhead()
        {
            // Keep spawning until we cover the lead distance
            int safetyCounter = 0;
            while (_nextSpawnZ < spawnLeadDistance && safetyCounter < 100)
            {
                SpawnChunkFromPhase(_currentPhase);
                safetyCounter++;
            }
        }

		private void UpdateUI()
		{
			if (distanceText != null)
			{
				distanceText.text = $"Mesafe: {Distance:F0}m";
			}

			if (goldText != null)
			{
				goldText.text = $"Altın: {Gold}";
			}
		}

        private void OnDestroy()
        {
            if (matchController != null)
            {
                matchController.MatchEnded -= OnMatchEnded;
            }
        }

        private void OnMatchEnded()
        {
            // Gold is already saved incrementally in AddGold
            Debug.Log($"LevelManager: Match ended. Final Gold: {Gold}");
        }

        private void SpawnInitialChunks()
        {
            _nextSpawnZ = 0f;
            _activeChunks.Clear();

            if (_currentPhase == null || _currentPhase.chunkPrefabs.Count == 0)
            {
                return;
            }

            int requiredChunkCount = Mathf.Max(initialChunkCount, CalculateMinimumInitialChunks(_currentPhase));

            for (int i = 0; i < requiredChunkCount; i++)
            {
                SpawnChunkFromPhase(_currentPhase);
            }
        }

        private void SpawnChunkFromPhase(BiomePhase phase)
        {
            if (phase.chunkPrefabs.Count == 0)
            {
                return;
            }

            LevelChunk prefab = phase.chunkPrefabs[UnityEngine.Random.Range(0, phase.chunkPrefabs.Count)];
            LevelChunk chunk = GetChunkInstance(prefab);
            
            chunk.transform.SetParent(transform, false);
            Vector3 position = chunk.transform.localPosition;
            position.z = _nextSpawnZ;
            chunk.transform.localPosition = position;
            chunk.gameObject.SetActive(true);
            
            // Chunk içindeki tüm renderer'lara CurvedWorld shader uygula
            ApplyCurvedShaderToChunk(chunk);

            _nextSpawnZ += chunk.Length;
            _activeChunks.Add(chunk);
        }

        private LevelChunk GetChunkInstance(LevelChunk prefab)
        {
            if (!_chunkPools.TryGetValue(prefab, out Queue<LevelChunk> pool))
            {
                pool = new Queue<LevelChunk>();
                _chunkPools[prefab] = pool;
            }

            if (pool.Count > 0)
            {
                LevelChunk chunk = pool.Dequeue();
                _instanceToPrefab[chunk] = prefab;
                return chunk;
            }

            LevelChunk instance = Instantiate(prefab);
            _instanceToPrefab[instance] = prefab;
            return instance;
        }

        private void MoveActiveChunks(float scroll)
        {
            foreach (LevelChunk chunk in _activeChunks)
            {
                Vector3 position = chunk.transform.localPosition;
                position.z -= scroll;
                chunk.transform.localPosition = position;
            }

            _nextSpawnZ -= scroll;
        }

        private void RecycleFarChunks()
        {
            while (_activeChunks.Count > 0)
            {
                LevelChunk first = _activeChunks[0];
                if (first.transform.localPosition.z > recycleThreshold)
                {
                    break;
                }

                _activeChunks.RemoveAt(0);
                ReturnChunkToPool(first);
                // Removed SpawnChunkFromPhase here to decouple recycling from spawning
            }
        }

        private void ReturnChunkToPool(LevelChunk chunk)
        {
            chunk.gameObject.SetActive(false);
            if (_instanceToPrefab.TryGetValue(chunk, out LevelChunk prefab) && _chunkPools.TryGetValue(prefab, out Queue<LevelChunk> pool))
            {
                pool.Enqueue(chunk);
            }
            else
            {
                Destroy(chunk.gameObject);
            }
        }
        
        /// <summary>
        /// Chunk içindeki tüm MeshRenderer'lara CurvedWorld shader'ini uygular.
        /// Bu sayede SM_Floor_Park gibi eklenen objeler de yol eğrisini takip eder.
        /// </summary>
        private void ApplyCurvedShaderToChunk(LevelChunk chunk)
        {
            if (_curvedShader == null)
            {
                _curvedShader = Shader.Find("Custom/CurvedSimpleLit");
                if (_curvedShader == null) return;
            }
            
            MeshRenderer[] renderers = chunk.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var renderer in renderers)
            {
                Material[] mats = renderer.materials;
                bool changed = false;
                
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && mats[i].shader != _curvedShader)
                    {
                        Texture mainTex = mats[i].HasProperty("_MainTex") ? mats[i].GetTexture("_MainTex") : null;
                        Texture baseTex = mats[i].HasProperty("_BaseMap") ? mats[i].GetTexture("_BaseMap") : null;
                        Color baseColor = mats[i].HasProperty("_BaseColor") ? mats[i].GetColor("_BaseColor") : 
                                         (mats[i].HasProperty("_Color") ? mats[i].GetColor("_Color") : Color.white);
                        
                        Material newMat = new Material(_curvedShader);
                        newMat.name = mats[i].name + "_Curved";
                        
                        if (baseTex != null)
                            newMat.SetTexture("_BaseMap", baseTex);
                        else if (mainTex != null)
                            newMat.SetTexture("_BaseMap", mainTex);
                        
                        newMat.SetColor("_BaseColor", baseColor);
                        
                        mats[i] = newMat;
                        changed = true;
                    }
                }
                
                if (changed)
                    renderer.materials = mats;
            }
        }

        private void UpdatePhase(float deltaTime)
        {
            if (phases.Count <= 1)
            {
                return;
            }

            _phaseElapsed += deltaTime;
            if (_phaseElapsed < _currentPhase.duration)
            {
                return;
            }

            _phaseElapsed = 0f;
            _currentPhaseIndex = (_currentPhaseIndex + 1) % phases.Count;
            _currentPhase = phases[_currentPhaseIndex];
        }

        private void EnsurePhases()
        {
            // Village fazlarını temizle - sadece City ve Winter kullanılıyor
            phases.RemoveAll(p => p.name.Equals("Village", StringComparison.OrdinalIgnoreCase));
            
            if (phases.Count == 0)
            {
                // Sadece City ve Winter haritaları - City ile başla, sonra Winter, sonra tekrar City...
                phases.Add(BuildPhase("City", 45f, DefaultCityChunks));
                phases.Add(BuildPhase("Winter", 45f, DefaultWinterChunks));
                return;
            }

            // City ve Winter yoksa ekle
            bool hasCity = phases.Exists(p => p.name.Equals("City", StringComparison.OrdinalIgnoreCase));
            bool hasWinter = phases.Exists(p => p.name.Equals("Winter", StringComparison.OrdinalIgnoreCase));
            
            if (!hasCity)
            {
                phases.Insert(0, BuildPhase("City", 45f, DefaultCityChunks));
            }
            if (!hasWinter)
            {
                phases.Add(BuildPhase("Winter", 45f, DefaultWinterChunks));
            }

            foreach (BiomePhase phase in phases)
            {
                if (phase.chunkPrefabs.Count == 0)
                {
                    string[] defaults = GetDefaultChunksForPhase(phase.name);
                    if (defaults.Length > 0)
                    {
                        LoadChunksIntoPhase(phase, defaults);
                    }
                }

                if (phase.duration <= 0f)
                {
                    phase.duration = string.Equals(phase.name, "City", StringComparison.OrdinalIgnoreCase) ? 45f :
                        string.Equals(phase.name, "Winter", StringComparison.OrdinalIgnoreCase) ? 45f : 30f;
                }
            }
        }

        private BiomePhase BuildPhase(string name, float duration, IReadOnlyList<string> resourcePaths)
        {
            BiomePhase phase = new BiomePhase
            {
                name = name,
                duration = duration
            };

            LoadChunksIntoPhase(phase, resourcePaths);

            return phase;
        }

        private static void LoadChunksIntoPhase(BiomePhase phase, IReadOnlyList<string> resourcePaths)
        {
            foreach (string path in resourcePaths)
            {
                LevelChunk chunkPrefab = Resources.Load<LevelChunk>(path);
                if (chunkPrefab != null)
                {
                    if (!phase.chunkPrefabs.Contains(chunkPrefab))
                    {
                        phase.chunkPrefabs.Add(chunkPrefab);
                    }
                }
                else
                {
                    Debug.LogWarning($"LevelManager: '{path}' kaynağı yüklenemedi.");
                }
            }
        }

        private static string[] GetDefaultChunksForPhase(string phaseName)
        {
            if (string.IsNullOrEmpty(phaseName))
            {
                return Array.Empty<string>();
            }

            if (phaseName.Equals("City", StringComparison.OrdinalIgnoreCase))
            {
                return DefaultCityChunks;
            }

            if (phaseName.Equals("Winter", StringComparison.OrdinalIgnoreCase))
            {
                return DefaultWinterChunks;
            }

            // Village kaldırıldı - sadece City ve Winter haritaları kullanılıyor
            return Array.Empty<string>();
        }

        private int CalculateMinimumInitialChunks(BiomePhase phase)
        {
            if (phase == null || phase.chunkPrefabs.Count == 0)
            {
                return initialChunkCount;
            }

            float minLength = float.MaxValue;
            foreach (LevelChunk chunk in phase.chunkPrefabs)
            {
                if (chunk == null)
                {
                    continue;
                }

                minLength = Mathf.Min(minLength, chunk.Length);
            }

            if (float.IsInfinity(minLength) || minLength <= 0f)
            {
                minLength = 10f;
            }

            float distanceToCover = GetLeadDistance() + Mathf.Abs(recycleThreshold);
            // +1 chunk of buffer so player never reaches the end before recycling kicks in.
            return Mathf.CeilToInt(distanceToCover / minLength) + 1;
        }

        private float GetLeadDistance()
        {
            float speed = Mathf.Max(0f, ScrollSpeed);
            float dynamicLead = speed * Mathf.Max(0f, spawnLeadTime);
            return Mathf.Max(0f, spawnLeadDistance) + dynamicLead;
        }

        private void EnsureMatchRunning()
        {
            if (matchController != null && !matchController.IsRunning)
            {
                matchController.StartMatch();
            }
        }
    }

    [Serializable]
    public class BiomePhase
    {
        public string name;
        public float duration = 45f;
        public List<LevelChunk> chunkPrefabs = new();
    }
}

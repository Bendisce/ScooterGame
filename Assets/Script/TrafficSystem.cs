using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScooterGame
{
    /// <summary>
    /// Trafik araçlarını ortak seed ile yönetir ve havuza geri döndürür.
    /// </summary>
    public class TrafficSystem : MonoBehaviour
    {
        private static readonly string[] DefaultWithPlayerTraffic = { "Traffic/TrafficCar_Sedan" };
        private static readonly string[] DefaultAgainstTraffic = { "Traffic/TrafficCar_Oncoming" };

        [SerializeField] private MatchController matchController;
        [SerializeField] private ScooterController scooter;
    [SerializeField] private List<TrafficSpawnGroup> spawnGroups = new List<TrafficSpawnGroup>();
    [SerializeField] private Vector2 spawnIntervalRange = new Vector2(0.8f, 1.6f);
    [SerializeField] private float spawnZ = 80f;
    [SerializeField] private float laneSpacing = 3f;
    [SerializeField] private int laneCount = 3;
    [SerializeField] private float minSpawnSpacing = 12f;
    [SerializeField] private int maxActiveVehicles = 18;
    [SerializeField] private int maxActivePerLane = 4;

        private readonly Dictionary<TrafficVehicle, Queue<TrafficVehicle>> _pools = new Dictionary<TrafficVehicle, Queue<TrafficVehicle>>();
        private readonly Dictionary<TrafficVehicle, TrafficVehicle> _instanceToPrefab = new Dictionary<TrafficVehicle, TrafficVehicle>();
        private readonly List<TrafficVehicle> _activeVehicles = new List<TrafficVehicle>();

        private System.Random _random;
        private float _nextSpawnTime;
        private bool _hasLoggedMissingRefs;

        private void OnEnable()
        {
            CacheDependencies();
            EnsureSpawnGroups();
            InitialiseRandom();
            ScheduleNextSpawn(0f);
        }

        private void Update()
        {
            if (scooter == null || matchController == null)
            {
                CacheDependencies();
                if (scooter == null || matchController == null) return;
            }

            if (!matchController.IsRunning)
            {
                return;
            }

            TickActiveVehicles();
            HandleSpawning();
        }

        public void SetSeed(int seed)
        {
            _random = new System.Random(seed);
            ScheduleNextSpawn(0f);
        }

        public void ClearAll()
        {
            foreach (TrafficVehicle vehicle in _activeVehicles)
            {
                Despawn(vehicle);
            }

            _activeVehicles.Clear();
        }

        private void CacheDependencies()
        {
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
                Debug.LogWarning("TrafficSystem: MatchController veya ScooterController atanmadı, trafik güncellenemeyebilir.");
                _hasLoggedMissingRefs = true;
            }
        }

        private void EnsureSpawnGroups()
        {
            if (spawnGroups.Count > 0)
            {
                bool hasValidGroup = false;
                for (int i = spawnGroups.Count - 1; i >= 0; i--)
                {
                    var group = spawnGroups[i];
                    if (group == null)
                    {
                        spawnGroups.RemoveAt(i);
                        continue;
                    }

                    group.prefabs.RemoveAll(p => p == null);
                    if (group.prefabs.Count > 0)
                    {
                        hasValidGroup = true;
                    }
                }

                if (hasValidGroup)
                {
                    Debug.Log($"TrafficSystem: Found {spawnGroups.Count} valid spawn groups.");
                    return;
                }
            }

            Debug.Log("TrafficSystem: No valid spawn groups found. Loading defaults...");
            spawnGroups.Clear();
            spawnGroups.Add(BuildGroup("With Player", DefaultWithPlayerTraffic));
            spawnGroups.Add(BuildGroup("Against Player", DefaultAgainstTraffic));
            Debug.Log($"TrafficSystem: Loaded defaults. Groups count: {spawnGroups.Count}");
        }

        private TrafficSpawnGroup BuildGroup(string name, IReadOnlyList<string> resourcePaths)
        {
            TrafficSpawnGroup group = new TrafficSpawnGroup
            {
                name = name
            };

            foreach (string path in resourcePaths)
            {
                TrafficVehicle prefab = Resources.Load<TrafficVehicle>(path);
                if (prefab != null)
                {
                    group.prefabs.Add(prefab);
                    Debug.Log($"TrafficSystem: Loaded prefab '{path}' for group '{name}'");
                }
                else
                {
                    Debug.LogWarning($"TrafficSystem: '{path}' trafik prefabi bulunamadı.");
                }
            }

            return group;
        }

        private void InitialiseRandom()
        {
            if (_random == null)
            {
                _random = new System.Random(Environment.TickCount);
            }
        }

        private void HandleSpawning()
        {
            if (spawnGroups.Count == 0 || scooter == null)
            {
                return;
            }

            if (maxActiveVehicles > 0 && _activeVehicles.Count >= maxActiveVehicles)
            {
                ScheduleNextSpawn();
                return;
            }

            if (Time.time < _nextSpawnTime)
            {
                return;
            }

            TrafficSpawnGroup group = spawnGroups[_random.Next(spawnGroups.Count)];
            if (group == null || group.prefabs.Count == 0)
            {
                ScheduleNextSpawn();
                return;
            }

            TrafficVehicle prefab = group.prefabs[_random.Next(group.prefabs.Count)];

            if (!TrySelectLane(out int laneIndex))
            {
                ScheduleNextSpawn(spawnIntervalRange.x * 0.5f);
                return;
            }

            TrafficVehicle instance = GetFromPool(prefab);
            instance.PrepareForSpawn(_random);
            float laneX = GetLaneCenterX(laneIndex);

            Vector3 position = transform.position;
            position.x = laneX;
            position += Vector3.forward * spawnZ;
            instance.transform.position = position;
            instance.gameObject.SetActive(true);
            _activeVehicles.Add(instance);

            ScheduleNextSpawn();
        }

        private void TickActiveVehicles()
        {
            float scrollSpeed = scooter != null ? scooter.ForwardSpeed : 20f;
            float deltaTime = Time.deltaTime;

            for (int i = _activeVehicles.Count - 1; i >= 0; i--)
            {
                TrafficVehicle vehicle = _activeVehicles[i];
                vehicle.Tick(scrollSpeed, deltaTime);

                if (vehicle.ShouldDespawn())
                {
                    Despawn(vehicle);
                    _activeVehicles.RemoveAt(i);
                }
            }
        }

        private TrafficVehicle GetFromPool(TrafficVehicle prefab)
        {
            if (!_pools.TryGetValue(prefab, out Queue<TrafficVehicle> pool))
            {
                pool = new Queue<TrafficVehicle>();
                _pools[prefab] = pool;
            }

            if (pool.Count > 0)
            {
                TrafficVehicle pooled = pool.Dequeue();
                _instanceToPrefab[pooled] = prefab;
                return pooled;
            }

            TrafficVehicle instance = Instantiate(prefab, transform);
            _instanceToPrefab[instance] = prefab;
            EnsureVehiclePhysics(instance);
            return instance;
        }

        private void Despawn(TrafficVehicle instance)
        {
            if (instance == null)
            {
                return;
            }

            instance.gameObject.SetActive(false);

            if (_instanceToPrefab.TryGetValue(instance, out TrafficVehicle prefab) && _pools.TryGetValue(prefab, out Queue<TrafficVehicle> pool))
            {
                pool.Enqueue(instance);
                return;
            }

            _instanceToPrefab.Remove(instance);
            Destroy(instance.gameObject);
        }

        /// <summary>
        /// Hareket eden trafik araçlarında static collider kullanımından doğan kaçan çarpışmaları engellemek için
        /// kinematic Rigidbody ekler ve çarpışma modunu uygun değere getirir.
        /// </summary>
        private void EnsureVehiclePhysics(TrafficVehicle vehicle)
        {
            if (vehicle == null) return;
            Rigidbody rb = vehicle.GetComponent<Rigidbody>();
            if (rb == null)
            {
                rb = vehicle.gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = true; // World akışı hareketi script ile yönetildiği için
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
            }
            else
            {
                rb.isKinematic = true;
                if (rb.collisionDetectionMode == CollisionDetectionMode.Discrete)
                {
                    rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                }
            }
        }

        private void ScheduleNextSpawn(float additionalDelay = -1f)
        {
            float delay = additionalDelay >= 0f
                ? additionalDelay
                : Mathf.Lerp(spawnIntervalRange.x, spawnIntervalRange.y, (float)_random.NextDouble());

            _nextSpawnTime = Time.time + delay;
        }

        private bool TrySelectLane(out int laneIndex)
        {
            if (laneCount <= 0)
            {
                laneIndex = 0;
                return true;
            }

            int start = _random.Next(laneCount);
            for (int offset = 0; offset < laneCount; offset++)
            {
                int candidate = (start + offset) % laneCount;
                if (IsLaneAvailable(candidate))
                {
                    laneIndex = candidate;
                    return true;
                }
            }

            laneIndex = -1;
            return false;
        }

        private bool IsLaneAvailable(int laneIndex)
        {
            float laneX = GetLaneCenterX(laneIndex);
            float spawnZWorld = transform.position.z + spawnZ;
            float laneTolerance = Mathf.Max(0.2f, laneSpacing * 0.35f);
            int lanePopulation = 0;

            for (int i = 0; i < _activeVehicles.Count; i++)
            {
                TrafficVehicle vehicle = _activeVehicles[i];
                if (vehicle == null)
                {
                    continue;
                }

                Vector3 vehiclePos = vehicle.transform.position;
                if (Mathf.Abs(vehiclePos.x - laneX) > laneTolerance)
                {
                    continue;
                }

                lanePopulation++;
                if (maxActivePerLane > 0 && lanePopulation >= maxActivePerLane)
                {
                    return false;
                }

                if (minSpawnSpacing <= 0f)
                {
                    continue;
                }

                float distance = Mathf.Abs(spawnZWorld - vehiclePos.z);
                if (distance < minSpawnSpacing)
                {
                    return false;
                }
            }

            return true;
        }

        private float GetLaneCenterX(int laneIndex)
        {
            float offsetFromCenter = laneIndex - (laneCount - 1) * 0.5f;
            return transform.position.x + offsetFromCenter * laneSpacing;
        }
    }
}

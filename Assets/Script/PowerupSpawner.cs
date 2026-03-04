using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScooterGame
{
    /// <summary>
    /// Yol boyunca power-up pickup'larını zamanlamaya göre üretir.
    /// </summary>
    public class PowerupSpawner : MonoBehaviour
    {
        [SerializeField] private MatchController matchController;
        [SerializeField] private ScooterController scooter;
        [SerializeField] private Vector2 spawnIntervalRange = new Vector2(5f, 10f);
        [SerializeField] private float initialSpawnDelay = 2f;
        [SerializeField] private float spawnZ = 70f;
        [SerializeField] private float laneSpacing = 3f;
        [SerializeField] private int laneCount = 3;
        [SerializeField] private int maxActivePowerups = 4;
        [SerializeField] private float heightOffset = 1f;
        [SerializeField] private bool autoLoadFromResources = true;
        [SerializeField] private string resourcesFolder = "Powerups";

        private readonly List<PowerupPickup> _prefabs = new();
        private readonly List<PowerupPickup> _active = new();
        private System.Random _random;
        private float _nextSpawnTime;
        private bool _resourcesLoaded;

        private void OnEnable()
        {
            CacheDependencies();
            EnsureRandom();
            LoadPrefabsIfNeeded();
            _nextSpawnTime = Time.time + Mathf.Max(0f, initialSpawnDelay);
        }

        private void Update()
        {
            CacheDependencies();
            LoadPrefabsIfNeeded();

            if (matchController != null && !matchController.IsRunning)
            {
                return;
            }

            CleanupActive();

            if (_prefabs.Count == 0)
            {
                return;
            }

            if (_active.Count >= maxActivePowerups)
            {
                return;
            }

            if (Time.time < _nextSpawnTime)
            {
                return;
            }

            SpawnPowerup();
            ScheduleNextSpawn();
        }

        private void CacheDependencies()
        {
            matchController ??= FindFirstObjectByType<MatchController>();
            scooter ??= FindFirstObjectByType<ScooterController>();
        }

        private void EnsureRandom()
        {
            _random ??= new System.Random(Environment.TickCount);
        }

        private void LoadPrefabsIfNeeded()
        {
            if (!autoLoadFromResources || _resourcesLoaded)
            {
                return;
            }

            _prefabs.RemoveAll(p => p == null);
            PowerupPickup[] loaded = Resources.LoadAll<PowerupPickup>(resourcesFolder);
            foreach (PowerupPickup pickup in loaded)
            {
                if (pickup != null && !_prefabs.Contains(pickup))
                {
                    _prefabs.Add(pickup);
                }
            }

            if (loaded.Length > 0)
            {
                _resourcesLoaded = true;
            }
        }

        private void CleanupActive()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (_active[i] == null)
                {
                    _active.RemoveAt(i);
                }
            }
        }

        private void SpawnPowerup()
        {
            if (_prefabs.Count == 0)
            {
                return;
            }

            int index = _random.Next(_prefabs.Count);
            PowerupPickup prefab = _prefabs[index];
            if (prefab == null)
            {
                return;
            }

            PowerupPickup instance = Instantiate(prefab, transform);
            Vector3 position = transform.position;
            position += Vector3.forward * spawnZ;

            if (laneCount > 0)
            {
                int laneIndex = _random.Next(laneCount);
                float laneOffset = laneIndex - (laneCount - 1) * 0.5f;
                position += Vector3.right * laneOffset * laneSpacing;
            }

            position.y += heightOffset;
            instance.transform.position = position;

            _active.Add(instance);
        }

        private void ScheduleNextSpawn()
        {
            float min = Mathf.Min(spawnIntervalRange.x, spawnIntervalRange.y);
            float max = Mathf.Max(spawnIntervalRange.x, spawnIntervalRange.y);
            min = Mathf.Max(3f, min);
            max = Mathf.Max(min + 1f, max);

            float t = (float)_random.NextDouble();
            float delay = Mathf.Lerp(min, max, t);
            _nextSpawnTime = Time.time + delay;
        }
    }
}

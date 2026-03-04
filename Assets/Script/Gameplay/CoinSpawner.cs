using UnityEngine;
using System.Collections.Generic;

namespace ScooterGame.Gameplay
{
    public class CoinSpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ScooterController scooter;
        [SerializeField] private MatchController matchController;
        [SerializeField] private GameObject coinPrefab;
        [SerializeField] private string resourcePath = "Coin";

        [Header("Settings")]
        [SerializeField] private float spawnZDistance = 60f; // How far ahead to spawn
        [SerializeField] private float laneSpacing = 3f;
        [SerializeField] private int laneCount = 3;
        [SerializeField] private float spawnInterval = 20f; // Distance between coin groups

        [Header("Patterns")]
        [SerializeField] private int minCoinsPerGroup = 1;
        [SerializeField] private int maxCoinsPerGroup = 1;
        [SerializeField] private float coinSpacing = 1.5f; // Distance between coins in a line

        private float _nextSpawnZ;

        private void Start()
        {
            if (scooter == null)
                scooter = FindFirstObjectByType<ScooterController>();

            if (matchController == null)
                matchController = FindFirstObjectByType<MatchController>();

            if (scooter == null)
            {
                Debug.LogWarning("CoinSpawner: ScooterController not found in scene.");
            }
            else
            {
                Debug.Log($"CoinSpawner: Scooter found. DistanceTraveled={scooter.DistanceTraveled}");
                _nextSpawnZ = scooter.DistanceTraveled + spawnZDistance;
                SpawnCoinGroup();
                _nextSpawnZ += spawnInterval;
            }

            if (coinPrefab == null)
            {
                // Try loading from root Resources
                coinPrefab = Resources.Load<GameObject>(resourcePath);
                
                // Try Powerups folder
                if (coinPrefab == null)
                {
                    coinPrefab = Resources.Load<GameObject>("Powerups/" + resourcePath);
                }

                // Try Prefabs folder
                if (coinPrefab == null)
                {
                    coinPrefab = Resources.Load<GameObject>("Prefabs/" + resourcePath);
                }
                
                if (coinPrefab == null)
                {
                    Debug.LogError($"CoinSpawner: Coin prefab not found. Checked: '{resourcePath}', 'Powerups/{resourcePath}', 'Prefabs/{resourcePath}'.");
                }
                else
                {
                    Debug.Log($"CoinSpawner: Coin prefab loaded successfully: {coinPrefab.name}");
                }
            }
        }

        private void Update()
        {
            // Don't spawn coins until the match is running
            if (matchController == null)
            {
                matchController = FindFirstObjectByType<MatchController>();
                if (matchController == null) return;
            }
            if (!matchController.IsRunning) return;

            if (scooter == null)
            {
                 // Try to find it again (e.g. if spawned late)
                 scooter = FindFirstObjectByType<ScooterController>();
                 if (scooter == null) return;
                 
                 // Initialize spawn Z if we just found the scooter
                 if (_nextSpawnZ == 0) _nextSpawnZ = scooter.DistanceTraveled + spawnZDistance;
            }

            if (scooter.DistanceTraveled + spawnZDistance > _nextSpawnZ)
            {
                Debug.Log($"CoinSpawner: Spawning group at Distance={_nextSpawnZ}");
                SpawnCoinGroup();
                _nextSpawnZ += spawnInterval;
            }
        }

        private void SpawnCoinGroup()
        {
            if (coinPrefab == null) return;

            // Pick a random lane
            int laneIndex = Random.Range(0, laneCount);
            float xPos = (laneIndex - (laneCount - 1) / 2f) * laneSpacing;

            // Pick a random number of coins
            int count = Random.Range(minCoinsPerGroup, maxCoinsPerGroup + 1);

            float currentDistance = scooter.DistanceTraveled;

            for (int i = 0; i < count; i++)
            {
                // Calculate absolute distance for this coin
                float coinDist = _nextSpawnZ + (i * coinSpacing);
                
                // Calculate relative Z position from player
                // If player is at distance 100, and coin is at 160, spawnZ should be 60.
                float spawnZ = coinDist - currentDistance;

                Vector3 spawnPos = new Vector3(xPos, 0.5f, spawnZ);
                GameObject coinObj = Instantiate(coinPrefab, spawnPos, Quaternion.identity);
                
                // Ensure the coin has the correct component
                if (coinObj.GetComponent<Coin>() == null)
                {
                    // If the prefab doesn't have the Coin script, add it.
                    // This handles cases where the prefab might still have the old script or no script.
                    coinObj.AddComponent<Coin>();
                }
            }
        }
    }
}

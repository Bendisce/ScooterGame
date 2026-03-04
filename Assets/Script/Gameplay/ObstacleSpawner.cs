using UnityEngine;

namespace ScooterGame.Gameplay
{
    public class ObstacleSpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ScooterController scooter;
        [SerializeField] private MatchController matchController;
        [SerializeField] private GameObject obstaclePrefab;
        [SerializeField] private string resourcePath = "Obstacles/SM_Env_WaterEdge_Pipe_01";

        [Header("Settings")]
        [SerializeField] private float spawnZDistance = 80f;
        [SerializeField] private float laneSpacing = 3f;
        [SerializeField] private int laneCount = 3;
        [SerializeField] private float spawnIntervalMin = 20f;
        [SerializeField] private float spawnIntervalMax = 35f;
        
        [Header("Enable/Disable")]
        [SerializeField] private bool enableSpawning = true; // Aktif

        private float _nextSpawnZ;

        private void Start()
        {
            if (!enableSpawning) return;
            
            if (scooter == null)
                scooter = FindFirstObjectByType<ScooterController>();

            if (matchController == null)
                matchController = FindFirstObjectByType<MatchController>();

            if (obstaclePrefab == null && !string.IsNullOrEmpty(resourcePath))
            {
                obstaclePrefab = Resources.Load<GameObject>(resourcePath);
                if (obstaclePrefab == null)
                {
                    Debug.LogWarning($"ObstacleSpawner: Could not load prefab at '{resourcePath}'");
                }
            }

            if (scooter != null)
            {
                _nextSpawnZ = scooter.DistanceTraveled + spawnZDistance;
            }
        }

        private void Update()
        {
            if (!enableSpawning || obstaclePrefab == null) return;

            // Don't spawn obstacles until the match is running
            if (matchController == null)
            {
                matchController = FindFirstObjectByType<MatchController>();
                if (matchController == null) return;
            }
            if (!matchController.IsRunning) return;
            
            if (scooter == null)
            {
                scooter = FindFirstObjectByType<ScooterController>();
                if (scooter != null)
                {
                    _nextSpawnZ = scooter.DistanceTraveled + spawnZDistance;
                }
                return;
            }

            if (scooter.DistanceTraveled + spawnZDistance > _nextSpawnZ)
            {
                SpawnObstacle();
                _nextSpawnZ += Random.Range(spawnIntervalMin, spawnIntervalMax);
            }
        }

        private void SpawnObstacle()
        {
            if (obstaclePrefab == null) return;

            // Pick a random X position from the specified set: -5, 5, 1, -1
            float[] xPositions = { -5f, 5f, 1f, -1f };
            float xPos = xPositions[Random.Range(0, xPositions.Length)];

            float spawnZ = _nextSpawnZ - scooter.DistanceTraveled;
            Vector3 spawnPos = new Vector3(xPos, -0.8f, spawnZ); // Y set to -0.8f
            
            // Set rotation to 90 on X axis
            Quaternion rotation = Quaternion.Euler(90f, 0f, 0f);
            
            GameObject obj = Instantiate(obstaclePrefab, spawnPos, rotation);
            
            // Ensure it has the Pothole script
            if (obj.GetComponent<Pothole>() == null)
            {
                obj.AddComponent<Pothole>();
            }
            
            // Ensure it has a trigger collider if the prefab doesn't
            if (obj.GetComponent<Collider>() == null)
            {
                var col = obj.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(1.5f, 0.2f, 1.5f);
            }
            else
            {
                // If it has a collider, make sure it's a trigger
                obj.GetComponent<Collider>().isTrigger = true;
            }
        }
    }
}

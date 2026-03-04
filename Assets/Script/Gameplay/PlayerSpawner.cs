using UnityEngine;
using System.Collections.Generic;
using ScooterGame.Data;
using ScooterGame.Systems;

namespace ScooterGame.Gameplay
{
    public class PlayerSpawner : MonoBehaviour
    {
        public List<ScooterData> availableScooters;
        public Transform spawnPoint;
        public CameraFollow cameraFollow;
        
        private void Start()
        {
            // Auto-find CameraFollow if missing
            if (cameraFollow == null)
            {
                cameraFollow = FindFirstObjectByType<CameraFollow>();
            }

            // Auto-create SpawnPoint if missing
            if (spawnPoint == null)
            {
                GameObject sp = new GameObject("PlayerSpawnPoint");
                // Default position: slightly up and back? Or just zero?
                // Let's put it at (0, 0, 0) for now, or match the camera logic.
                sp.transform.position = new Vector3(0, 0, 0);
                spawnPoint = sp.transform;
            }

            // Always try to load from library first
            var library = Resources.Load<ScooterLibrary>("ScooterLibrary");
            if (library != null && library.scooters.Count > 0)
            {
                availableScooters = new List<ScooterData>(library.scooters);
            }

            SpawnPlayer();
        }

        private void SpawnPlayer()
        {
            if (EconomyManager.Instance == null)
            {
                Debug.LogError("EconomyManager missing! Make sure to start from Main Menu or add it to scene.");
                return;
            }

            string selectedID = EconomyManager.Instance.GetSelectedScooterID();
            ScooterData data = availableScooters.Find(s => s != null && s.scooterID == selectedID);

            if (data == null && availableScooters.Count > 0)
            {
                data = availableScooters.Find(s => s != null); // Fallback to first non-null
            }

            if (data != null && data.scooterPrefab != null)
            {
                GameObject playerGO = Instantiate(data.scooterPrefab, spawnPoint.position, spawnPoint.rotation);

                // --- Auto-Snap to Ground ---
                // Calculate visual bounds (Only MeshRenderers to avoid ParticleSystem issues)
                Bounds bounds = new Bounds(playerGO.transform.position, Vector3.zero);
                var renderers = playerGO.GetComponentsInChildren<Renderer>();
                bool hasBounds = false;

                foreach (var r in renderers)
                {
                    if (r is MeshRenderer || r is SkinnedMeshRenderer)
                    {
                        if (!hasBounds)
                        {
                            bounds = r.bounds;
                            hasBounds = true;
                        }
                        else
                        {
                            bounds.Encapsulate(r.bounds);
                        }
                    }
                }

                if (hasBounds)
                {
                    // Raycast down to find the actual road surface
                    // Start high enough to be above the vehicle and any terrain
                    Vector3 rayStart = playerGO.transform.position + Vector3.up * 50f;
                    RaycastHit[] hits = Physics.RaycastAll(rayStart, Vector3.down, 100f);
                    
                    // Sort by distance to find the highest ground
                    System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

                    bool groundFound = false;
                    foreach (var hit in hits)
                    {
                        // Ignore the player's own colliders and triggers
                        if (!hit.collider.transform.IsChildOf(playerGO.transform) && !hit.collider.isTrigger)
                        {
                            // Calculate offset from pivot to bottom of mesh
                            float pivotToBottom = bounds.min.y - playerGO.transform.position.y;
                            
                            // Move player so bottom sits on hit point
                            Vector3 newPos = playerGO.transform.position;
                            newPos.y = hit.point.y - pivotToBottom + 0.05f; // Add slight offset to prevent Z-fighting/clipping

                            // FIX: Specific offset for SuperMotors_7_ which spawns too low
                            if (data.scooterID == "supermotors_7_")
                            {
                                newPos.y += 0.4f; // Lift it up by 40cm
                                Debug.Log("Applied manual offset for SuperMotors_7_");
                            }

                            playerGO.transform.position = newPos;
                            
                            Debug.Log($"PlayerSpawner: Snapped {data.scooterName} to ground at Y={newPos.y} (Hit: {hit.collider.name})");
                            groundFound = true;
                            break;
                        }
                    }

                    if (!groundFound)
                    {
                        Debug.LogWarning($"PlayerSpawner: Could not find ground for {data.scooterName}! Check SpawnPoint position.");
                    }
                }
                // ---------------------------

                ScooterController controller = playerGO.GetComponent<ScooterController>();

                if (controller != null)
                {
                    // Apply Stats
                    // We need to access GarageManager logic for calculating total stats, 
                    // OR duplicate the logic here. Duplicating is safer to avoid dependency on GarageManager in Gameplay scene.
                    
                    int speedLvl = EconomyManager.Instance.GetStatLevel(data.scooterID, "Speed");
                    int accelLvl = EconomyManager.Instance.GetStatLevel(data.scooterID, "Acceleration");
                    int handlingLvl = EconomyManager.Instance.GetStatLevel(data.scooterID, "Handling");
                    int nitroLvl = EconomyManager.Instance.GetStatLevel(data.scooterID, "Nitro");
                    
                    float speed = data.baseSpeed + (speedLvl * data.speedPerLevel);
                    float accel = data.baseAcceleration + (accelLvl * data.accelPerLevel);
                    float handling = data.baseHandling + (handlingLvl * data.handlingPerLevel);
                    float nitro = data.baseNitro + (nitroLvl * data.nitroPerLevel);

                    controller.ConfigureStats(speed, accel, handling, nitro);

                    // Update Camera
                    if (cameraFollow != null)
                    {
                        cameraFollow.SetTarget(playerGO.transform, controller);

                        // Araç bazlı hız illüzyonu profilini uygula
                        cameraFollow.ApplyVehicleProfile(
                            data.fovBase,
                            data.fovSpeedBoost,
                            data.fovMaxSpeedRef,
                            data.cameraDistanceMultiplier
                        );
                    }

                    // Araç bazlı speed lines yoğunluğunu uygula
                    var speedEffect = playerGO.GetComponentInChildren<SpeedEffectController>();
                    if (speedEffect == null)
                    {
                        speedEffect = FindFirstObjectByType<SpeedEffectController>();
                    }
                    if (speedEffect != null)
                    {
                        speedEffect.ApplyIntensity(data.speedLinesIntensity);
                    }
                    
                    // Update ScoreManager if it exists
                    var scoreManager = FindFirstObjectByType<ScoreManager>();
                    if (scoreManager != null)
                    {
                        scoreManager.SetScooter(controller);
                    }
                }
            }
        }
    }
}

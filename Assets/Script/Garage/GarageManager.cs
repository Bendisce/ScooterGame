using UnityEngine;
using System.Collections.Generic;
using ScooterGame.Data;
using ScooterGame.Systems;

namespace ScooterGame.Garage
{
    public class GarageManager : MonoBehaviour
    {
        [Header("Configuration")]
        public List<ScooterData> availableScooters;
        public Transform spawnPoint; // Where the 3D model appears
        public float rotateSpeed = 30f;

        private int _currentIndex = 0;
        private GameObject _currentModel;

        public ScooterData CurrentScooter => availableScooters[_currentIndex];

        private void Start()
        {
            // Always try to load from library first to get the latest list
            var library = Resources.Load<ScooterLibrary>("ScooterLibrary");
            if (library != null && library.scooters.Count > 0)
            {
                availableScooters = new List<ScooterData>(library.scooters);
            }

            // Ensure we have scooters
            if (availableScooters == null || availableScooters.Count == 0)
            {
                Debug.LogError("GarageManager: No scooters assigned!");
                return;
            }

            // Load the last selected scooter or default to 0
            string lastID = EconomyManager.Instance.GetSelectedScooterID();
            _currentIndex = availableScooters.FindIndex(s => s.scooterID == lastID);
            if (_currentIndex == -1) _currentIndex = 0;

            // Ensure the first scooter is always owned
            if (!EconomyManager.Instance.IsScooterOwned(availableScooters[0].scooterID))
            {
                EconomyManager.Instance.SetScooterOwned(availableScooters[0].scooterID, true);
            }

            // Auto-find SpawnPoint if missing
            if (spawnPoint == null)
            {
                spawnPoint = transform.Find("SpawnPoint");
                if (spawnPoint == null)
                {
                    GameObject sp = new GameObject("SpawnPoint");
                    sp.transform.SetParent(transform);
                    spawnPoint = sp.transform;
                }
            }

            // Auto-position SpawnPoint if it's at zero and we have a camera
            if (spawnPoint != null && spawnPoint.position == Vector3.zero)
            {
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    spawnPoint.position = mainCam.transform.position + mainCam.transform.forward * 4f + Vector3.down * 1f;
                    spawnPoint.LookAt(mainCam.transform);
                    spawnPoint.Rotate(0, 180, 0); // Face the camera
                }
            }

            Update3DModel();
        }

        private void OnValidate()
        {
            if (spawnPoint == null) spawnPoint = transform.Find("SpawnPoint");
        }

        private void Update()
        {
            if (_currentModel != null)
            {
                _currentModel.transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime);
            }
        }

        public void NextScooter()
        {
            _currentIndex = (_currentIndex + 1) % availableScooters.Count;
            Update3DModel();
        }

        public void PrevScooter()
        {
            _currentIndex--;
            if (_currentIndex < 0) _currentIndex = availableScooters.Count - 1;
            Update3DModel();
        }

        private void Update3DModel()
        {
            if (_currentModel != null) Destroy(_currentModel);

            if (CurrentScooter.scooterPrefab != null && spawnPoint != null)
            {
                // Create a container for rotation and centering
                GameObject container = new GameObject("ModelContainer");
                container.transform.SetParent(spawnPoint);
                container.transform.localPosition = Vector3.zero;
                container.transform.localRotation = Quaternion.identity;
                container.transform.localScale = Vector3.one;

                // Instantiate the actual model inside the container
                GameObject model = Instantiate(CurrentScooter.scooterPrefab, container.transform);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one;

                // Calculate bounds to center it
                Bounds bounds = new Bounds(model.transform.position, Vector3.zero);
                var renderers = model.GetComponentsInChildren<Renderer>();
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

                // Fallback to all renderers if no meshes found
                if (!hasBounds && renderers.Length > 0)
                {
                    bounds = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                    hasBounds = true;
                }

                if (hasBounds)
                {
                    // Center the model horizontally based on its visual bounds
                    Vector3 centerWorld = bounds.center;
                    Vector3 centerLocal = container.transform.InverseTransformPoint(centerWorld);
                    
                    // Calculate lift to bring bottom to 0 (align bottom of mesh with spawn point)
                    float liftAmount = container.transform.position.y - bounds.min.y;

                    // Shift model opposite to the center offset for X/Z, and apply lift for Y
                    model.transform.localPosition += new Vector3(-centerLocal.x, liftAmount, -centerLocal.z);
                }

                _currentModel = container;
                
                // Disable any physics or scripts on the preview model if necessary
                var rbs = model.GetComponentsInChildren<Rigidbody>();
                foreach (var rb in rbs) rb.isKinematic = true;
            }
        }

        // --- Actions ---

        public void SelectCurrentScooter()
        {
            if (EconomyManager.Instance.IsScooterOwned(CurrentScooter.scooterID))
            {
                EconomyManager.Instance.SetSelectedScooterID(CurrentScooter.scooterID);
                Debug.Log($"Selected: {CurrentScooter.scooterName}");
            }
        }

        public bool BuyCurrentScooter()
        {
            if (EconomyManager.Instance.IsScooterOwned(CurrentScooter.scooterID)) return false;

            if (EconomyManager.Instance.SpendMoney(CurrentScooter.basePrice))
            {
                EconomyManager.Instance.SetScooterOwned(CurrentScooter.scooterID, true);
                EconomyManager.Instance.SetSelectedScooterID(CurrentScooter.scooterID); // Auto select on buy
                return true;
            }
            return false;
        }

        public bool UpgradeStat(string statName)
        {
            if (!EconomyManager.Instance.IsScooterOwned(CurrentScooter.scooterID)) return false;

            int currentLevel = EconomyManager.Instance.GetStatLevel(CurrentScooter.scooterID, statName);
            if (currentLevel >= CurrentScooter.maxLevel) return false;

            int cost = CurrentScooter.upgradeCostPerLevel * (currentLevel + 1); // Simple cost scaling
            
            if (EconomyManager.Instance.SpendMoney(cost))
            {
                EconomyManager.Instance.SetStatLevel(CurrentScooter.scooterID, statName, currentLevel + 1);
                return true;
            }
            return false;
        }

        // --- Data Retrieval for UI ---

        public bool IsOwned => EconomyManager.Instance.IsScooterOwned(CurrentScooter.scooterID);
        public bool IsSelected => EconomyManager.Instance.GetSelectedScooterID() == CurrentScooter.scooterID;
        
        public int GetStatLevel(string stat) => EconomyManager.Instance.GetStatLevel(CurrentScooter.scooterID, stat);
        
        public float GetTotalStat(string stat)
        {
            int level = GetStatLevel(stat);
            switch (stat)
            {
                case "Speed": return CurrentScooter.baseSpeed + (level * CurrentScooter.speedPerLevel);
                case "Accel": return CurrentScooter.baseAcceleration + (level * CurrentScooter.accelPerLevel);
                case "Handling": return CurrentScooter.baseHandling + (level * CurrentScooter.handlingPerLevel);
                case "Nitro": return CurrentScooter.baseNitro + (level * CurrentScooter.nitroPerLevel);
                default: return 0;
            }
        }

        public int GetUpgradeCost(string stat)
        {
            int level = GetStatLevel(stat);
            if (level >= CurrentScooter.maxLevel) return -1; // Maxed
            return CurrentScooter.upgradeCostPerLevel * (level + 1);
        }
    }
}

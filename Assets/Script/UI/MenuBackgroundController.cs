using UnityEngine;
using System.Collections.Generic;

namespace ScooterGame.UI
{
    [ExecuteAlways]
    public class MenuBackgroundController : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private Vector3 environmentOffset = new Vector3(0, -2f, 15f); // Daha yakına ve yukarı
        [SerializeField] private Vector3 environmentRotation = new Vector3(0, 15, 0);
        [SerializeField] private Color cameraBackgroundColor = new Color(0.1f, 0.1f, 0.15f); 
        [SerializeField] private bool useSkybox = false;
        [SerializeField] private float rotationSpeed = 0.5f;
        [SerializeField] private int chunksToSpawn = 10; // Daha fazla parça
        [SerializeField] private bool spawnAllChunks = true; // Tüm parçaları kullan
        [SerializeField] private float overlapCorrection = 0.5f; // Parçaları birbirine yaklaştırma (Boşlukları kapatmak için)
        
        [Header("Rotasyon Sınırları")]
        [Tooltip("Rotasyonu sınırla (binaların içine girmesini engeller)")]
        [SerializeField] private bool limitRotation = true;
        [Tooltip("Maksimum rotasyon açısı (derece)")]
        [SerializeField] private float maxRotationAngle = 45f;
        [Tooltip("Minimum rotasyon açısı (derece)")]
        [SerializeField] private float minRotationAngle = -45f;
        
        private float _currentRotationAngle = 0f;
        private int _rotationDirection = 1; // 1 = sağa, -1 = sola

        [Header("Atmosphere")]
        [SerializeField] private bool showGroundPlane = true;
        [SerializeField] private bool showParticles = true;
        [SerializeField] private bool overrideStartDefaults = false; // If true, Start() will overwrite inspector defaults (legacy behavior)

        [Header("Lighting")]
        [SerializeField] private Color lightColor = new Color(1f, 0.95f, 0.8f);
        [SerializeField] private float lightIntensity = 1.2f; // Çakışmayı önlemek için minimum mesafe

        [Header("Debug")]
        [SerializeField] private int forceThemeIndex = -1; // -1 for random

        private GameObject _currentEnvironmentRoot;
        
        private readonly string[] _cityChunks =
        {
            "Chunks/City/Sehirparca1", "Chunks/City/Sehirparca2", "Chunks/City/Sehirparca3",
            "Chunks/City/Sehirparca4", "Chunks/City/Sehirparca5", "Chunks/City/Sehirparca6", "Chunks/City/Sehirparca7"
        };
        
        private readonly string[] _winterChunks =
        {
            "Chunks/Winter/Winter1", "Chunks/Winter/Winter2", "Chunks/Winter/Winter3",
            "Chunks/Winter/Winter4", "Chunks/Winter/Winter5", "Chunks/Winter/Winter6"
        };

        private void Start()
        {
            // Optionally override inspector defaults on Start (legacy behavior)
            if (overrideStartDefaults)
            {
                // Force Night Mode settings on Start to ensure user sees the change
                // This overrides inspector values to fix the "it's not working" issue
                useSkybox = false;
                cameraBackgroundColor = new Color(0.1f, 0.1f, 0.15f); // Night Blue
                RenderSettings.fogColor = cameraBackgroundColor;
            }
            
            if (Application.isPlaying)
            {
                SetupRandomEnvironment();
                SetupCamera();
            }
        }

        private void Update()
        {
            if (Application.isPlaying && _currentEnvironmentRoot != null)
            {
                if (limitRotation)
                {
                    // Sınırlı rotasyon - ileri geri sallanır
                    _currentRotationAngle += rotationSpeed * _rotationDirection * Time.deltaTime;
                    
                    // Sınıra ulaşınca yön değiştir
                    if (_currentRotationAngle >= maxRotationAngle)
                    {
                        _currentRotationAngle = maxRotationAngle;
                        _rotationDirection = -1;
                    }
                    else if (_currentRotationAngle <= minRotationAngle)
                    {
                        _currentRotationAngle = minRotationAngle;
                        _rotationDirection = 1;
                    }
                    
                    // Rotasyonu uygula
                    Vector3 baseRotation = environmentRotation;
                    _currentEnvironmentRoot.transform.localRotation = Quaternion.Euler(baseRotation.x, baseRotation.y + _currentRotationAngle, baseRotation.z);
                }
                else
                {
                    // Eski davranış - sürekli dönüş
                    _currentEnvironmentRoot.transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);
                }
            }
        }

        private void OnEnable()
        {
            if (!Application.isPlaying)
            {
                SetupRandomEnvironment();
            }
        }

        private void OnValidate()
        {
            if (!Application.isPlaying)
            {
                if (_currentEnvironmentRoot != null)
                {
                    _currentEnvironmentRoot.transform.localPosition = environmentOffset;
                    _currentEnvironmentRoot.transform.localRotation = Quaternion.Euler(environmentRotation);
                }
                SetupCamera();
            }
        }

        [ContextMenu("Force Refresh Environment")]
        public void SetupRandomEnvironment()
        {
            ClearEnvironment();

            // Create Root
            _currentEnvironmentRoot = new GameObject("EnvironmentRoot");
            _currentEnvironmentRoot.transform.SetParent(transform);
            _currentEnvironmentRoot.transform.localPosition = environmentOffset;
            _currentEnvironmentRoot.transform.localRotation = Quaternion.Euler(environmentRotation);

            // Pick Theme
            int themeIndex = (forceThemeIndex >= 0) ? forceThemeIndex : Random.Range(0, 3);
            
            string[] selectedPool = null;

            switch (themeIndex)
            {
                case 0: // City
                    selectedPool = _cityChunks;
                    break;
                case 1: // Winter
                    selectedPool = _winterChunks;
                    break;
                case 2: // Future / Other
                    Debug.Log("MenuBackground: Theme 3 selected (Placeholder). Falling back to City.");
                    selectedPool = _cityChunks; 
                    break;
                default:
                    selectedPool = _cityChunks;
                    break;
            }

            if (selectedPool != null && selectedPool.Length > 0)
            {
                List<string> sequence = new List<string>();

                if (spawnAllChunks)
                {
                    // Use all chunks in random order
                    List<string> poolList = new List<string>(selectedPool);
                    // Shuffle
                    for (int i = 0; i < poolList.Count; i++)
                    {
                        string temp = poolList[i];
                        int randomIndex = Random.Range(i, poolList.Count);
                        poolList[i] = poolList[randomIndex];
                        poolList[randomIndex] = temp;
                    }
                    sequence.AddRange(poolList);
                    
                    // If we need more length, repeat the shuffled list
                    while (sequence.Count < chunksToSpawn)
                    {
                        sequence.AddRange(poolList);
                    }
                }
                else
                {
                    // Pick random chunks
                    for (int i = 0; i < chunksToSpawn; i++)
                    {
                        sequence.Add(selectedPool[Random.Range(0, selectedPool.Length)]);
                    }
                }

                SpawnChunks(sequence);
            }

            if (showGroundPlane) CreateGround();
            if (showParticles) CreateParticles();
        }

        private void CreateGround()
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "GroundPlane";
            ground.transform.SetParent(_currentEnvironmentRoot.transform);
            ground.transform.localPosition = new Vector3(0, -0.1f, 0); // Yolun hemen altı
            ground.transform.localScale = new Vector3(100, 1, 100); // Devasa zemin
            
            Material groundMat = new Material(Shader.Find("Universal Render Pipeline/Lit")); 
            if (groundMat.shader.name == "Hidden/InternalErrorShader") groundMat = new Material(Shader.Find("Standard"));
            
            // Zemini arkaplan rengiyle aynı yap ki ufukla birleşsin
            groundMat.color = cameraBackgroundColor;
            groundMat.SetColor("_BaseColor", cameraBackgroundColor);
            groundMat.SetFloat("_Smoothness", 0f);
            
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;
        }

        private void CreateParticles()
        {
            GameObject pObj = new GameObject("MenuParticles");
            pObj.transform.SetParent(transform);
            pObj.transform.localPosition = new Vector3(0, 10, 10);
            pObj.transform.localRotation = Quaternion.Euler(90, 0, 0); // Aşağı baksın
            
            ParticleSystem ps = pObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startColor = new Color(1,1,1, 0.3f);
            main.startSize = 0.1f;
            main.startLifetime = 10f;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            
            var emission = ps.emission;
            emission.rateOverTime = 50;
            
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(40, 40, 1);
            
            var renderer = pObj.GetComponent<ParticleSystemRenderer>();
            renderer.material = new Material(Shader.Find("Particles/Standard Unlit"));
        }

        private void SpawnChunks(List<string> sequence)
        {
            float currentZ = 0f;

            foreach (string path in sequence)
            {
                GameObject prefab = Resources.Load<GameObject>(path);

                if (prefab != null)
                {
                    GameObject chunkObj = Instantiate(prefab, _currentEnvironmentRoot.transform);
                    chunkObj.transform.localPosition = new Vector3(0, 0, currentZ);
                    chunkObj.transform.localRotation = Quaternion.identity;

                    // Disable colliders
                    foreach (var col in chunkObj.GetComponentsInChildren<Collider>())
                    {
                        col.enabled = false;
                    }

                    // Calculate length for next position
                    LevelChunk chunkScript = chunkObj.GetComponent<LevelChunk>();
                    float length = 0f;

                    if (chunkScript != null && chunkScript.Length > 0)
                    {
                        length = chunkScript.Length;
                    }
                    else
                    {
                        // Auto-calculate bounds if script is missing
                        var renderers = chunkObj.GetComponentsInChildren<Renderer>();
                        if (renderers.Length > 0)
                        {
                            Bounds bounds = renderers[0].bounds;
                            for (int r = 1; r < renderers.Length; r++)
                                bounds.Encapsulate(renderers[r].bounds);
                            length = bounds.size.z;
                        }
                        else
                        {
                            length = 30f; // Default fallback (daha güvenli bir değer)
                        }
                    }
                    
                    // Apply overlap correction (Boşlukları kapatmak için biraz iç içe geçir)
                    // Ensure overlap is positive to close gaps
                    float correction = Mathf.Max(0f, overlapCorrection); 
                    currentZ += length - correction;
                }
            }
            
            // Center the whole road so it rotates around the middle
            float totalLength = currentZ;
            float centerOffset = totalLength / 2f;
            
            // Shift all children back by half length so pivot is in center
            foreach (Transform child in _currentEnvironmentRoot.transform)
            {
                child.localPosition -= new Vector3(0, 0, centerOffset);
            }
        }

        private void ClearEnvironment()
        {
            if (_currentEnvironmentRoot != null)
            {
                if (Application.isPlaying) Destroy(_currentEnvironmentRoot);
                else DestroyImmediate(_currentEnvironmentRoot);
            }

            var children = new List<GameObject>();
            foreach (Transform child in transform) children.Add(child.gameObject);
            children.ForEach(child => {
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            });
        }

        private void SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null) cam = FindFirstObjectByType<Camera>(); // Fallback if MainCamera tag is missing

            if (cam != null)
            {
                if (useSkybox)
                {
                    cam.clearFlags = CameraClearFlags.Skybox;
                    RenderSettings.fogColor = new Color(0.6f, 0.7f, 0.8f);
                }
                else
                {
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = cameraBackgroundColor;
                    RenderSettings.fogColor = cameraBackgroundColor;
                }

                // Add Fog to hide the "void"
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogStartDistance = 30f;
                RenderSettings.fogEndDistance = 120f; 
            }
            else
            {
                Debug.LogError("MenuBackgroundController: No Camera found in scene!");
            }

            // Setup Light
            Light mainLight = FindFirstObjectByType<Light>();
            if (mainLight != null && mainLight.type == LightType.Directional)
            {
                mainLight.color = lightColor;
                mainLight.intensity = lightIntensity;
                mainLight.transform.rotation = Quaternion.Euler(50f, -30f, 0f); // Güzel bir gölge açısı
            }
        }
    }
}

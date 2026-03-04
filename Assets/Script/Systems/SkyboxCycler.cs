using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ScooterGame.Systems
{
    /// <summary>
    /// Skybox materyallerini belirli aralıklarla değiştirir.
    /// FREE Skybox Extended Shader paketi ile uyumludur.
    /// </summary>
    public class SkyboxCycler : MonoBehaviour
    {
        public static SkyboxCycler Instance { get; private set; }
        
        [Header("Skybox Ayarları")]
        [Tooltip("Döngüde kullanılacak skybox materyalleri")]
        [SerializeField] private Material[] skyboxMaterials;
        
        [Tooltip("Her skybox'un gösterilme süresi (saniye)")]
        [SerializeField] private float cycleDuration = 60f;
        
        [Tooltip("Skybox geçiş süresi (saniye) - Blend için")]
        [SerializeField] private float transitionDuration = 3f;
        
        [Tooltip("Otomatik döngü aktif mi?")]
        [SerializeField] private bool autoRotate = true;
        
        [Tooltip("Rastgele sıralama")]
        [SerializeField] private bool randomOrder = false;
        
        [Header("Işık Ayarları")]
        [Tooltip("Skybox değiştiğinde ambient ışığı güncelle")]
        [SerializeField] private bool updateAmbientLight = true;
        
        [Tooltip("Ambient ışık yoğunluğu")]
        [SerializeField] private float ambientIntensity = 1f;
        
        private int _currentIndex = 0;
        private Coroutine _cycleCoroutine;
        private Material _blendMaterial;
        private bool _isBlending;
        
        public Material CurrentSkybox => skyboxMaterials != null && skyboxMaterials.Length > 0 
            ? skyboxMaterials[_currentIndex] 
            : null;
        
        public int CurrentIndex => _currentIndex;
        public int SkyboxCount => skyboxMaterials?.Length ?? 0;
        
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            LoadSkyboxMaterials();
            
            // Sahne değişikliklerinde skybox'ı yeniden uygula
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        
        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
        
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Yeni sahne yüklendiğinde skybox'ı ve kameraları güncelle
            StartCoroutine(ApplySkyboxAfterSceneLoad());
        }
        
        private IEnumerator ApplySkyboxAfterSceneLoad()
        {
            // Bir frame bekle - sahnenin tam yüklenmesini sağla
            yield return null;
            
            // Skybox'ı yeniden uygula
            if (skyboxMaterials != null && skyboxMaterials.Length > 0)
            {
                ApplySkybox(_currentIndex);
            }
            
            // Tüm kameraları Skybox moduna ayarla
            SetupAllCamerasForSkybox();
        }
        
        /// <summary>
        /// Sahnedeki tüm kameraların clearFlags'ini Skybox olarak ayarlar
        /// </summary>
        public void SetupAllCamerasForSkybox()
        {
            Camera[] allCameras = Camera.allCameras;
            foreach (Camera cam in allCameras)
            {
                if (cam.clearFlags != CameraClearFlags.Skybox)
                {
                    cam.clearFlags = CameraClearFlags.Skybox;
                    Debug.Log($"[SkyboxCycler] Kamera '{cam.name}' clearFlags = Skybox olarak ayarlandı.");
                }
            }
            
            // Main Camera da dahil et
            Camera mainCam = Camera.main;
            if (mainCam != null && mainCam.clearFlags != CameraClearFlags.Skybox)
            {
                mainCam.clearFlags = CameraClearFlags.Skybox;
                Debug.Log($"[SkyboxCycler] Main Camera '{mainCam.name}' clearFlags = Skybox olarak ayarlandı.");
            }
        }
        
        private void Start()
        {
            if (skyboxMaterials == null || skyboxMaterials.Length == 0)
            {
                Debug.LogWarning("[SkyboxCycler] Skybox materyalleri bulunamadı!");
                return;
            }
            
            // İlk skybox'u uygula
            ApplySkybox(_currentIndex);
            
            // Tüm kameraları skybox moduna ayarla
            SetupAllCamerasForSkybox();
            
            if (autoRotate && skyboxMaterials.Length > 1)
            {
                StartCycling();
            }
        }
        
        private void LoadSkyboxMaterials()
        {
            if (skyboxMaterials != null && skyboxMaterials.Length > 0) return;
            
            // Resources'tan skybox materyallerini yükle
            var loadedMaterials = Resources.LoadAll<Material>("Skybox");
            if (loadedMaterials != null && loadedMaterials.Length > 0)
            {
                skyboxMaterials = loadedMaterials;
                Debug.Log($"[SkyboxCycler] {skyboxMaterials.Length} skybox yüklendi.");
                return;
            }
            
            // BOXOPHOBIC skybox materyallerini yükle
            var boxophobicPath = "Assets/BOXOPHOBIC/Skybox Cubemap Extended/Demo/Materials";
            // Runtime'da AssetDatabase kullanamayız, bu yüzden Inspector'dan atanmalı
            
            Debug.LogWarning("[SkyboxCycler] Skybox materyalleri Inspector'dan atanmalı!");
        }
        
        /// <summary>
        /// Skybox döngüsünü başlat
        /// </summary>
        public void StartCycling()
        {
            if (_cycleCoroutine != null)
            {
                StopCoroutine(_cycleCoroutine);
            }
            _cycleCoroutine = StartCoroutine(CycleCoroutine());
        }
        
        /// <summary>
        /// Skybox döngüsünü durdur
        /// </summary>
        public void StopCycling()
        {
            if (_cycleCoroutine != null)
            {
                StopCoroutine(_cycleCoroutine);
                _cycleCoroutine = null;
            }
        }
        
        private IEnumerator CycleCoroutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(cycleDuration);
                NextSkybox();
            }
        }
        
        /// <summary>
        /// Sonraki skybox'a geç
        /// </summary>
        public void NextSkybox()
        {
            if (skyboxMaterials == null || skyboxMaterials.Length <= 1) return;
            
            int nextIndex;
            if (randomOrder)
            {
                do
                {
                    nextIndex = Random.Range(0, skyboxMaterials.Length);
                } while (nextIndex == _currentIndex && skyboxMaterials.Length > 1);
            }
            else
            {
                nextIndex = (_currentIndex + 1) % skyboxMaterials.Length;
            }
            
            SetSkybox(nextIndex);
        }
        
        /// <summary>
        /// Önceki skybox'a geç
        /// </summary>
        public void PreviousSkybox()
        {
            if (skyboxMaterials == null || skyboxMaterials.Length <= 1) return;
            
            int prevIndex = (_currentIndex - 1 + skyboxMaterials.Length) % skyboxMaterials.Length;
            SetSkybox(prevIndex);
        }
        
        /// <summary>
        /// Belirli bir skybox'a geç
        /// </summary>
        public void SetSkybox(int index)
        {
            if (skyboxMaterials == null || index < 0 || index >= skyboxMaterials.Length) return;
            
            if (transitionDuration > 0 && !_isBlending)
            {
                StartCoroutine(BlendToSkybox(index));
            }
            else
            {
                _currentIndex = index;
                ApplySkybox(index);
            }
        }
        
        private IEnumerator BlendToSkybox(int targetIndex)
        {
            if (_isBlending) yield break;
            _isBlending = true;
            
            Material fromMaterial = skyboxMaterials[_currentIndex];
            Material toMaterial = skyboxMaterials[targetIndex];
            
            // Blend materyali oluştur (eğer shader destekliyorsa)
            // Skybox Cubemap Extended shader'ı _Blend özelliğini destekliyor olabilir
            bool supportsBlend = toMaterial.HasProperty("_Blend") || toMaterial.HasProperty("_CubemapBlend");
            
            if (supportsBlend && fromMaterial.shader == toMaterial.shader)
            {
                // Shader blend desteği var
                float elapsed = 0f;
                
                // Blend için geçici materyal
                Material blendMat = new Material(toMaterial);
                blendMat.SetTexture("_Tex", fromMaterial.GetTexture("_Tex"));
                blendMat.SetTexture("_Tex2", toMaterial.GetTexture("_Tex"));
                RenderSettings.skybox = blendMat;
                
                while (elapsed < transitionDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / transitionDuration);
                    
                    if (blendMat.HasProperty("_Blend"))
                    {
                        blendMat.SetFloat("_Blend", t);
                    }
                    else if (blendMat.HasProperty("_CubemapBlend"))
                    {
                        blendMat.SetFloat("_CubemapBlend", t);
                    }
                    
                    yield return null;
                }
                
                // Geçiş tamamlandı, orijinal materyali uygula
                Destroy(blendMat);
            }
            
            _currentIndex = targetIndex;
            ApplySkybox(targetIndex);
            _isBlending = false;
        }
        
        private void ApplySkybox(int index)
        {
            if (skyboxMaterials == null || index < 0 || index >= skyboxMaterials.Length) return;
            
            Material mat = skyboxMaterials[index];
            if (mat == null) return;
            
            RenderSettings.skybox = mat;
            
            // Tüm kameraların clearFlags'ini Skybox yap
            SetupAllCamerasForSkybox();
            
            if (updateAmbientLight)
            {
                RenderSettings.ambientIntensity = ambientIntensity;
                DynamicGI.UpdateEnvironment();
            }
            
            Debug.Log($"[SkyboxCycler] Skybox değiştirildi: {mat.name}");
        }
        
        /// <summary>
        /// Döngü süresini ayarla
        /// </summary>
        public void SetCycleDuration(float seconds)
        {
            cycleDuration = Mathf.Max(5f, seconds);
        }
        
        /// <summary>
        /// Otomatik döngüyü aç/kapa
        /// </summary>
        public void SetAutoRotate(bool enabled)
        {
            autoRotate = enabled;
            
            if (autoRotate && skyboxMaterials != null && skyboxMaterials.Length > 1)
            {
                StartCycling();
            }
            else
            {
                StopCycling();
            }
        }
    }
}

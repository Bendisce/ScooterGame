using UnityEngine;

namespace ScooterGame.Systems
{
    /// <summary>
    /// Pelerin için rüzgar/dalgalanma animasyonu
    /// Hıza göre pelerini hareket ettirir
    /// </summary>
    public class CapeWindEffect : MonoBehaviour
    {
        [Header("Pelerin Referansı")]
        [Tooltip("Pelerin transform'u (boş bırakılırsa bu obje kullanılır)")]
        [SerializeField] private Transform capeTransform;
        
        [Tooltip("Pelerin bone'ları (varsa - cloth simulation için)")]
        [SerializeField] private Transform[] capeBones;

        [Header("Rüzgar Ayarları")]
        [Tooltip("Dalgalanma hızı")]
        [SerializeField] private float waveSpeed = 4f;
        
        [Tooltip("Dalgalanma genliği (açı)")]
        [SerializeField] private float waveAmplitude = 6f;
        
        [Tooltip("İkincil dalga hızı")]
        [SerializeField] private float secondaryWaveSpeed = 6f;
        
        [Tooltip("İkincil dalga genliği")]
        [SerializeField] private float secondaryWaveAmplitude = 4f;
        
        [Header("Hız Etkisi")]
        [Tooltip("Hıza göre arkaya eğilme açısı - 0 = eğilme yok")]
        [SerializeField] private float speedTiltAngle = 0f;  // Eğilme kapalı
        
        [Tooltip("Maksimum hız (bu hızda tam eğilme)")]
        [SerializeField] private float maxSpeed = 30f;
        
        [Tooltip("Eğilme yumuşaklığı")]
        [SerializeField] private float tiltSmoothness = 3f;

        [Header("Sağa-Sola Hareket")]
        [Tooltip("Dönüşte pelerinin yana kayma açısı (0 = kayma yok)")]
        [SerializeField] private float turnSwayAngle = 0f;  // Kayma kapalı
        
        [Tooltip("ScooterController referansı")]
        [SerializeField] private ScooterController scooterController;

        private Vector3 _originalLocalEuler;
        private float _currentTilt;
        private float _currentSway;
        private float _wavePhase;
        private bool _initialized;

        private void Start()
        {
            Initialize();
        }

        private void Initialize()
        {
            if (_initialized) return;
            
            if (capeTransform == null)
            {
                capeTransform = transform;
            }
            
            if (scooterController == null)
            {
                scooterController = GetComponentInParent<ScooterController>();
            }
            
            _originalLocalEuler = capeTransform.localEulerAngles;
            
            // Bone'ları otomatik bul
            if (capeBones == null || capeBones.Length == 0)
            {
                FindCapeBones();
            }
            
            _initialized = true;
        }

        private void FindCapeBones()
        {
            // Pelerin bone'larını ara
            var allChildren = GetComponentsInChildren<Transform>(true);
            var boneList = new System.Collections.Generic.List<Transform>();
            
            foreach (var child in allChildren)
            {
                string lowerName = child.name.ToLower();
                if (lowerName.Contains("bone") || lowerName.Contains("cape") || 
                    lowerName.Contains("cloth") || lowerName.Contains("pelerin"))
                {
                    if (child != capeTransform)
                    {
                        boneList.Add(child);
                    }
                }
            }
            
            capeBones = boneList.ToArray();
            
            if (capeBones.Length > 0)
            {
                Debug.Log($"[CapeWindEffect] {capeBones.Length} bone bulundu");
            }
        }

        private void LateUpdate()
        {
            if (!_initialized) Initialize();
            if (capeTransform == null) return;
            
            float speed = 20f; // Varsayılan hız
            float steer = 0f;
            
            if (scooterController != null)
            {
                speed = scooterController.ForwardSpeed;
                steer = scooterController.AppliedSteer;
            }
            
            // Hız oranı (0-1)
            float speedRatio = Mathf.Clamp01(speed / maxSpeed);
            
            // Arkaya eğilme (hıza göre)
            float targetTilt = speedRatio * speedTiltAngle;
            _currentTilt = Mathf.Lerp(_currentTilt, targetTilt, Time.deltaTime * tiltSmoothness);
            
            // Yana kayma (dönüşe göre)
            float targetSway = -steer * turnSwayAngle;
            _currentSway = Mathf.Lerp(_currentSway, targetSway, Time.deltaTime * tiltSmoothness * 2f);
            
            // Dalga animasyonu
            _wavePhase += Time.deltaTime * waveSpeed * (0.5f + speedRatio);
            float wave = Mathf.Sin(_wavePhase) * waveAmplitude * speedRatio;
            float wave2 = Mathf.Sin(_wavePhase * secondaryWaveSpeed / waveSpeed) * secondaryWaveAmplitude * speedRatio;
            
            // Ana transform'a uygula - SADECE X ekseninde dalgalanma
            Vector3 newEuler = _originalLocalEuler;
            newEuler.x += wave + wave2;  // Sadece ileri-geri dalgalanma, yan kayma yok
            // Z ekseni değiştirilmiyor - pelerin sola sağa kaymayacak
            capeTransform.localEulerAngles = newEuler;
            
            // Bone'lara dalgalanma uygula
            ApplyBoneWaves(speedRatio);
        }

        private void ApplyBoneWaves(float speedRatio)
        {
            if (capeBones == null || capeBones.Length == 0) return;
            
            for (int i = 0; i < capeBones.Length; i++)
            {
                if (capeBones[i] == null) continue;
                
                // Her bone için farklı faz
                float bonePhase = _wavePhase + (i * 0.5f);
                float boneWave = Mathf.Sin(bonePhase) * waveAmplitude * 0.5f * speedRatio;
                float boneWave2 = Mathf.Cos(bonePhase * 1.3f) * secondaryWaveAmplitude * 0.3f * speedRatio;
                
                Vector3 localEuler = capeBones[i].localEulerAngles;
                // Sadece hafif dalgalanma ekle
                localEuler.x += boneWave * 0.1f;
                localEuler.z += boneWave2 * 0.1f;
                capeBones[i].localEulerAngles = localEuler;
            }
        }

        private void OnDisable()
        {
            // Orijinal rotasyona dön
            if (capeTransform != null && _initialized)
            {
                capeTransform.localEulerAngles = _originalLocalEuler;
            }
        }
    }
}

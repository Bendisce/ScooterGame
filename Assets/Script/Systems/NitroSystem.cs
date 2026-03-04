using UnityEngine;
using System;

namespace ScooterGame.Systems
{
    /// <summary>
    /// Nitro Sistemi:
    /// - Makas attıkça nitro bar'ı doluyor
    /// - Butona basınca nitro aktif → hız boost
    /// - Nitro aktifken makas = 2x altın
    /// - Nitro stat'ı: süre ve boost hızını etkiler
    /// </summary>
    public class NitroSystem : MonoBehaviour
    {
        public static NitroSystem Instance { get; private set; }
        
        [Header("Nitro Bar")]
        [Tooltip("Maksimum nitro miktarı")]
        [SerializeField] private float maxNitro = 100f;
        [Tooltip("Her makas başına kazanılan nitro")]
        [SerializeField] private float nitroPerNearMiss = 8f;
        [Tooltip("Her coin başına kazanılan nitro")]
        [SerializeField] private float nitroPerCoin = 1f;
        
        [Header("Boost Ayarları")]
        [Tooltip("Nitro aktifken hız çarpanı")]
        [SerializeField] private float boostSpeedMultiplier = 1.5f;
        [Tooltip("Nitro tükenme hızı (saniyede)")]
        [SerializeField] private float nitroDrainRate = 30f;
        [Tooltip("Minimum nitro gereksinimi (aktifleştirmek için)")]
        [SerializeField] private float minNitroToActivate = 30f;
        
        [Header("Altın Bonusu")]
        [Tooltip("Nitro aktifken altın çarpanı")]
        [SerializeField] private int goldMultiplierWhenActive = 2;
        
        [Header("Efektler")]
        [Tooltip("Nitro aktifken hız çizgileri efekti")]
        [SerializeField] private GameObject speedLinesEffect;
        
        // Runtime
        private float _currentNitro;
        private bool _isNitroActive;
        private ScooterController _scooter;
        private float _nitroStatMultiplier = 1f;
        
        // Events
        public event Action<float> OnNitroChanged;       // 0-1 normalized
        public event Action<bool> OnNitroActiveChanged;   // aktif/pasif
        
        // Properties
        public float CurrentNitro => _currentNitro;
        public float MaxNitro => maxNitro;
        public float NitroPercent => _currentNitro / maxNitro;
        public bool IsNitroActive => _isNitroActive;
        public int GoldMultiplier => _isNitroActive ? goldMultiplierWhenActive : 1;
        
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }
        
        private void Start()
        {
            _scooter = FindFirstObjectByType<ScooterController>();
            
            if (_scooter != null)
            {
                float nitroStat = _scooter.NitroStat;
                ApplyNitroStat(nitroStat);
            }
            else
            {
                // Scooter henüz spawn olmamış, periyodik olarak ara
                InvokeRepeating(nameof(TryFindScooter), 0.5f, 0.5f);
            }
        }
        
        private void TryFindScooter()
        {
            if (_scooter != null)
            {
                CancelInvoke(nameof(TryFindScooter));
                return;
            }
            
            _scooter = FindFirstObjectByType<ScooterController>();
            if (_scooter != null)
            {
                float nitroStat = _scooter.NitroStat;
                ApplyNitroStat(nitroStat);
                CancelInvoke(nameof(TryFindScooter));
                Debug.Log($"[NitroSystem] Scooter bulundu (gecikmeli): {_scooter.name}");
            }
        }
        
        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
        
        private void Update()
        {
            if (_isNitroActive)
            {
                // Nitro tüket
                _currentNitro -= nitroDrainRate * Time.deltaTime;
                
                if (_currentNitro <= 0f)
                {
                    _currentNitro = 0f;
                    DeactivateNitro();
                }
                
                OnNitroChanged?.Invoke(NitroPercent);
            }
            
            // Keyboard input (test)
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.N))
            {
                ToggleNitro();
            }
#endif
        }
        
        /// <summary>
        /// Nitro stat'ına göre değerleri ayarla.
        /// Stat 5 (base) → normal, Stat 10 (max) → 2x süre, 1.8x hız
        /// </summary>
        private void ApplyNitroStat(float nitroStat)
        {
            // Base stat = 3, max stat ≈ 11
            _nitroStatMultiplier = 1f + (nitroStat - 3f) * 0.1f; // 3→1.0, 11→1.8
            
            // Nitro stat arttıkça:
            // - Daha yavaş tükeniyor (drain azalıyor) ama minimum 18/s
            // - Boost hızı artıyor ama max 1.5x
            nitroDrainRate = Mathf.Max(18f, 30f / _nitroStatMultiplier);
            boostSpeedMultiplier = Mathf.Min(1.5f, 1.2f + (nitroStat - 3f) * 0.04f); // 3→1.2x, 11→1.52x→capped 1.5x
            
            Debug.Log($"[NitroSystem] Stat={nitroStat}, DrainRate={nitroDrainRate:F1}/s, BoostMultiplier={boostSpeedMultiplier:F2}x");
        }
        
        #region Public Methods
        
        /// <summary>
        /// Makas atıldığında çağır - nitro bar'ını doldurur.
        /// </summary>
        public void AddNitroFromNearMiss()
        {
            AddNitro(nitroPerNearMiss);
        }
        
        /// <summary>
        /// Coin toplandığında çağır - az nitro ekler.
        /// </summary>
        public void AddNitroFromCoin()
        {
            AddNitro(nitroPerCoin);
        }
        
        /// <summary>
        /// Nitro ekle (herhangi bir kaynaktan).
        /// Nitro aktifken ekleme yapılmaz (sonsuz nitro önlemi).
        /// </summary>
        public void AddNitro(float amount)
        {
            // Nitro aktifken yeni nitro eklenmez - böylece nitro gerçekten biter
            if (_isNitroActive) return;
            
            float oldNitro = _currentNitro;
            _currentNitro = Mathf.Min(_currentNitro + amount, maxNitro);
            
            if (_currentNitro != oldNitro)
            {
                OnNitroChanged?.Invoke(NitroPercent);
            }
        }
        
        /// <summary>
        /// Nitro butonuna basıldığında çağır.
        /// </summary>
        public void ToggleNitro()
        {
            if (_isNitroActive)
            {
                DeactivateNitro();
            }
            else
            {
                ActivateNitro();
            }
        }
        
        /// <summary>
        /// Nitro'yu aktifleştir.
        /// </summary>
        public void ActivateNitro()
        {
            if (_isNitroActive) return;
            if (_currentNitro < minNitroToActivate)
            {
                Debug.Log($"[NitroSystem] Yetersiz nitro: {_currentNitro:F0}/{minNitroToActivate}");
                return;
            }
            
            _isNitroActive = true;
            
            // Hız boost uygula - SpeedMultiplier üzerinden temiz şekilde
            if (_scooter != null)
            {
                _scooter.SpeedMultiplier = boostSpeedMultiplier;
                Debug.Log($"[NitroSystem] NITRO AKTİF! Hedef hız: {_scooter.TargetForwardSpeed:F0} → {_scooter.TargetForwardSpeed * boostSpeedMultiplier:F0} (x{boostSpeedMultiplier:F2})");
            }
            
            // Efekt göster
            if (speedLinesEffect != null)
            {
                speedLinesEffect.SetActive(true);
            }
            
            OnNitroActiveChanged?.Invoke(true);
        }
        
        /// <summary>
        /// Nitro'yu deaktif et.
        /// </summary>
        public void DeactivateNitro()
        {
            if (!_isNitroActive) return;
            
            _isNitroActive = false;
            
            // Hızı normal'e döndür
            if (_scooter != null)
            {
                _scooter.SpeedMultiplier = 1f;
            }
            
            // Efekt gizle
            if (speedLinesEffect != null)
            {
                speedLinesEffect.SetActive(false);
            }
            
            OnNitroActiveChanged?.Invoke(false);
            Debug.Log("[NitroSystem] Nitro bitti.");
        }
        
        /// <summary>
        /// Scooter referansını ayarla (geç başlatan sistemler için).
        /// </summary>
        public void SetScooter(ScooterController scooter)
        {
            _scooter = scooter;
            if (scooter != null)
            {
                ApplyNitroStat(scooter.NitroStat);
            }
        }
        
        #endregion
    }
}

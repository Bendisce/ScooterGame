using UnityEngine;

namespace ScooterGame.Systems
{
    /// <summary>
    /// Kalkan aktifken görsel efekt gösterir.
    /// ScooterController veya Player objesine eklenir.
    /// </summary>
    public class ShieldVisualEffect : MonoBehaviour
    {
        [Header("Shield Visual Settings")]
        [Tooltip("Kalkan aktifken gösterilecek GameObject (örn: parlayan küre)")]
        [SerializeField] private GameObject shieldVisualPrefab;
        
        [Tooltip("Eğer prefab yoksa, basit bir renk efekti için materyal")]
        [SerializeField] private Material shieldMaterial;
        
        [Header("Default Shield Appearance")]
        [SerializeField] private Color shieldColor = new Color(0.2f, 0.6f, 1f, 0.5f);
        [SerializeField] private float shieldScale = 2f;
        [SerializeField] private float pulseSpeed = 2f;
        [SerializeField] private float pulseAmount = 0.1f;
        
        [Header("Audio")]
        [SerializeField] private AudioClip shieldActivateSound;
        [SerializeField] private AudioClip shieldDeactivateSound;
        [SerializeField] private AudioClip shieldHitSound;
        
        private PowerupManager _powerupManager;
        private GameObject _activeShieldVisual;
        private bool _wasShieldActive = false;
        private AudioSource _audioSource;
        
        private void Start()
        {
            _powerupManager = FindFirstObjectByType<PowerupManager>();
            _audioSource = GetComponent<AudioSource>();
            
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
                _audioSource.spatialBlend = 0f; // 2D sound
            }
            
            if (_powerupManager != null)
            {
                _powerupManager.PowerupActivated += OnPowerupActivated;
                _powerupManager.PowerupExpired += OnPowerupExpired;
            }
        }
        
        private void OnDestroy()
        {
            if (_powerupManager != null)
            {
                _powerupManager.PowerupActivated -= OnPowerupActivated;
                _powerupManager.PowerupExpired -= OnPowerupExpired;
            }
        }
        
        private void Update()
        {
            if (_powerupManager == null)
            {
                _powerupManager = FindFirstObjectByType<PowerupManager>();
                return;
            }
            
            bool isShieldActive = _powerupManager.HasShield;
            
            // Shield durumu değişti mi?
            if (isShieldActive != _wasShieldActive)
            {
                if (isShieldActive)
                {
                    ShowShield();
                }
                else
                {
                    HideShield();
                }
                _wasShieldActive = isShieldActive;
            }
            
            // Aktif kalkan animasyonu
            if (_activeShieldVisual != null && isShieldActive)
            {
                AnimateShield();
            }
        }
        
        private void OnPowerupActivated(PowerupType type, float duration)
        {
            if (type == PowerupType.Shield)
            {
                PlaySound(shieldActivateSound);
            }
        }
        
        private void OnPowerupExpired(PowerupType type)
        {
            if (type == PowerupType.Shield)
            {
                PlaySound(shieldDeactivateSound);
            }
        }
        
        /// <summary>
        /// Kalkan çarpışmada kullanıldığında çağrılır
        /// </summary>
        public void OnShieldHit()
        {
            PlaySound(shieldHitSound);
            
            // Kısa bir flash efekti
            if (_activeShieldVisual != null)
            {
                StartCoroutine(FlashShield());
            }
        }
        
        private void ShowShield()
        {
            if (_activeShieldVisual != null) return;
            
            if (shieldVisualPrefab != null)
            {
                _activeShieldVisual = Instantiate(shieldVisualPrefab, transform.position, Quaternion.identity, transform);
            }
            else
            {
                // Varsayılan basit küre efekti
                _activeShieldVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                _activeShieldVisual.name = "ShieldVisual";
                _activeShieldVisual.transform.SetParent(transform);
                _activeShieldVisual.transform.localPosition = Vector3.zero;
                _activeShieldVisual.transform.localScale = Vector3.one * shieldScale;
                
                // Collider'ı kaldır (sadece görsel)
                var collider = _activeShieldVisual.GetComponent<Collider>();
                if (collider != null) Destroy(collider);
                
                // Materyal ayarla
                var renderer = _activeShieldVisual.GetComponent<Renderer>();
                if (renderer != null)
                {
                    if (shieldMaterial != null)
                    {
                        renderer.material = shieldMaterial;
                    }
                    else
                    {
                        // Varsayılan yarı saydam materyal
                        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                        mat.SetFloat("_Surface", 1); // Transparent
                        mat.SetFloat("_Blend", 0); // Alpha
                        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                        mat.SetInt("_ZWrite", 0);
                        mat.renderQueue = 3000;
                        mat.color = shieldColor;
                        renderer.material = mat;
                    }
                }
            }
            
            Debug.Log("[ShieldVisual] Kalkan gösteriliyor");
        }
        
        private void HideShield()
        {
            if (_activeShieldVisual != null)
            {
                Destroy(_activeShieldVisual);
                _activeShieldVisual = null;
            }
            
            Debug.Log("[ShieldVisual] Kalkan gizleniyor");
        }
        
        private void AnimateShield()
        {
            // Nefes alma efekti (pulse)
            float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
            _activeShieldVisual.transform.localScale = Vector3.one * shieldScale * pulse;
            
            // Yavaş rotasyon
            _activeShieldVisual.transform.Rotate(Vector3.up, 30f * Time.deltaTime);
        }
        
        private System.Collections.IEnumerator FlashShield()
        {
            if (_activeShieldVisual == null) yield break;
            
            var renderer = _activeShieldVisual.GetComponent<Renderer>();
            if (renderer == null) yield break;
            
            Color originalColor = renderer.material.color;
            Color flashColor = Color.white;
            
            // Flash
            renderer.material.color = flashColor;
            yield return new WaitForSeconds(0.1f);
            
            if (_activeShieldVisual != null && renderer != null)
            {
                renderer.material.color = originalColor;
            }
        }
        
        private void PlaySound(AudioClip clip)
        {
            if (clip != null && _audioSource != null)
            {
                _audioSource.PlayOneShot(clip);
            }
        }
    }
}

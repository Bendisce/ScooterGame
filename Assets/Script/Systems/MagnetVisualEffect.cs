using UnityEngine;

namespace ScooterGame.Systems
{
    /// <summary>
    /// Mıknatıs aktifken görsel efekt gösterir.
    /// ScooterController veya Player objesine eklenir.
    /// </summary>
    public class MagnetVisualEffect : MonoBehaviour
    {
        [Header("Magnet Visual Settings")]
        [Tooltip("Mıknatıs aktifken gösterilecek GameObject (örn: çemberler, ışınlar)")]
        [SerializeField] private GameObject magnetVisualPrefab;
        
        [Header("Default Magnet Appearance")]
        [SerializeField] private Color magnetColor = new Color(1f, 0.8f, 0.2f, 0.6f);
        [SerializeField] private float magnetRadius = 15f;
        [SerializeField] private float rotationSpeed = 90f;
        
        [Header("Audio")]
        [SerializeField] private AudioClip magnetActivateSound;
        [SerializeField] private AudioClip magnetLoopSound;
        [SerializeField] private AudioClip magnetDeactivateSound;
        
        private PowerupManager _powerupManager;
        private GameObject _activeMagnetVisual;
        private bool _wasMagnetActive = false;
        private AudioSource _audioSource;
        private AudioSource _loopAudioSource;
        
        private void Start()
        {
            _powerupManager = FindFirstObjectByType<PowerupManager>();
            
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
                _audioSource.spatialBlend = 0f;
            }
            
            // Loop için ayrı audio source
            _loopAudioSource = gameObject.AddComponent<AudioSource>();
            _loopAudioSource.playOnAwake = false;
            _loopAudioSource.loop = true;
            _loopAudioSource.spatialBlend = 0f;
            _loopAudioSource.volume = 0.5f;
            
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
            
            bool isMagnetActive = _powerupManager.IsMagnetActive;
            
            // Magnet durumu değişti mi?
            if (isMagnetActive != _wasMagnetActive)
            {
                if (isMagnetActive)
                {
                    ShowMagnet();
                }
                else
                {
                    HideMagnet();
                }
                _wasMagnetActive = isMagnetActive;
            }
            
            // Aktif mıknatıs animasyonu
            if (_activeMagnetVisual != null && isMagnetActive)
            {
                AnimateMagnet();
            }
        }
        
        private void OnPowerupActivated(PowerupType type, float duration)
        {
            if (type == PowerupType.Magnet)
            {
                PlaySound(magnetActivateSound);
                
                if (magnetLoopSound != null && _loopAudioSource != null)
                {
                    _loopAudioSource.clip = magnetLoopSound;
                    _loopAudioSource.Play();
                }
            }
        }
        
        private void OnPowerupExpired(PowerupType type)
        {
            if (type == PowerupType.Magnet)
            {
                PlaySound(magnetDeactivateSound);
                
                if (_loopAudioSource != null && _loopAudioSource.isPlaying)
                {
                    _loopAudioSource.Stop();
                }
            }
        }
        
        private void ShowMagnet()
        {
            if (_activeMagnetVisual != null) return;
            
            if (magnetVisualPrefab != null)
            {
                _activeMagnetVisual = Instantiate(magnetVisualPrefab, transform.position, Quaternion.identity, transform);
            }
            else
            {
                // Varsayılan basit çember efekti
                CreateDefaultMagnetVisual();
            }
            
            Debug.Log("[MagnetVisual] Mıknatıs gösteriliyor");
        }
        
        private void CreateDefaultMagnetVisual()
        {
            _activeMagnetVisual = new GameObject("MagnetVisual");
            _activeMagnetVisual.transform.SetParent(transform);
            _activeMagnetVisual.transform.localPosition = Vector3.zero;
            
            // İç çember
            CreateRing(_activeMagnetVisual.transform, magnetRadius * 0.3f, "InnerRing");
            // Orta çember
            CreateRing(_activeMagnetVisual.transform, magnetRadius * 0.6f, "MiddleRing");
            // Dış çember
            CreateRing(_activeMagnetVisual.transform, magnetRadius, "OuterRing");
        }
        
        private void CreateRing(Transform parent, float radius, string name)
        {
            GameObject ring = new GameObject(name);
            ring.transform.SetParent(parent);
            ring.transform.localPosition = Vector3.zero;
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // Yatay çember
            
            // Line Renderer ile çember çiz
            var lineRenderer = ring.AddComponent<LineRenderer>();
            lineRenderer.useWorldSpace = false;
            lineRenderer.loop = true;
            lineRenderer.startWidth = 0.1f;
            lineRenderer.endWidth = 0.1f;
            
            // Materyal
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = magnetColor;
            lineRenderer.material = mat;
            
            // Çember noktaları
            int segments = 32;
            lineRenderer.positionCount = segments;
            
            for (int i = 0; i < segments; i++)
            {
                float angle = (float)i / segments * 360f * Mathf.Deg2Rad;
                float x = Mathf.Cos(angle) * radius;
                float y = Mathf.Sin(angle) * radius;
                lineRenderer.SetPosition(i, new Vector3(x, y, 0f));
            }
        }
        
        private void HideMagnet()
        {
            if (_activeMagnetVisual != null)
            {
                Destroy(_activeMagnetVisual);
                _activeMagnetVisual = null;
            }
            
            Debug.Log("[MagnetVisual] Mıknatıs gizleniyor");
        }
        
        private void AnimateMagnet()
        {
            // Döndür
            _activeMagnetVisual.transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);
            
            // Çemberleri pulse yap
            float pulse = 0.9f + Mathf.Sin(Time.time * 3f) * 0.1f;
            foreach (Transform child in _activeMagnetVisual.transform)
            {
                if (child.name.Contains("Ring"))
                {
                    float baseScale = child.name.Contains("Inner") ? 0.3f : (child.name.Contains("Middle") ? 0.6f : 1f);
                    child.localScale = Vector3.one * pulse;
                }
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

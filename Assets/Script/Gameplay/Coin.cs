using UnityEngine;
using ScooterGame.Systems;

namespace ScooterGame.Gameplay
{
    /// <summary>
    /// A simplified, standalone Coin script that handles its own movement and collection.
    /// Replaces the complex inheritance chain to ensure reliability.
    /// </summary>
    public class Coin : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private int value = 10;
        [SerializeField] private float rotateSpeed = 180f;
        [SerializeField] private float bobSpeed = 2f;
        [SerializeField] private float bobHeight = 0.5f;
        
        [Header("Magnet Settings")]
        [SerializeField] private float magnetDetectionRange = 15f;
        
        [Header("Effects")]
        [SerializeField] private GameObject pickupEffect;
        [SerializeField] private AudioClip pickupSound;

        private LevelManager _levelManager;
        private PowerupManager _powerupManager;
        private Transform _playerTransform;
        private float _startY;
        private float _spawnTime;
        private bool _beingPulled = false;

        private void Start()
        {
            _levelManager = FindFirstObjectByType<LevelManager>();
            _powerupManager = FindFirstObjectByType<PowerupManager>();
            
            var scooter = FindFirstObjectByType<ScooterController>();
            if (scooter != null) _playerTransform = scooter.transform;
            
            _startY = transform.position.y;
            _spawnTime = Time.time;
            
            // Ensure we have a collider
            if (GetComponent<Collider>() == null)
            {
                var col = gameObject.AddComponent<SphereCollider>();
                col.isTrigger = true;
                col.radius = 0.5f;
            }
        }

        private void Update()
        {
            // Cache references if needed
            if (_powerupManager == null) _powerupManager = FindFirstObjectByType<PowerupManager>();
            if (_playerTransform == null)
            {
                var scooter = FindFirstObjectByType<ScooterController>();
                if (scooter != null) _playerTransform = scooter.transform;
            }
            
            // Check for magnet pull
            if (_powerupManager != null && _powerupManager.IsMagnetActive && _playerTransform != null)
            {
                float distanceToPlayer = Vector3.Distance(transform.position, _playerTransform.position);
                
                if (distanceToPlayer < magnetDetectionRange)
                {
                    _beingPulled = true;
                    
                    // Pull toward player
                    Vector3 pullDirection = (_playerTransform.position - transform.position).normalized;
                    float pullSpeed = _powerupManager.MagnetPullSpeed;
                    
                    transform.position += pullDirection * pullSpeed * Time.deltaTime;
                    
                    // Snap if close enough
                    if (distanceToPlayer < _powerupManager.MagnetSnapDistance)
                    {
                        Collect();
                        return;
                    }
                }
            }
            
            // Normal world scroll (only if not being pulled by magnet)
            if (!_beingPulled)
            {
                if (_levelManager != null)
                {
                    float scroll = _levelManager.ScrollSpeed * Time.deltaTime;
                    Vector3 pos = transform.position;
                    pos.z -= scroll;
                    transform.position = pos;
                }
                else
                {
                    _levelManager = FindFirstObjectByType<LevelManager>();
                }
                
                // Bobbing animation
                float bobOffset = Mathf.Sin((Time.time - _spawnTime) * bobSpeed) * bobHeight;
                Vector3 pos2 = transform.position;
                pos2.y = _startY + bobOffset;
                transform.position = pos2;
            }
            
            // Rotation animation (always)
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime);
            
            // Manuel çarpışma kontrolü (OnTriggerEnter güvenilir olmayabilir)
            CheckPlayerCollision();
            
            // Cleanup if too far behind
            if (transform.position.z < -15f)
            {
                Destroy(gameObject);
            }
        }
        
        private void CheckPlayerCollision()
        {
            if (_playerTransform == null) 
            {
                Debug.LogWarning("[Coin] _playerTransform null!");
                return;
            }
            
            float distance = Vector3.Distance(transform.position, _playerTransform.position);
            
            // Toplama mesafesi
            if (distance < 2.5f)
            {
                Debug.Log($"[Coin] Oyuncu ile çarpışma algılandı! Mesafe: {distance:F2}");
                Collect();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            // Tag veya component kontrolü
            if (other.CompareTag("Player") || 
                other.GetComponent<ScooterController>() != null ||
                other.GetComponentInParent<ScooterController>() != null)
            {
                Collect();
            }
        }

        private void Collect()
        {
            // Calculate gold with multiplier from PowerupManager
            int finalValue = value;
            var powerupManager = FindFirstObjectByType<ScooterGame.PowerupManager>();
            if (powerupManager != null && powerupManager.ActiveScoreMultiplier > 1f)
            {
                finalValue = Mathf.RoundToInt(value * powerupManager.ActiveScoreMultiplier);
                Debug.Log($"[Coin] Altın çarpanı aktif! {value} -> {finalValue} (x{powerupManager.ActiveScoreMultiplier})");
            }
            
            // Add Money via LevelManager (updates UI and Economy)
            if (FindFirstObjectByType<LevelManager>() is LevelManager lm)
            {
                lm.AddGold(finalValue);
            }
            // Fallback: Add directly to Economy if LevelManager is missing
            else if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddMoney(finalValue);
            }

            // Effects
            if (pickupEffect != null)
            {
                Instantiate(pickupEffect, transform.position, Quaternion.identity);
            }

            if (pickupSound != null)
            {
                AudioSource.PlayClipAtPoint(pickupSound, transform.position);
            }

            Destroy(gameObject);
        }
    }
}

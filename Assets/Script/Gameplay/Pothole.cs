using UnityEngine;

namespace ScooterGame.Gameplay
{
    /// <summary>
    /// Represents a stationary obstacle (like a pothole) that scrolls with the world.
    /// Triggers a crash when the player hits it.
    /// </summary>
    public class Pothole : MonoBehaviour
    {
        private LevelManager _levelManager;
        private MatchController _matchController;
        private CrashPenalty _crashPenalty;

        private void Start()
        {
            _levelManager = FindFirstObjectByType<LevelManager>();
            _matchController = FindFirstObjectByType<MatchController>();
            
            // Ensure we have a collider for triggering
            if (GetComponent<Collider>() == null)
            {
                // Add a box collider if none exists (approximate size for a pothole)
                var col = gameObject.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(1f, 0.2f, 1f); 
            }
        }

        private void Update()
        {
            // 1. Movement (Scroll with world - same speed as LevelManager chunks)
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

            // 2. Cleanup
            if (transform.position.z < -20f)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.GetComponent<ScooterController>() != null)
            {
                HandleCrash(other);
            }
        }

        private void HandleCrash(Collider player)
        {
            Debug.Log("Pothole hit!");

            // Önce PowerupManager'dan kalkan kontrolü yap
            var powerupManager = FindFirstObjectByType<PowerupManager>();
            if (powerupManager != null)
            {
                Debug.Log($"[Pothole] PowerupManager bulundu. HasShield: {powerupManager.HasShield}");
                
                if (powerupManager.TryConsumeShield())
                {
                    Debug.Log("[Pothole] Kalkan kullanıldı! Çarpışma engellendi.");
                    // Kalkan efekti göster (opsiyonel)
                    var scooter = player.GetComponent<ScooterController>() ?? player.GetComponentInParent<ScooterController>();
                    if (scooter != null)
                    {
                        // Küçük bir sarsıntı veya efekt eklenebilir
                    }
                    Destroy(gameObject); // Pothole'u yok et
                    return; // Çarpışmayı iptal et
                }
            }
            else
            {
                Debug.LogWarning("[Pothole] PowerupManager bulunamadı!");
            }

            // Kalkan yoksa normal crash işlemi
            if (_matchController != null)
            {
                _matchController.TriggerGameOver();
            }
            
            // Stop the scooter
            var scooter2 = FindFirstObjectByType<ScooterController>();
            if (scooter2 != null)
            {
                scooter2.ApplyCrashPenalty(999f);
            }
        }
    }
}

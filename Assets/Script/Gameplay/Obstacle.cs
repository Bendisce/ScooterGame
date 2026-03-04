using UnityEngine;

namespace ScooterGame.Gameplay
{
    public class Obstacle : MonoBehaviour
    {
        [SerializeField] private float crashDuration = 2f;
        [SerializeField] private GameObject hitEffect;
        [SerializeField] private AudioClip hitSound;

        private bool _hasHit = false;

        private void OnTriggerEnter(Collider other)
        {
            if (_hasHit) return;

            ScooterController scooter = other.GetComponent<ScooterController>();
            if (scooter == null)
            {
                // Try parent if collider is on a child part
                scooter = other.GetComponentInParent<ScooterController>();
            }

            if (scooter != null)
            {
                Hit(scooter);
            }
        }

        private void Hit(ScooterController scooter)
        {
            _hasHit = true;

            // Check for Shield
            PowerupManager powerupManager = FindFirstObjectByType<PowerupManager>();
            if (powerupManager != null && powerupManager.TryConsumeShield())
            {
                // Shield absorbed the hit
                Debug.Log("Obstacle hit absorbed by Shield!");
                // Optional: Play shield hit effect here
                return;
            }

            scooter.ApplyCrashPenalty(crashDuration);

            MatchController match = FindFirstObjectByType<MatchController>();
            if (match != null)
            {
                match.TriggerGameOver();
            }

            if (hitEffect != null)
            {
                Instantiate(hitEffect, transform.position, Quaternion.identity);
            }

            if (hitSound != null)
            {
                AudioSource.PlayClipAtPoint(hitSound, transform.position);
            }

            // Optional: Destroy obstacle or disable collider to prevent double hits
            // Destroy(gameObject); 
        }
    }
}

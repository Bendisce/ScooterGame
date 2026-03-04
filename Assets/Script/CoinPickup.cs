using UnityEngine;
using ScooterGame.Systems;

namespace ScooterGame
{
    /// <summary>
    /// Oyuncunun topladığı altın/para birimi.
    /// </summary>
    public class CoinPickup : PickupItem
    {
        [SerializeField] protected int amount = 10;
        [SerializeField] protected AudioClip collectSfx;

        private LevelManager _levelManager;

        protected override void Awake()
        {
            base.Awake();
            _levelManager = FindFirstObjectByType<LevelManager>();
        }

        protected override void OnCollected(ScooterController collector)
        {
            if (_levelManager != null)
            {
                // Altın çarpanı kontrolü
                int finalAmount = amount;
                var powerupManager = FindFirstObjectByType<PowerupManager>();
                if (powerupManager != null && powerupManager.ActiveScoreMultiplier > 1f)
                {
                    finalAmount = Mathf.RoundToInt(amount * powerupManager.ActiveScoreMultiplier);
                }
                
                // Nitro aktifken 2x altın
                if (ScooterGame.Systems.NitroSystem.Instance != null && ScooterGame.Systems.NitroSystem.Instance.IsNitroActive)
                {
                    finalAmount *= ScooterGame.Systems.NitroSystem.Instance.GoldMultiplier;
                }
                
                _levelManager.AddGold(finalAmount);
            }
            
            // Nitro doldur (az miktar)
            if (ScooterGame.Systems.NitroSystem.Instance != null)
            {
                ScooterGame.Systems.NitroSystem.Instance.AddNitroFromCoin();
            }

            if (AudioManager.Instance != null)
            {
                // Use SfxLibrary if no specific clip assigned
                AudioClip clip = collectSfx != null ? collectSfx : SfxLibrary.PowerupPickupClip;
                AudioManager.Instance.PlaySFX(clip, 0.6f);
            }
            else if (collectSfx != null)
            {
                AudioSource.PlayClipAtPoint(collectSfx, transform.position);
            }
        }
    }
}

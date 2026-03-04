using UnityEngine;

namespace ScooterGame
{
    public enum PowerupType
    {
        Shield = 0,
        Magnet = 1,
        ScoreMultiplier = 2
    }

    /// <summary>
    /// Belirli tipteki power-up'ı toplayan pickup bileşeni.
    /// </summary>
    public class PowerupPickup : PickupItem
    {
        [SerializeField] private PowerupType type = PowerupType.Shield;
        [SerializeField] private float duration = 10f;
        [SerializeField] private float value = 2f;
        [SerializeField] private int shieldCharges = 1;
        [SerializeField] private int scoreReward = 250;
        [SerializeField] private bool scoreOnly = false; // Yalnızca puan ver, power-up etkinleştirme
        [SerializeField] private AudioClip collectSfx;

        private ScoreManager _scoreManager;

        protected override void Awake()
        {
            base.Awake();
            CacheScoreManager();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            CacheScoreManager();
        }

        protected override void OnCollected(ScooterController collector)
        {
            if (!scoreOnly)
            {
                powerupManager?.ActivatePowerup(type, duration, value, shieldCharges);
            }

            if (scoreReward > 0)
            {
                _scoreManager?.RegisterBonusPickup(scoreReward);
            }

            PlayCollectSfx();
        }

        private void CacheScoreManager()
        {
            _scoreManager ??= FindFirstObjectByType<ScoreManager>();
        }

        private void PlayCollectSfx()
        {
            AudioClip clip = collectSfx != null ? collectSfx : SfxLibrary.PowerupPickupClip;
            if (clip == null)
            {
                return;
            }

            AudioSource.PlayClipAtPoint(clip, transform.position);
        }
    }
}

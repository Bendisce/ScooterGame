using System;
using UnityEngine;
using UnityEngine.Events;

namespace ScooterGame
{
    /// <summary>
    /// Maç skorunu hesaplar ve Wheelie çarpanı gibi kuralları uygular.
    /// </summary>
    public class ScoreManager : MonoBehaviour
    {
    [SerializeField] private ScooterController scooter;
    [SerializeField] private PowerupManager powerupManager;
        [SerializeField] private int nearMissScore = 100;
        [SerializeField] private int bonusPickupScore = 250;
        [SerializeField] private int crashPenalty = 500;
        [SerializeField] private float wheelieMultiplier = 2f;

    [Header("Olaylar")]
    [SerializeField] private UnityEvent<int> onScoreChanged;

    public event Action<int> ScoreChanged;

        private int _score;
        private int _nearMissCount;
        private static bool scoreManagerMissingScooterLogged;

        public int CurrentScore => _score;
        public int NearMissCount => _nearMissCount;

        public void SetScooter(ScooterController newScooter)
        {
            if (scooter != null)
            {
                scooter.WheelieStateChanged -= HandleWheelieStateChanged;
            }

            scooter = newScooter;

            if (scooter != null)
            {
                scooter.WheelieStateChanged += HandleWheelieStateChanged;
                scoreManagerMissingScooterLogged = false;
            }
        }

        private void Awake()
        {
            if (scooter == null)
            {
                scooter = FindFirstObjectByType<ScooterController>();
            }

            powerupManager ??= FindFirstObjectByType<PowerupManager>();

            if (scooter == null)
            {
                if (!scoreManagerMissingScooterLogged)
                {
                    Debug.LogWarning("ScoreManager: ScooterController bulunamıyor, wheelie çarpanı devre dışı.");
                    scoreManagerMissingScooterLogged = true;
                }

                return;
            }

            scoreManagerMissingScooterLogged = false;
            scooter.WheelieStateChanged += HandleWheelieStateChanged;
        }

        private void OnDestroy()
        {
            if (scooter != null)
            {
                scooter.WheelieStateChanged -= HandleWheelieStateChanged;
            }
        }

        public void RegisterNearMiss()
        {
            _nearMissCount++;
            int delta = Mathf.RoundToInt(nearMissScore * GetPositiveScoreModifier());
            ChangeScore(delta);

            if (Systems.AnnouncerSystem.Instance != null)
            {
                Systems.AnnouncerSystem.Instance.PlayNearMiss();
            }
        }

        public void RegisterBonusPickup(int valueOverride = 0)
        {
            int baseValue = valueOverride > 0 ? valueOverride : bonusPickupScore;
            int delta = Mathf.RoundToInt(baseValue * GetPositiveScoreModifier());
            ChangeScore(delta);
        }

        public void RegisterCrash()
        {
            ChangeScore(-crashPenalty);
        }

        private float GetPositiveScoreModifier()
        {
            float modifier = 1f;

            if (scooter != null && scooter.IsWheelie)
            {
                modifier *= wheelieMultiplier;
            }

            if (powerupManager != null)
            {
                modifier *= Mathf.Max(1f, powerupManager.ActiveScoreMultiplier);
            }

            return modifier;
        }

        private void ChangeScore(int delta)
        {
            _score = Mathf.Max(0, _score + delta);
            onScoreChanged?.Invoke(_score);
            ScoreChanged?.Invoke(_score);

            // Sync with NetworkScooter if available
            if (scooter != null)
            {
                var netScooter = scooter.GetComponent<Net.NetworkScooter>();
                if (netScooter != null && netScooter.HasInputAuthority)
                {
                    netScooter.NetworkScore = _score;
                }
            }
        }

        private void HandleWheelieStateChanged(bool _)
        {
            // Çarpan sadece anlık hesaplandığından burada işlem yapılmasına gerek yok.
        }
    }
}

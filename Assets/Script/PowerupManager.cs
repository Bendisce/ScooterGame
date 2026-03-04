using System;
using UnityEngine;

namespace ScooterGame
{
    /// <summary>
    /// Aktif power-up durumlarını, sürelerini ve etkileşimlerini yönetir.
    /// </summary>
    public class PowerupManager : MonoBehaviour
    {
    [Header("Referanslar")]
    [SerializeField] private ScooterController scooter;

        [Header("Varsayılan Süreler (sn)")]
        [SerializeField] private float defaultShieldDuration = 12f;
        [SerializeField] private float defaultMagnetDuration = 8f;
        [SerializeField] private float defaultScoreMultiplierDuration = 10f;

        [Header("Mıknatıs Ayarları")]
        [SerializeField] private float magnetPullSpeed = 14f;
        [SerializeField] private float magnetSnapDistance = 1.25f;

        [Header("Tanılama")]
        [SerializeField] private bool logActivations;

        private float _magnetTimer;
        private float _scoreMultiplierTimer;
        private float _scoreMultiplierValue = 1f;
        private float _shieldTimer;
        private int _shieldCharges;

        public bool IsMagnetActive => _magnetTimer > 0f;
        public float ActiveScoreMultiplier => _scoreMultiplierTimer > 0f ? _scoreMultiplierValue : 1f;
        public bool HasShield => _shieldCharges > 0 && _shieldTimer > 0f;
    public int ShieldCharges => Mathf.Max(0, _shieldCharges);
        public float ShieldRemainingTime => Mathf.Max(0f, _shieldTimer);
        public float MagnetRemainingTime => Mathf.Max(0f, _magnetTimer);
        public float ScoreMultiplierRemainingTime => Mathf.Max(0f, _scoreMultiplierTimer);
        public float MagnetPullSpeed => magnetPullSpeed;
        public float MagnetSnapDistance => magnetSnapDistance;

        public event Action<PowerupType, float> PowerupActivated;
        public event Action<PowerupType> PowerupExpired;

        private void Awake()
        {
            CacheDependencies();
            ResetState();
        }

        private void OnEnable()
        {
            CacheDependencies();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            TickMagnet(dt);
            TickScoreMultiplier(dt);
            TickShield(dt);
        }

        public void ActivatePowerup(PowerupType type, float duration, float strength = 0f, int charges = 1)
        {
            CacheDependencies();

            switch (type)
            {
                case PowerupType.Shield:
                    ActivateShield(duration, charges);
                    break;
                case PowerupType.Magnet:
                    ActivateMagnet(duration);
                    break;
                case PowerupType.ScoreMultiplier:
                    ActivateScoreMultiplier(duration, strength);
                    break;
                default:
                    return;
            }

            float remaining = GetRemainingTime(type);
            PowerupActivated?.Invoke(type, remaining);

            if (logActivations)
            {
                Debug.Log($"PowerupManager: {type} etkin -> {remaining:0.0}s");
            }
        }

        public bool TryConsumeShield()
        {
            if (!HasShield)
            {
                return false;
            }

            _shieldCharges = Mathf.Max(0, _shieldCharges - 1);
            if (_shieldCharges == 0)
            {
                _shieldTimer = 0f;
                PowerupExpired?.Invoke(PowerupType.Shield);
            }

            return true;
        }

        private void ActivateShield(float duration, int charges)
        {
            float shieldDuration = duration > 0f ? duration : defaultShieldDuration;
            _shieldTimer = Mathf.Max(_shieldTimer, shieldDuration);
            _shieldCharges += Mathf.Max(1, charges);
        }

        private void ActivateMagnet(float duration)
        {
            float magnetDuration = duration > 0f ? duration : defaultMagnetDuration;
            _magnetTimer = Mathf.Max(_magnetTimer, magnetDuration);
        }

        private void ActivateScoreMultiplier(float duration, float strength)
        {
            float multiplierDuration = duration > 0f ? duration : defaultScoreMultiplierDuration;
            _scoreMultiplierTimer = Mathf.Max(_scoreMultiplierTimer, multiplierDuration);
            _scoreMultiplierValue = strength > 0f ? strength : 2f;
        }

        private void TickMagnet(float deltaTime)
        {
            if (_magnetTimer <= 0f)
            {
                return;
            }

            _magnetTimer = Mathf.Max(0f, _magnetTimer - deltaTime);
            if (_magnetTimer <= 0f)
            {
                PowerupExpired?.Invoke(PowerupType.Magnet);
            }
        }

        private void TickScoreMultiplier(float deltaTime)
        {
            if (_scoreMultiplierTimer <= 0f)
            {
                return;
            }

            _scoreMultiplierTimer = Mathf.Max(0f, _scoreMultiplierTimer - deltaTime);
            if (_scoreMultiplierTimer <= 0f)
            {
                _scoreMultiplierValue = 1f;
                PowerupExpired?.Invoke(PowerupType.ScoreMultiplier);
            }
        }

        private void TickShield(float deltaTime)
        {
            if (_shieldCharges <= 0)
            {
                _shieldTimer = 0f;
                return;
            }

            _shieldTimer = Mathf.Max(0f, _shieldTimer - deltaTime);
            if (_shieldTimer > 0f)
            {
                return;
            }

            _shieldCharges = 0;
            PowerupExpired?.Invoke(PowerupType.Shield);
        }

        private float GetRemainingTime(PowerupType type)
        {
            return type switch
            {
                PowerupType.Shield => ShieldRemainingTime,
                PowerupType.Magnet => MagnetRemainingTime,
                PowerupType.ScoreMultiplier => ScoreMultiplierRemainingTime,
                _ => 0f
            };
        }

        private void CacheDependencies()
        {
            scooter ??= FindFirstObjectByType<ScooterController>();
        }

        private void ResetState()
        {
            _magnetTimer = 0f;
            _scoreMultiplierTimer = 0f;
            _scoreMultiplierValue = 1f;
            _shieldTimer = 0f;
            _shieldCharges = 0;
        }
    }
}

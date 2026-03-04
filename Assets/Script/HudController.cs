using System;
using TMPro;
using UnityEngine;
using ScooterGame.Systems;

namespace ScooterGame
{
    /// <summary>
    /// Basit HUD üzerinden skor, süre ve power-up durumlarını günceller.
    /// </summary>
    public class HudController : MonoBehaviour
    {
        [SerializeField] private MatchController matchController;
        [SerializeField] private PowerupManager powerupManager;
        [SerializeField] private ScooterController scooter;
        
        [Header("UI Elements")]
        [SerializeField] private TMP_Text distanceLabel;
        [SerializeField] private TMP_Text coinLabel;
        
        [Header("Powerup UI")]
        [SerializeField] private TMP_Text shieldStatusLabel;
        [SerializeField] private TMP_Text magnetStatusLabel;
        [SerializeField] private TMP_Text multiplierStatusLabel;
        [SerializeField] private TMP_Text shieldWarningLabel;
        
        [Header("Settings")]
        [SerializeField] private Color activePowerupColor = Color.white;
        [SerializeField] private Color inactivePowerupColor = new Color(1f, 1f, 1f, 0.4f);
        [SerializeField] private float shieldWarningDuration = 1.5f;
        [SerializeField] private string shieldExpiredMessage = "Shield depleted";
        [SerializeField] private string shieldReadyMessage = "Shield ready";
        [SerializeField] private bool showShieldReadyMessage = true;

        private float _shieldWarningTimer;

        private void Awake()
        {
            matchController ??= FindFirstObjectByType<MatchController>();
            powerupManager ??= FindFirstObjectByType<PowerupManager>();
            scooter ??= FindFirstObjectByType<ScooterController>();

            // Try to find UI elements if not assigned
            if (distanceLabel == null) distanceLabel = FindHudText("ScoreText") ?? FindHudText("DistanceText");
            if (coinLabel == null) coinLabel = FindHudText("TimerText") ?? FindHudText("GoldText");
            
            shieldStatusLabel ??= FindHudText("PowerupPanel/ShieldText");
            magnetStatusLabel ??= FindHudText("PowerupPanel/MagnetText");
            multiplierStatusLabel ??= FindHudText("PowerupPanel/MultiplierText");
            shieldWarningLabel ??= FindHudText("PowerupPanel/ShieldWarningText");

            ResetShieldWarning();
        }

        private void OnEnable()
        {
            if (matchController != null)
            {
                matchController.MatchStarted += OnMatchStarted;
            }

            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.OnMoneyChanged += HandleMoneyChanged;
                HandleMoneyChanged(EconomyManager.Instance.CurrentMoney);
            }

            if (powerupManager != null)
            {
                powerupManager.PowerupActivated += HandlePowerupActivated;
                powerupManager.PowerupExpired += HandlePowerupExpired;
            }

            UpdatePowerupStatus();
        }

        private void OnDisable()
        {
            if (matchController != null)
            {
                matchController.MatchStarted -= OnMatchStarted;
            }

            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.OnMoneyChanged -= HandleMoneyChanged;
            }

            if (powerupManager != null)
            {
                powerupManager.PowerupActivated -= HandlePowerupActivated;
                powerupManager.PowerupExpired -= HandlePowerupExpired;
            }
        }

        private void OnMatchStarted()
        {
            if (scooter == null)
            {
                scooter = FindFirstObjectByType<ScooterController>();
            }
        }

        private void Update()
        {
            if (scooter == null)
            {
                scooter = FindFirstObjectByType<ScooterController>();
            }

            UpdatePowerupStatus();
            UpdateShieldWarning(Time.deltaTime);
            
            if (scooter != null && distanceLabel != null)
            {
                distanceLabel.text = $"{scooter.DistanceTraveled:F0}m";
            }
        }

        private void HandleMoneyChanged(int amount)
        {
            if (coinLabel != null)
            {
                coinLabel.text = $"{amount}";
            }
        }

        private TMP_Text FindHudText(string path)
        {
            // Search in children (recursive might be better but direct path is safer if known)
            Transform t = transform.Find(path);
            if (t == null)
            {
                // Try recursive search if direct path fails
                foreach (var text in GetComponentsInChildren<TMP_Text>(true))
                {
                    if (text.name == path || text.name == System.IO.Path.GetFileName(path)) return text;
                }
            }
            return t?.GetComponent<TMP_Text>();
        }

        private void HandlePowerupActivated(PowerupType type, float _)
        {
            if (type == PowerupType.Shield && showShieldReadyMessage)
            {
                TriggerShieldBanner(shieldReadyMessage);
            }
        }

        private void HandlePowerupExpired(PowerupType type)
        {
            if (type == PowerupType.Shield)
            {
                TriggerShieldBanner(shieldExpiredMessage);
            }
        }

        private void UpdatePowerupStatus()
        {
            UpdateShieldStatus();
            UpdateMagnetStatus();
            UpdateMultiplierStatus();
        }

        private void UpdateShieldStatus()
        {
            if (shieldStatusLabel == null)
            {
                return;
            }

            if (powerupManager != null && powerupManager.HasShield)
            {
                float time = powerupManager.ShieldRemainingTime;
                int charges = powerupManager.ShieldCharges;
                shieldStatusLabel.text = $"Shield {time:0.0}s ({charges})";
                shieldStatusLabel.color = activePowerupColor;
            }
            else
            {
                shieldStatusLabel.text = "Shield --";
                shieldStatusLabel.color = inactivePowerupColor;
            }
        }

        private void UpdateMagnetStatus()
        {
            if (magnetStatusLabel == null)
            {
                return;
            }

            if (powerupManager != null && powerupManager.IsMagnetActive)
            {
                float time = powerupManager.MagnetRemainingTime;
                magnetStatusLabel.text = $"Magnet {time:0.0}s";
                magnetStatusLabel.color = activePowerupColor;
            }
            else
            {
                magnetStatusLabel.text = "Magnet --";
                magnetStatusLabel.color = inactivePowerupColor;
            }
        }

        private void UpdateMultiplierStatus()
        {
            if (multiplierStatusLabel == null)
            {
                return;
            }

            if (powerupManager != null && powerupManager.ScoreMultiplierRemainingTime > 0f && powerupManager.ActiveScoreMultiplier > 1f)
            {
                float time = powerupManager.ScoreMultiplierRemainingTime;
                float value = powerupManager.ActiveScoreMultiplier;
                multiplierStatusLabel.text = $"Multiplier x{value:0.0} {time:0.0}s";
                multiplierStatusLabel.color = activePowerupColor;
            }
            else
            {
                multiplierStatusLabel.text = "Multiplier x1";
                multiplierStatusLabel.color = inactivePowerupColor;
            }
        }

        private void TriggerShieldBanner(string message)
        {
            if (shieldWarningLabel == null || shieldWarningDuration <= 0f)
            {
                return;
            }

            shieldWarningLabel.text = message;
            _shieldWarningTimer = shieldWarningDuration;
            SetShieldWarningAlpha(1f);
        }

        private void UpdateShieldWarning(float deltaTime)
        {
            if (shieldWarningLabel == null)
            {
                return;
            }

            if (_shieldWarningTimer <= 0f)
            {
                return;
            }

            _shieldWarningTimer = Mathf.Max(0f, _shieldWarningTimer - deltaTime);
            float alpha = Mathf.Clamp01(_shieldWarningTimer / shieldWarningDuration);
            SetShieldWarningAlpha(alpha);

            if (_shieldWarningTimer <= 0f)
            {
                shieldWarningLabel.text = string.Empty;
            }
        }

        private void ResetShieldWarning()
        {
            _shieldWarningTimer = 0f;

            if (shieldWarningLabel != null)
            {
                shieldWarningLabel.text = string.Empty;
                SetShieldWarningAlpha(0f);
            }
        }

        private void SetShieldWarningAlpha(float alpha)
        {
            if (shieldWarningLabel == null)
            {
                return;
            }

            Color color = shieldWarningLabel.color;
            color.a = Mathf.Clamp01(alpha);
            shieldWarningLabel.color = color;
        }
    }
}

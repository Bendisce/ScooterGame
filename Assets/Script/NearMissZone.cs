using System.Collections.Generic;
using UnityEngine;
using ScooterGame.Net;
using ScooterGame.Memes;
using Fusion;

namespace ScooterGame
{
    /// <summary>
    /// Scooter'ın yanına yerleştirilen tetikleyiciler aracılığıyla makas (near-miss) olaylarını yakalar.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class NearMissZone : MonoBehaviour
    {
        [SerializeField] private ScoreManager scoreManager;
        
        private NetworkScooter _networkScooter;
        private readonly HashSet<Collider> _tracked = new HashSet<Collider>();

        private void Awake()
        {
            if (scoreManager == null)
            {
                scoreManager = FindFirstObjectByType<ScoreManager>();
            }
            _networkScooter = GetComponentInParent<NetworkScooter>();
        }

        private void Reset()
        {
            Collider collider = GetComponent<Collider>();
            collider.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            // Araçları hem tag hem de parent'taki TrafficVehicle üzerinden tespit et
            if (!(other != null && (other.CompareTag("Traffic") || other.GetComponentInParent<TrafficVehicle>() != null)))
            {
                return;
            }

            _tracked.Add(other);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!_tracked.Remove(other))
            {
                return;
            }

            Debug.Log("[NearMissZone] MAKAS TESPİT EDİLDİ!");
            
            scoreManager?.RegisterNearMiss();

            // Play Announcer Line
            ScooterGame.Systems.AnnouncerSystem.Instance?.PlayNearMiss();

            // Play Near Miss SFX - GameSoundManager cooldown'ı kendi halleder
            if (ScooterGame.Shop.GameSoundManager.Instance != null)
            {
                ScooterGame.Shop.GameSoundManager.Instance.PlayScissorSound();
            }
            else if (ScooterGame.Systems.AudioManager.Instance != null)
            {
                ScooterGame.Systems.AudioManager.Instance.PlaySFX("Audio/SFX/makas", 1.0f);
            }

            // Trigger Custom Horn
            if (_networkScooter != null && _networkScooter.Object != null && _networkScooter.HasInputAuthority)
            {
                if (CustomHornManager.Instance != null)
                {
                    CustomHornManager.Instance.BroadcastPlayHorn(transform.position);
                }
            }
            
            // Meme Popup göster (Brainrot efekti!)
            if (MemePopupManager.Instance != null)
            {
                MemePopupManager.Instance.TriggerMemePopup();
            }
            
            // Nitro doldur
            if (ScooterGame.Systems.NitroSystem.Instance != null)
            {
                ScooterGame.Systems.NitroSystem.Instance.AddNitroFromNearMiss();
            }
            
            // Nitro aktifken 2x altın ver
            if (ScooterGame.Systems.NitroSystem.Instance != null && ScooterGame.Systems.NitroSystem.Instance.IsNitroActive)
            {
                var levelManager = FindFirstObjectByType<LevelManager>();
                if (levelManager != null)
                {
                    levelManager.AddGold(10); // Ekstra altın (normal makas altın vermiyordu, artık nitro ile veriyor)
                }
            }
        }
    }
}

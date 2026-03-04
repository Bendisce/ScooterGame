using UnityEngine;
using Fusion;
using System.Linq;

namespace ScooterGame.Net
{
    /// <summary>
    /// Tracks player positions and detects overtakes in a networked match.
    /// </summary>
    public class OvertakeDetector : NetworkBehaviour
    {
        [SerializeField] private NetworkAudioController audioController;
        [SerializeField] private float checkInterval = 0.5f;

        [Networked] private float DistanceTraveled { get; set; }

        private ScooterController _myScooter;
        private TickTimer _checkTimer;
        private static System.Collections.Generic.List<OvertakeDetector> _allRacers = new System.Collections.Generic.List<OvertakeDetector>();

        public override void Spawned()
        {
            _myScooter = GetComponent<ScooterController>();
            audioController = GetComponent<NetworkAudioController>();
            _allRacers.Add(this);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _allRacers.Remove(this);
        }

        public override void FixedUpdateNetwork()
        {
            if (_myScooter != null)
            {
                DistanceTraveled = _myScooter.DistanceTraveled;
            }

            if (!Object.HasStateAuthority) return;

            if (_checkTimer.ExpiredOrNotRunning(Runner))
            {
                CheckForOvertakes();
                _checkTimer = TickTimer.CreateFromSeconds(Runner, checkInterval);
            }
        }

        private void CheckForOvertakes()
        {
            // Simple logic: If I was behind someone, and now I am ahead, trigger music.
            // For this simple implementation, we'll just check if I'm currently ahead of anyone nearby
            // A more robust system would track rank changes.
            
            // Placeholder: If I am the leader and I wasn't before? 
            // Or simpler: If I pass someone within a certain range.
            
            // Let's implement a simple "Rank Change" detection if we had a RaceManager.
            // Since we don't have a full RaceManager yet, we will trigger it if we are leading.
            
            // TODO: Implement precise overtake logic when RaceManager is available.
            // For now, we can test by triggering manually or randomly for proof of concept.
        }
        
        // Public method to be called by a future RaceManager
        public void OnOvertakeSuccess()
        {
            if (audioController != null)
            {
                audioController.TriggerOvertakeMusic();
            }
        }
    }
}

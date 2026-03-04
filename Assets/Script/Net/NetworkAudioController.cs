using UnityEngine;
using Fusion;

namespace ScooterGame.Net
{
    /// <summary>
    /// Handles network-synced audio events, specifically "Overtake Music".
    /// </summary>
    public class NetworkAudioController : NetworkBehaviour
    {
        [Header("Settings")]
        [SerializeField] private float overtakeMusicDuration = 8f;
        [SerializeField] private float overtakeCooldown = 15f;

        // Networked property to sync which clip ID is playing
        // -1 = No music override
        // 0-N = Index of the clip in the shared library
        [Networked]
        private int ActiveOvertakeMusicIndex { get; set; } = -1;

        [Networked]
        private TickTimer OvertakeMusicTimer { get; set; }

        private float _localCooldownTimer;
        private int _mySelectedClipIndex = 0; // The clip THIS player wants to play when overtaking
        private int _lastOvertakeMusicIndex = -1;

        public override void Spawned()
        {
            // Load player's preference
            // For now, we just pick a random index or 0 as a placeholder.
            // In a real UI, this would be set from PlayerPrefs via MusicSelectionManager
            _mySelectedClipIndex = 0; 
            _lastOvertakeMusicIndex = ActiveOvertakeMusicIndex;
        }

        public override void FixedUpdateNetwork()
        {
            if (OvertakeMusicTimer.Expired(Runner))
            {
                ActiveOvertakeMusicIndex = -1;
                OvertakeMusicTimer = TickTimer.None;
            }
        }

        public override void Render()
        {
            // Manual change detection to avoid Changed<T> issues
            if (ActiveOvertakeMusicIndex != _lastOvertakeMusicIndex)
            {
                HandleMusicChange(ActiveOvertakeMusicIndex);
                _lastOvertakeMusicIndex = ActiveOvertakeMusicIndex;
            }

            if (_localCooldownTimer > 0)
            {
                _localCooldownTimer -= Time.deltaTime;
            }
        }

        /// <summary>
        /// Call this when the local player overtakes an opponent.
        /// </summary>
        public void TriggerOvertakeMusic()
        {
            if (!Object.HasStateAuthority) return; // Only the owner can trigger their own music
            if (_localCooldownTimer > 0) return;

            // Start the music on the network
            ActiveOvertakeMusicIndex = _mySelectedClipIndex;
            OvertakeMusicTimer = TickTimer.CreateFromSeconds(Runner, overtakeMusicDuration);
            
            _localCooldownTimer = overtakeCooldown;
        }

        private void HandleMusicChange(int index)
        {
            if (index != -1)
            {
                // A player has triggered their overtake music!
                // We need to find which clip corresponds to this index.
                // For simplicity, we'll assume all clients have the same list of "Overtake Clips" in Resources.
                
                AudioClip[] clips = Resources.LoadAll<AudioClip>("Audio/OvertakeMusic");
                if (clips != null && index < clips.Length)
                {
                    AudioClip clipToPlay = clips[index];
                    
                    // Play this clip with high priority, ducking other sounds if needed
                    // We use PlayOneShot or temporarily swap the music track
                    if (Systems.AudioManager.Instance != null)
                    {
                        // Option A: Play as SFX (simpler, mixes with bg music)
                        Systems.AudioManager.Instance.PlaySFX(clipToPlay, 1.0f);
                        
                        // Option B: Duck BG music and play this (more dramatic)
                        // Ideally AudioManager would support "Priority Music" or "Ducking"
                    }
                }
            }
        }
    }
}

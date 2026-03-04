using UnityEngine;
using ScooterGame.Systems.Audio;

namespace ScooterGame.Systems
{
    public class AnnouncerSystem : MonoBehaviour
    {
        public static AnnouncerSystem Instance { get; private set; }

        [SerializeField] private AudioSource voiceSource;
        [SerializeField] private float minDelayBetweenLines = 3f;

        private AnnouncerProfile _currentProfile;
        private float _lastSpeakTime;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            if (voiceSource == null)
            {
                voiceSource = gameObject.AddComponent<AudioSource>();
                voiceSource.spatialBlend = 0f; // 2D sound
            }
        }

        private void Start()
        {
            _currentProfile = AudioContentManager.GetSelectedAnnouncerProfile();
        }

        public void PlayNearMiss()
        {
            if (!CanSpeak()) return;
            if (_currentProfile == null || _currentProfile.nearMissClips == null || _currentProfile.nearMissClips.Count == 0) return;

            PlayRandomClip(_currentProfile.nearMissClips);
        }

        public void PlayCrash()
        {
            // Crash lines should probably override others or have high priority
            if (_currentProfile == null || _currentProfile.crashClips == null || _currentProfile.crashClips.Count == 0) return;

            PlayRandomClip(_currentProfile.crashClips);
        }

        public void PlayOvertake()
        {
            if (!CanSpeak()) return;
            if (_currentProfile == null || _currentProfile.overtakeClips == null || _currentProfile.overtakeClips.Count == 0) return;

            PlayRandomClip(_currentProfile.overtakeClips);
        }

        private bool CanSpeak()
        {
            return Time.time > _lastSpeakTime + minDelayBetweenLines;
        }

        private void PlayRandomClip(System.Collections.Generic.List<AudioClip> clips)
        {
            if (clips.Count == 0) return;
            
            AudioClip clip = clips[Random.Range(0, clips.Count)];
            if (clip != null)
            {
                voiceSource.PlayOneShot(clip);
                _lastSpeakTime = Time.time + clip.length;
            }
        }
    }
}

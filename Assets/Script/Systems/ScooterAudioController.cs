using UnityEngine;

namespace ScooterGame.Systems
{
    [RequireComponent(typeof(AudioSource))]
    public class ScooterAudioController : MonoBehaviour
    {
        [SerializeField] private ScooterController scooter;
        [SerializeField] private float minPitch = 0.8f;
        [SerializeField] private float maxPitch = 2.0f;
        [SerializeField] private float maxSpeedForPitch = 30f;

        private AudioSource _audioSource;
        private bool _hasClip; // Cached for thread safety
        
        // Procedural Engine Sound Params
        private float _phase;
        private System.Random _random = new System.Random();
        private float[] _noiseBuffer;

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            _audioSource.loop = true;
            _audioSource.playOnAwake = true;
            _audioSource.spatialBlend = 0.5f; // Partially 2D/3D
            _audioSource.volume = 1.0f; // Ensure max volume

            if (scooter == null)
            {
                scooter = GetComponentInParent<ScooterController>();
            }
        }

        private void Start()
        {
            ApplyEngineProfile();
            _audioSource.Play();
        }

        public void ApplyEngineProfile()
        {
            var profile = Audio.AudioContentManager.GetSelectedEngineProfile();
            
            if (profile != null && profile.engineLoopClip != null)
            {
                _audioSource.clip = profile.engineLoopClip;
                minPitch = profile.minPitch;
                maxPitch = profile.maxPitch;
            }
            else
            {
                // Fallback to default resource if no profile or clip
                if (_audioSource.clip == null)
                {
                    AudioClip scooterClip = Resources.Load<AudioClip>("Audio/SFX/elektrikli_scooter");
                    if (scooterClip != null)
                    {
                        _audioSource.clip = scooterClip;
                    }
                }
            }

            _hasClip = _audioSource.clip != null;
        }

        private void Update()
        {
            if (scooter == null) return;

            // Update cached value on Main Thread to avoid race conditions/errors in OnAudioFilterRead
            _hasClip = _audioSource.clip != null;

            float speedRatio = Mathf.Clamp01(scooter.ForwardSpeed / maxSpeedForPitch);
            float targetPitch = Mathf.Lerp(minPitch, maxPitch, speedRatio);
            
            _audioSource.pitch = Mathf.Lerp(_audioSource.pitch, targetPitch, Time.deltaTime * 5f);
        }

        // Simple procedural engine noise generator
        // If an AudioClip is assigned to the AudioSource, this will be ignored/mixed.
        // If no AudioClip is assigned, this runs.
        private void OnAudioFilterRead(float[] data, int channels)
        {
            // CRITICAL: Do not access Unity Objects (like _audioSource.clip) here. It runs on a separate thread.
            if (_hasClip) return;

            // Generate simple filtered noise for engine hum
            for (int i = 0; i < data.Length; i += channels)
            {
                // White noise
                float noise = ((float)_random.NextDouble() * 2f) - 1f;
                
                // Simple Low Pass Filter simulation (moving average)
                // We use the pitch to control the "RPM" somewhat
                
                // Just outputting noise is too harsh. Let's make it a saw/square wave mix for "motor" sound.
                _phase += 100f * _audioSource.pitch / 44100f; // Base frequency
                if (_phase > 1f) _phase -= 1f;

                float signal = (_phase < 0.5f ? 1f : -1f) * 0.2f; // Square wave
                signal += noise * 0.1f; // Add some grit

                for (int c = 0; c < channels; c++)
                {
                    data[i + c] += signal;
                }
            }
        }
    }
}

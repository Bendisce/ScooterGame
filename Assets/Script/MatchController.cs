using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using ScooterGame.Gameplay;

namespace ScooterGame
{
    /// <summary>
    /// Maç süresini ve durumunu yönetir, ilgili olayları UI'a aktarır.
    /// </summary>
    public class MatchController : MonoBehaviour
    {
        [SerializeField] private bool autoStartOnAwake = true;

        [Header("Olaylar")]
        [SerializeField] private UnityEvent<float> onTimerUpdated;
        [SerializeField] private UnityEvent onMatchStarted;
        [SerializeField] private UnityEvent onMatchEnded;

        private float _elapsed;
        private bool _running;

        /// <summary>
        /// Scene names where auto-start is allowed. Prevents gameplay from starting in menu scenes.
        /// </summary>
        private static readonly string[] GameplayScenes = { "Scootergame" };

        public float ElapsedTime => _elapsed;
        public bool IsRunning => _running;

    public event Action<float> TimerUpdated;
    public event Action MatchStarted;
    public event Action MatchEnded;

        private void Awake()
        {
            if (autoStartOnAwake && IsGameplayScene())
            {
                StartMatch();
            }
        }

        /// <summary>
        /// Returns true if the active scene is a gameplay scene where auto-start is allowed.
        /// </summary>
        private bool IsGameplayScene()
        {
            string activeScene = SceneManager.GetActiveScene().name;
            foreach (string sceneName in GameplayScenes)
            {
                if (string.Equals(activeScene, sceneName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private void Update()
        {
            if (!_running)
            {
                return;
            }

            _elapsed += Time.deltaTime;
            onTimerUpdated?.Invoke(_elapsed); // Show elapsed time instead of remaining
            TimerUpdated?.Invoke(_elapsed);
        }

        public void TriggerGameOver()
        {
            EndMatch();
        }

        public void StartMatch()
        {
            _elapsed = 0f;
            _running = true;
            
            // Güçlendirme HUD'unu başlat
            InitializePowerUpHUD();
            
            onMatchStarted?.Invoke();
            onTimerUpdated?.Invoke(_elapsed);
            MatchStarted?.Invoke();
            TimerUpdated?.Invoke(_elapsed);
        }

        public void EndMatch()
        {
            if (!_running)
            {
                return;
            }

            _running = false;
            
            // Play Game Over Sound
            PlayGameOverSound();

            onMatchEnded?.Invoke();
            onTimerUpdated?.Invoke(0f);
            MatchEnded?.Invoke();
            TimerUpdated?.Invoke(0f);
        }

        private void PlayGameOverSound()
        {
            var profile = ScooterGame.Systems.Audio.AudioContentManager.GetSelectedGameOverProfile();
            if (profile != null && profile.clip != null)
            {
                // Create a temporary audio source to play the clip
                GameObject audioObj = new GameObject("GameOverAudio");
                AudioSource source = audioObj.AddComponent<AudioSource>();
                source.clip = profile.clip;
                source.volume = 1.0f;
                source.Play();
                Destroy(audioObj, profile.clip.length + 0.1f);
            }
        }
        
        private void InitializePowerUpHUD()
        {
            // Static method handles singleton creation
            GameplayPowerUpHUD.InitializePowerUpHUD();
        }
    }
}

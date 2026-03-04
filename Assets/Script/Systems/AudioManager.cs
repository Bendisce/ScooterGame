using UnityEngine;
using System.Collections.Generic;

namespace ScooterGame.Systems
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Settings")]
        [Range(0f, 1f)] public float musicVolume = 0.5f;
        [Range(0f, 1f)] public float sfxVolume = 1.0f;

        [Header("References")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        private Dictionary<string, AudioClip> _clipCache = new Dictionary<string, AudioClip>();

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeSources();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void InitializeSources()
        {
            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.loop = true;
                musicSource.playOnAwake = false;
            }

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.loop = false;
                sfxSource.playOnAwake = false;
            }
        }

        private void Update()
        {
            if (musicSource != null) musicSource.volume = musicVolume;
            if (sfxSource != null) sfxSource.volume = sfxVolume;
        }

        public bool IsMusicPlaying => musicSource != null && musicSource.isPlaying;

        public void SetMusicLoop(bool loop)
        {
            if (musicSource != null)
            {
                musicSource.loop = loop;
            }
        }

        public void PlayMusic(string resourcePath)
        {
            AudioClip clip = LoadClip(resourcePath);
            PlayMusic(clip);
        }

        public void PlayMusic(AudioClip clip)
        {
            if (clip != null)
            {
                if (musicSource.clip == clip && musicSource.isPlaying) return;

                musicSource.clip = clip;
                musicSource.Play();
            }
        }

        public void PlaySFX(string resourcePath, float volumeScale = 1f)
        {
            AudioClip clip = LoadClip(resourcePath);
            if (clip != null)
            {
                sfxSource.PlayOneShot(clip, volumeScale);
            }
        }

        public void PlaySFX(AudioClip clip, float volumeScale = 1f)
        {
            if (clip != null)
            {
                sfxSource.PlayOneShot(clip, volumeScale);
            }
        }

        private AudioClip LoadClip(string path)
        {
            if (_clipCache.TryGetValue(path, out AudioClip cachedClip))
            {
                return cachedClip;
            }

            AudioClip clip = Resources.Load<AudioClip>(path);
            if (clip != null)
            {
                _clipCache[path] = clip;
            }
            else
            {
                Debug.LogWarning($"AudioManager: Could not load audio at path '{path}'");
            }
            return clip;
        }
    }
}

using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace ScooterGame.Systems
{
    public class MusicPlaylist : MonoBehaviour
    {
        [SerializeField] private bool playOnStart = true;
        [SerializeField] private bool shuffle = true;
        [SerializeField] private List<AudioClip> playlist = new List<AudioClip>();
        
        private int _currentIndex = -1;

        private void Start()
        {
            LoadMusicResources();
            
            if (playOnStart && playlist.Count > 0)
            {
                PlayNextTrack();
            }
        }

        private void Update()
        {
            if (playlist.Count == 0) return;
            if (AudioManager.Instance == null) return;

            // If we have multiple tracks, we manage the playlist manually.
            // If we have only 1 track, we let AudioSource loop it seamlessly.
            if (playlist.Count > 1)
            {
                if (!AudioManager.Instance.IsMusicPlaying)
                {
                    PlayNextTrack();
                }
            }
        }

        private void LoadMusicResources()
        {
            // Load all audio clips from Resources/Audio/Music
            AudioClip[] clips = Resources.LoadAll<AudioClip>("Audio/Music");
            if (clips != null && clips.Length > 0)
            {
                // Add only unique clips to avoid duplicates if assigned in inspector
                foreach (var clip in clips)
                {
                    if (!playlist.Contains(clip))
                    {
                        playlist.Add(clip);
                    }
                }
                Debug.Log($"MusicPlaylist: Loaded {clips.Length} tracks from Resources. Total: {playlist.Count}");
            }
        }

        public void PlayNextTrack()
        {
            if (playlist.Count == 0) return;

            if (playlist.Count == 1)
            {
                _currentIndex = 0;
                // For single track, enable looping on the source
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.SetMusicLoop(true);
                    AudioManager.Instance.PlayMusic(playlist[0]);
                }
                return;
            }

            // Multiple tracks: Disable loop on source, handle in Update
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetMusicLoop(false);
            }

            if (shuffle)
            {
                int newIndex = _currentIndex;
                // Try to find a different track
                for (int i = 0; i < 10; i++)
                {
                    newIndex = Random.Range(0, playlist.Count);
                    if (newIndex != _currentIndex) break;
                }
                _currentIndex = newIndex;
            }
            else
            {
                _currentIndex = (_currentIndex + 1) % playlist.Count;
            }

            AudioClip clip = playlist[_currentIndex];
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayMusic(clip);
            }
        }
    }
}

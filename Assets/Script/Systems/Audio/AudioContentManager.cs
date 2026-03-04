using UnityEngine;
using System.Linq;

namespace ScooterGame.Systems.Audio
{
    /// <summary>
    /// Manages the selection and retrieval of audio content (Engine, Announcer, Game Over).
    /// </summary>
    public static class AudioContentManager
    {
        private const string PREF_ENGINE = "Audio_EngineProfile";
        private const string PREF_ANNOUNCER = "Audio_AnnouncerProfile";
        private const string PREF_GAMEOVER = "Audio_GameOverProfile";

        private static EngineAudioProfile[] _engineProfiles;
        private static AnnouncerProfile[] _announcerProfiles;
        private static GameOverProfile[] _gameOverProfiles;

        public static void LoadAllContent()
        {
            _engineProfiles = Resources.LoadAll<EngineAudioProfile>("Audio/Profiles/Engine");
            _announcerProfiles = Resources.LoadAll<AnnouncerProfile>("Audio/Profiles/Announcer");
            _gameOverProfiles = Resources.LoadAll<GameOverProfile>("Audio/Profiles/GameOver");
        }

        // --- Engine ---
        public static EngineAudioProfile GetSelectedEngineProfile()
        {
            if (_engineProfiles == null) LoadAllContent();
            string id = PlayerPrefs.GetString(PREF_ENGINE, "default");
            return _engineProfiles?.FirstOrDefault(p => p.id == id) ?? _engineProfiles?.FirstOrDefault();
        }

        public static void SetEngineProfile(string id)
        {
            PlayerPrefs.SetString(PREF_ENGINE, id);
            PlayerPrefs.Save();
        }

        // --- Announcer ---
        public static AnnouncerProfile GetSelectedAnnouncerProfile()
        {
            if (_announcerProfiles == null) LoadAllContent();
            string id = PlayerPrefs.GetString(PREF_ANNOUNCER, "default");
            return _announcerProfiles?.FirstOrDefault(p => p.id == id) ?? _announcerProfiles?.FirstOrDefault();
        }

        public static void SetAnnouncerProfile(string id)
        {
            PlayerPrefs.SetString(PREF_ANNOUNCER, id);
            PlayerPrefs.Save();
        }

        // --- Game Over ---
        public static GameOverProfile GetSelectedGameOverProfile()
        {
            if (_gameOverProfiles == null) LoadAllContent();
            string id = PlayerPrefs.GetString(PREF_GAMEOVER, "default");
            return _gameOverProfiles?.FirstOrDefault(p => p.id == id) ?? _gameOverProfiles?.FirstOrDefault();
        }

        public static void SetGameOverProfile(string id)
        {
            PlayerPrefs.SetString(PREF_GAMEOVER, id);
            PlayerPrefs.Save();
        }

        // --- Ownership Logic ---
        public static bool IsOwned(string id, bool isDefaultUnlocked)
        {
            if (isDefaultUnlocked) return true;
            return PlayerPrefs.GetInt($"AudioOwned_{id}", 0) == 1;
        }

        public static void UnlockItem(string id)
        {
            PlayerPrefs.SetInt($"AudioOwned_{id}", 1);
            PlayerPrefs.Save();
        }
    }
}

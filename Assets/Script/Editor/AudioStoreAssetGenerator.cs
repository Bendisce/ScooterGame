using UnityEngine;
using UnityEditor;
using ScooterGame.Systems.Audio;
using System.IO;

namespace ScooterGame.Editor
{
    public class AudioStoreAssetGenerator
    {
        [MenuItem("ScooterGame/Generate Audio Store Assets")]
        public static void GenerateAssets()
        {
            EnsureDirectory("Assets/Resources/Audio/Profiles/Engine");
            EnsureDirectory("Assets/Resources/Audio/Profiles/Announcer");
            EnsureDirectory("Assets/Resources/Audio/Profiles/GameOver");

            // --- Engine ---
            CreateEngineProfile("engine_v8", "V8 Canavar", 500);
            CreateEngineProfile("engine_horse", "At Kişnemesi", 300);
            CreateEngineProfile("engine_space", "Uzay Gemisi", 750);
            CreateEngineProfile("engine_beatbox", "Beatbox", 200);
            CreateEngineProfile("engine_default", "Standart Scooter", 0, true);

            // --- Announcer ---
            CreateAnnouncerProfile("announcer_taxi", "Gergin Taksici", 1000);
            CreateAnnouncerProfile("announcer_hype", "Heyecanlı Spiker", 1000);
            CreateAnnouncerProfile("announcer_chill", "Chill Adam", 800);
            CreateAnnouncerProfile("announcer_default", "Sessiz", 0, true);

            // --- Game Over ---
            CreateGameOverProfile("gameover_violin", "Üzgün Keman", 250);
            CreateGameOverProfile("gameover_sitcom", "Sitcom Gülüşü", 300);
            CreateGameOverProfile("gameover_glitch", "Glitch", 400);
            CreateGameOverProfile("gameover_choir", "Koro", 500);
            CreateGameOverProfile("gameover_default", "Standart", 0, true);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Audio Store Assets Generated Successfully!");
        }

        private static void EnsureDirectory(string path)
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
        }

        private static void CreateEngineProfile(string id, string name, int price, bool isDefault = false)
        {
            string path = $"Assets/Resources/Audio/Profiles/Engine/{id}.asset";
            if (AssetDatabase.LoadAssetAtPath<EngineAudioProfile>(path) != null) return;

            var profile = ScriptableObject.CreateInstance<EngineAudioProfile>();
            profile.id = id;
            profile.profileName = name;
            profile.price = price;
            profile.isDefaultUnlocked = isDefault;
            
            AssetDatabase.CreateAsset(profile, path);
        }

        private static void CreateAnnouncerProfile(string id, string name, int price, bool isDefault = false)
        {
            string path = $"Assets/Resources/Audio/Profiles/Announcer/{id}.asset";
            if (AssetDatabase.LoadAssetAtPath<AnnouncerProfile>(path) != null) return;

            var profile = ScriptableObject.CreateInstance<AnnouncerProfile>();
            profile.id = id;
            profile.profileName = name;
            profile.price = price;
            profile.isDefaultUnlocked = isDefault;
            profile.nearMissClips = new System.Collections.Generic.List<AudioClip>();
            profile.crashClips = new System.Collections.Generic.List<AudioClip>();
            profile.overtakeClips = new System.Collections.Generic.List<AudioClip>();

            AssetDatabase.CreateAsset(profile, path);
        }

        private static void CreateGameOverProfile(string id, string name, int price, bool isDefault = false)
        {
            string path = $"Assets/Resources/Audio/Profiles/GameOver/{id}.asset";
            if (AssetDatabase.LoadAssetAtPath<GameOverProfile>(path) != null) return;

            var profile = ScriptableObject.CreateInstance<GameOverProfile>();
            profile.id = id;
            profile.profileName = name;
            profile.price = price;
            profile.isDefaultUnlocked = isDefault;

            AssetDatabase.CreateAsset(profile, path);
        }
    }
}

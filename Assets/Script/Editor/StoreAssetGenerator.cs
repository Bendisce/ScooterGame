using UnityEngine;
using UnityEditor;
using System.IO;
using ScooterGame.Systems.Audio;

public class StoreAssetGenerator : EditorWindow
{
    [MenuItem("ScooterGame/Generate Store Assets")]
    public static void GenerateAssets()
    {
        EnsureFolder("Assets/Resources/Audio/Profiles/Engine");
        EnsureFolder("Assets/Resources/Audio/Profiles/Announcer");
        EnsureFolder("Assets/Resources/Audio/Profiles/GameOver");

        // Engine Profiles
        CreateEngineProfile("Default Scooter", "engine_default", 0, true);
        CreateEngineProfile("V8 Monster", "engine_v8", 500, false);
        CreateEngineProfile("Horse Power", "engine_horse", 1000, false);
        CreateEngineProfile("Spaceship", "engine_space", 2000, false);

        // Announcer Profiles
        CreateAnnouncerProfile("Default", "announcer_default", 0, true);
        CreateAnnouncerProfile("Angry Taxi Driver", "announcer_taxi", 750, false);
        CreateAnnouncerProfile("Hype Man", "announcer_hype", 750, false);
        CreateAnnouncerProfile("Chill Guy", "announcer_chill", 750, false);

        // Game Over Profiles
        CreateGameOverProfile("Silence", "gameover_default", 0, true);
        CreateGameOverProfile("Sad Violin", "gameover_violin", 250, false);
        CreateGameOverProfile("Sitcom Laugh", "gameover_laugh", 250, false);
        CreateGameOverProfile("Glitch", "gameover_glitch", 500, false);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Store Assets Generated!");
    }

    private static void EnsureFolder(string path)
    {
        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
        }
    }

    private static void CreateEngineProfile(string name, string id, int price, bool isDefault)
    {
        string path = $"Assets/Resources/Audio/Profiles/Engine/{id}.asset";
        if (File.Exists(path)) return;

        var profile = ScriptableObject.CreateInstance<EngineAudioProfile>();
        profile.profileName = name;
        profile.id = id;
        profile.price = price;
        profile.isDefaultUnlocked = isDefault;
        
        AssetDatabase.CreateAsset(profile, path);
    }

    private static void CreateAnnouncerProfile(string name, string id, int price, bool isDefault)
    {
        string path = $"Assets/Resources/Audio/Profiles/Announcer/{id}.asset";
        
        // Delete existing broken asset
        if (File.Exists(path))
        {
            AssetDatabase.DeleteAsset(path);
        }

        var profile = ScriptableObject.CreateInstance<AnnouncerProfile>();
        profile.profileName = name;
        profile.id = id;
        profile.price = price;
        profile.isDefaultUnlocked = isDefault;

        AssetDatabase.CreateAsset(profile, path);
    }

    private static void CreateGameOverProfile(string name, string id, int price, bool isDefault)
    {
        string path = $"Assets/Resources/Audio/Profiles/GameOver/{id}.asset";
        
        // Delete existing broken asset
        if (File.Exists(path))
        {
            AssetDatabase.DeleteAsset(path);
        }

        var profile = ScriptableObject.CreateInstance<GameOverProfile>();
        profile.profileName = name;
        profile.id = id;
        profile.price = price;
        profile.isDefaultUnlocked = isDefault;

        AssetDatabase.CreateAsset(profile, path);
    }
}

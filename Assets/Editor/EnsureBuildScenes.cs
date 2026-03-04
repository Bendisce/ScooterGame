#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class EnsureBuildScenes
{
    static EnsureBuildScenes()
    {
        Ensure("Assets/OnlineLobby.unity");
        Ensure("Assets/Scenes/UI_MainMenu.unity");
        Ensure("Assets/Scenes/Scootergame.unity");
    }

    private static void Ensure(string scenePath)
    {
        if (!System.IO.File.Exists(scenePath)) return;
        var scenes = EditorBuildSettings.scenes;
        foreach (var s in scenes)
        {
            if (s.path == scenePath) return;
        }
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes);
        list.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
        Debug.Log($"EnsureBuildScenes: Added to Build Settings -> {scenePath}");
    }
}
#endif

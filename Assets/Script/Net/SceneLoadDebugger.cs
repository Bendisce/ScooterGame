using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoadDebugger : MonoBehaviour
{
    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Debug.Log($"[SceneLoadDebugger] Scene LOADED: {scene.name}, mode: {mode}");
    }

    private void OnSceneUnloaded(Scene scene)
    {
        Debug.Log($"[SceneLoadDebugger] Scene UNLOADED: {scene.name}");
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
    }
}

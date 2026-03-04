using UnityEngine;

namespace ScooterGame.Systems.Audio
{
    /// <summary>
    /// Defines a specific engine sound profile (e.g., V8, Horse, Spaceship).
    /// </summary>
    [CreateAssetMenu(fileName = "NewEngineProfile", menuName = "ScooterGame/Audio/Engine Profile")]
    public class EngineAudioProfile : ScriptableObject
    {
        public string profileName;
        public string id; // Unique ID for saving
        public int price = 0;
        public bool isDefaultUnlocked = false;
        public AudioClip engineLoopClip;
        public float minPitch = 0.8f;
        public float maxPitch = 2.0f;
        [Tooltip("If true, uses procedural generation instead of clip (not fully implemented yet)")]
        public bool useProcedural = false;
    }
}

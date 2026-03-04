using UnityEngine;
using System.Collections.Generic;

namespace ScooterGame.Systems.Audio
{
    /// <summary>
    /// Defines a personality for the announcer (e.g., Taxi Driver, Hype Man).
    /// </summary>
    [CreateAssetMenu(fileName = "NewAnnouncerProfile", menuName = "ScooterGame/Audio/Announcer Profile")]
    public class AnnouncerProfile : ScriptableObject
    {
        public string profileName;
        public string id;
        public int price = 0;
        public bool isDefaultUnlocked = false;
        
        [Header("Events")]
        public List<AudioClip> nearMissClips;
        public List<AudioClip> crashClips; // "Ehliyetini kasaptan mı aldın?"
        public List<AudioClip> overtakeClips;
        public List<AudioClip> highScoreClips;
    }
}

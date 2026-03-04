using UnityEngine;

namespace ScooterGame.Systems.Audio
{
    /// <summary>
    /// Defines a short melody/sound for the Game Over screen.
    /// </summary>
    [CreateAssetMenu(fileName = "NewGameOverProfile", menuName = "ScooterGame/Audio/Game Over Profile")]
    public class GameOverProfile : ScriptableObject
    {
        public string profileName;
        public string id;
        public int price = 0;
        public bool isDefaultUnlocked = false;
        public AudioClip clip;
    }
}

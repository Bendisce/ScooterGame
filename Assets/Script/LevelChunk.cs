using UnityEngine;

namespace ScooterGame
{
    /// <summary>
    /// Sonsuz yol sistemi için parçaların boyunu tanımlar.
    /// </summary>
    public class LevelChunk : MonoBehaviour
    {
        [SerializeField] private float length = 50f;

        public float Length => length;
    }
}

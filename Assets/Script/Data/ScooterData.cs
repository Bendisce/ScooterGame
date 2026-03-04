using UnityEngine;

namespace ScooterGame.Data
{
    [CreateAssetMenu(fileName = "NewScooter", menuName = "ScooterGame/Scooter Data")]
    public class ScooterData : ScriptableObject
    {
        public string scooterName;
        public string scooterID; // Unique ID for saving
        public GameObject scooterPrefab; // The model to show in garage and spawn in game
        public int basePrice; // Cost to unlock

        [Header("Base Stats")]
        public float baseSpeed = 18f;
        public float baseAcceleration = 8f;
        public float baseHandling = 6f;
        public float baseNitro = 5f;

        [Header("Upgrade Config")]
        public int maxLevel = 5;
        public int upgradeCostPerLevel = 100;
        public float speedPerLevel = 1.5f;
        public float accelPerLevel = 1f;
        public float handlingPerLevel = 0.5f;
        public float nitroPerLevel = 1f;

        [Header("Hız İllüzyonu / Speed Illusion")]
        [Tooltip("Bu aracın temel FOV değeri. Düşük = sakin, yüksek = hızlı hissi.")]
        public float fovBase = 60f;

        [Tooltip("Hıza bağlı maksimum FOV artışı. Yüksek = hız hissi abartılır.")]
        public float fovSpeedBoost = 8f;

        [Tooltip("Maksimum FOV boost'a ulaşılacak hız referansı.")]
        public float fovMaxSpeedRef = 35f;

        [Tooltip("Kamera mesafesi çarpanı. >1 = daha uzak (daha geniş görüş), <1 = daha yakın.")]
        [Range(0.8f, 1.4f)]
        public float cameraDistanceMultiplier = 1f;

        [Tooltip("Speed lines particle yoğunluk çarpanı. Yüksek = daha yoğun çizgiler.")]
        [Range(0.3f, 2.5f)]
        public float speedLinesIntensity = 1f;
    }
}

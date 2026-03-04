using System;
using UnityEngine;

namespace ScooterGame
{
    /// <summary>
    /// Trafik aracının dünya akışı içerisindeki göreceli hızını yönetir.
    /// </summary>
    public class TrafficVehicle : MonoBehaviour
    {
        [SerializeField] private TrafficDirection direction = TrafficDirection.WithPlayer;
        [SerializeField] private float relativeSpeed = 5f;
        [SerializeField] private float despawnZ = -80f;
        [SerializeField] private bool randomizeSpeedOnSpawn = true;
        [SerializeField] private Vector2 relativeSpeedRange = new Vector2(4f, 8f);
        
        [Header("Oransal Hız Ayarları")]
        [Tooltip("Aktifken relativeSpeed sabit değil, oyuncu hızının yüzdesi olarak hesaplanır")]
        [SerializeField] private bool useProportionalSpeed = true;
        [Tooltip("Oyuncu hızına göre göreceli hız oranı aralığı (0.3 = oyuncu hızının %30'u)")]
        [SerializeField] private Vector2 proportionalSpeedRange = new Vector2(0.3f, 0.6f);

        public TrafficDirection Direction => direction;
        public float RelativeSpeed => relativeSpeed;

        private float _baseSpeed;

        private void Awake()
        {
            CacheBaseSpeed();
            
            // NearMissZone için Traffic tag'ı ayarla
            gameObject.tag = "Traffic";
            
            // Collider yoksa ekle (trigger olarak)
            if (GetComponent<Collider>() == null)
            {
                BoxCollider col = gameObject.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(2f, 2f, 5f); // Araba boyutu
            }
        }

        private void OnValidate()
        {
            CacheBaseSpeed();
            if (relativeSpeedRange.y < relativeSpeedRange.x)
            {
                relativeSpeedRange.y = relativeSpeedRange.x;
            }
        }

        public void Tick(float scrollSpeed, float deltaTime)
        {
            float effectiveRelativeSpeed = relativeSpeed;
            
            // Oransal hız: relativeSpeed'i oyuncu hızına göre ölçekle
            if (useProportionalSpeed && scrollSpeed > 0f)
            {
                effectiveRelativeSpeed = relativeSpeed * scrollSpeed / 20f; // 20 referans hız
                // Minimum yaklaşma hızı garantisi - oyuncu çok yavaş olsa bile trafik akar
                float minApproachSpeed = scrollSpeed * 0.3f;
                if (direction == TrafficDirection.WithPlayer)
                {
                    effectiveRelativeSpeed = Mathf.Max(effectiveRelativeSpeed, minApproachSpeed);
                }
            }
            
            float directionMultiplier = direction == TrafficDirection.WithPlayer ? -1f : 1f;
            float speed = scrollSpeed + directionMultiplier * effectiveRelativeSpeed;
            transform.position += Vector3.back * speed * deltaTime;
        }

        public bool ShouldDespawn()
        {
            return transform.position.z <= despawnZ;
        }

    public void PrepareForSpawn(System.Random random)
        {
            if (!randomizeSpeedOnSpawn)
            {
                relativeSpeed = Mathf.Max(0f, _baseSpeed);
                return;
            }

            // Oransal modda proportionalSpeedRange kullan, 20 referans hıza çevir
            Vector2 range = useProportionalSpeed 
                ? new Vector2(proportionalSpeedRange.x * 20f, proportionalSpeedRange.y * 20f)
                : relativeSpeedRange;

            float min = Mathf.Max(0f, range.x);
            float max = Mathf.Max(min, range.y);
            if (Mathf.Approximately(min, max))
            {
                relativeSpeed = Mathf.Max(0f, min);
                return;
            }

            double t = random?.NextDouble() ?? UnityEngine.Random.value;
            float sampled = Mathf.Lerp(min, max, (float)t);
            relativeSpeed = Mathf.Max(0f, sampled);
        }

        private void CacheBaseSpeed()
        {
            if (_baseSpeed <= 0f)
            {
                _baseSpeed = Mathf.Max(0f, relativeSpeed);
            }
        }
    }

    public enum TrafficDirection
    {
        WithPlayer,
        AgainstPlayer
    }
}

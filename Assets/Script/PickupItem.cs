using UnityEngine;

namespace ScooterGame
{
    /// <summary>
    /// Ortak animasyon ve mıknatıs davranışını yöneten temel pickup sınıfı.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public abstract class PickupItem : MonoBehaviour
    {
        [SerializeField] protected Transform visualRoot;
        [SerializeField] protected float rotateSpeed = 90f;
        [SerializeField] protected float bobAmplitude = 0.25f;
        [SerializeField] protected float bobFrequency = 1.6f;
        [SerializeField] protected float magnetPullSpeed = 14f;
        [SerializeField] protected float magnetSnapDistance = 1.25f;
        [SerializeField] protected float verticalOffset = 1f;
        [SerializeField] protected float despawnZ = -20f;
        [SerializeField] protected bool scrollWithWorld = true;

        protected PowerupManager powerupManager;
        protected ScooterController scooter;
        protected LevelManager levelManager;

        private Vector3 _visualStartLocalPosition;
        private float _animationOffset;
        private bool _collected;

        protected virtual void Awake()
        {
            CacheDependencies();
            PrepareVisualRoot();
            CacheAnimationState();
            EnsureTriggerCollider();
        }

        protected virtual void OnEnable()
        {
            CacheDependencies();
            PrepareVisualRoot();
            CacheAnimationState();
            _collected = false;
        }

        public void CacheDependencies()
        {
            powerupManager ??= FindFirstObjectByType<PowerupManager>();
            scooter ??= FindFirstObjectByType<ScooterController>();
            levelManager ??= FindFirstObjectByType<LevelManager>();
        }

        public void SetScooter(ScooterController s)
        {
            this.scooter = s;
        }

        private void PrepareVisualRoot()
        {
            if (visualRoot == null)
            {
                visualRoot = transform;
            }
        }

        private void CacheAnimationState()
        {
            if (visualRoot != null)
            {
                _visualStartLocalPosition = visualRoot.localPosition;
            }

            _animationOffset = Random.value * Mathf.PI * 2f;
        }

        private void EnsureTriggerCollider()
        {
            Collider collider = GetComponent<Collider>();
            if (collider != null)
            {
                collider.isTrigger = true;
            }
            
            // OnTriggerEnter çalışması için Rigidbody gerekli
            // Eğer yoksa kinematic olarak ekle
            if (GetComponent<Rigidbody>() == null)
            {
                var rb = gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
            }
        }

        protected virtual void Update()
        {
            if (_collected)
            {
                return;
            }

            // Ensure we have dependencies if they were missed in Awake/OnEnable
            if (scooter == null) CacheDependencies();

            AnimateVisual();
            ScrollWithWorld();
            HandleMagnetPull();
            CheckCollisionWithScooter(); // Manuel çarpışma kontrolü
            DespawnIfBehindPlayer();
        }
        
        /// <summary>
        /// OnTriggerEnter bazen çalışmadığı için manuel mesafe kontrolü
        /// </summary>
        private void CheckCollisionWithScooter()
        {
            if (_collected) return;
            
            // Scooter yoksa tekrar ara
            if (scooter == null)
            {
                scooter = FindFirstObjectByType<ScooterController>();
                if (scooter == null) return;
            }
            
            Vector3 scooterPos = scooter.transform.position;
            Vector3 pickupPos = transform.position;
            
            // 3D mesafe kontrolü (Y dahil)
            float distance = Vector3.Distance(scooterPos, pickupPos);
            
            // Toplama mesafesi - scooter ve pickup'ın boyutlarına göre ayarla
            float collisionRadius = 2.5f;
            
            if (distance <= collisionRadius)
            {
                Collect(scooter);
            }
        }

        private void AnimateVisual()
        {
            if (visualRoot == null)
            {
                return;
            }

            visualRoot.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);

            float bob = Mathf.Sin((Time.time + _animationOffset) * bobFrequency) * bobAmplitude;
            Vector3 localPos = _visualStartLocalPosition;
            localPos.y += bob;
            visualRoot.localPosition = localPos;
        }

        private void ScrollWithWorld()
        {
            if (!scrollWithWorld)
            {
                return;
            }

            // LevelManager ile aynı hızda hareket et
            if (levelManager != null)
            {
                float scroll = levelManager.ScrollSpeed * Time.deltaTime;
                Vector3 pos = transform.position;
                pos.z -= scroll;
                transform.position = pos;
                return;
            }
            
            // Fallback: ScooterController kullan
            if (scooter == null)
            {
                scooter = FindFirstObjectByType<ScooterController>();
                if (scooter == null) return;
            }

            float speed = scooter.ForwardSpeed;
            
            // Debug log to diagnose movement issues
            // Debug.Log($"PickupItem: {name} Speed={speed} Pos={transform.position} Delta={Vector3.back * speed * Time.deltaTime}");

            if (Mathf.Approximately(speed, 0f))
            {
                return;
            }

            transform.position += Vector3.back * speed * Time.deltaTime;
        }

        private void HandleMagnetPull()
        {
            if (powerupManager == null || scooter == null || !powerupManager.IsMagnetActive)
            {
                return;
            }

            float activePullSpeed = powerupManager.MagnetPullSpeed > 0f
                ? powerupManager.MagnetPullSpeed
                : magnetPullSpeed;

            float activeSnapDistance = powerupManager.MagnetSnapDistance > 0f
                ? powerupManager.MagnetSnapDistance
                : magnetSnapDistance;

            Vector3 target = scooter.transform.position + Vector3.up * verticalOffset;
            transform.position = Vector3.MoveTowards(transform.position, target, activePullSpeed * Time.deltaTime);

            if (Vector3.Distance(transform.position, target) <= activeSnapDistance)
            {
                Collect(scooter);
            }
        }

        private void DespawnIfBehindPlayer()
        {
            if (transform.position.z > despawnZ)
            {
                return;
            }

            Destroy(gameObject);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected || other == null)
            {
                return;
            }

            ScooterController hitScooter = other.GetComponentInParent<ScooterController>();
            if (hitScooter == null)
            {
                return;
            }

            if (scooter != null && hitScooter != scooter)
            {
                return;
            }

            Collect(hitScooter);
        }

        protected void Collect(ScooterController collector)
        {
            if (_collected)
            {
                return;
            }

            _collected = true;
            OnCollected(collector);
            Destroy(gameObject);
        }

        protected abstract void OnCollected(ScooterController collector);
    }
}

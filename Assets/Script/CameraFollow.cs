using UnityEngine;

namespace ScooterGame
{
    /// <summary>
    /// Scooter'ı alçak ve yakın bir açıdan takip eden, hız ve wheelie anlarına tepki veren kamera kontrolcüsü.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [Header("Bağımlılıklar")]
        [SerializeField] private Transform target;
        [SerializeField] private ScooterController scooter;

        [Header("Konumlandırma")]
        [SerializeField] private Vector3 followOffset = new Vector3(0f, 1.6f, -4.5f);
        [SerializeField] private Vector3 wheelieOffset = new Vector3(0f, -0.6f, 0.8f);
        [SerializeField] private float positionSmoothTime = 0.12f;
        [SerializeField] private float offsetSmoothTime = 0.25f;
        [SerializeField] private float lookHeight = 1.2f;

        [Header("Dönüş")]
        [SerializeField] private float rotationLerpTime = 0.15f;

        [Header("Görüş Açısı (varsayılan – araç profili ile override edilir)")]
        [SerializeField] private float baseFov = 60f;
        [SerializeField] private float speedFovBoost = 8f;
        [SerializeField] private float speedForMaxBoost = 35f;
        [SerializeField] private float wheelieFovBoost = 2.5f;
        [SerializeField] private float fovSmoothTime = 0.2f;

        [Header("Sarsıntı")]
        [SerializeField] private float shakeDuration = 0.35f;
        [SerializeField] private float shakeMagnitude = 0.25f;
        [SerializeField] private float shakeFrequency = 24f;

        private Camera _camera;
        private Vector3 _positionVelocity;
        private Vector3 _offsetVelocity;
        private Vector3 _currentOffset;
        private float _fovVelocity;
        private bool _wheelieActive;
        private float _shakeTimer;
        private float _shakeStrength;
        private bool _wheelieSubscribed;
        private Vector3 _baseFollowOffset;
        private float _cameraDistanceMultiplier = 1f;

        public void SetTarget(Transform newTarget, ScooterController newScooter)
        {
            target = newTarget;
            scooter = newScooter;

            // Re-subscribe to events if needed
            if (_wheelieSubscribed && scooter != null)
            {
                scooter.WheelieStateChanged -= HandleWheelieStateChanged;
                _wheelieSubscribed = false;
            }

            if (scooter != null)
            {
                scooter.WheelieStateChanged += HandleWheelieStateChanged;
                _wheelieSubscribed = true;
            }
        }

        /// <summary>
        /// Araç bazlı FOV ve kamera mesafesi profilini uygular.
        /// ScooterData'daki hız illüzyonu parametrelerinden çağrılır.
        /// </summary>
        public void ApplyVehicleProfile(float vehicleFovBase, float vehicleFovSpeedBoost,
            float vehicleFovMaxSpeedRef, float vehicleCameraDistanceMul)
        {
            baseFov = vehicleFovBase;
            speedFovBoost = vehicleFovSpeedBoost;
            speedForMaxBoost = vehicleFovMaxSpeedRef;
            _cameraDistanceMultiplier = vehicleCameraDistanceMul;

            // Kamera mesafesini çarpana göre ayarla (Z ekseninde geri çek/yaklaştır)
            followOffset = new Vector3(
                _baseFollowOffset.x,
                _baseFollowOffset.y,
                _baseFollowOffset.z * _cameraDistanceMultiplier
            );
            _currentOffset = followOffset;
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _baseFollowOffset = followOffset;
            _currentOffset = followOffset;

            // Kameranın skybox göstermesini sağla
            _camera.clearFlags = CameraClearFlags.Skybox;
        }

        private void OnEnable()
        {
            EnsureTargets();
            SubscribeWheelieIfNeeded();
        }

        private void OnDisable()
        {
            if (scooter != null && _wheelieSubscribed)
            {
                scooter.WheelieStateChanged -= HandleWheelieStateChanged;
            }

            _wheelieSubscribed = false;
        }

        private void Update()
        {
            EnsureTargets();
            SubscribeWheelieIfNeeded();

            if (target == null)
            {
                return;
            }

            UpdateWheelieOffset();
            UpdatePosition();
            UpdateRotation();
            UpdateFov();
            UpdateShake(Time.deltaTime);
        }

        private void EnsureTargets()
        {
            if (scooter == null)
            {
                if (_wheelieSubscribed)
                {
                    _wheelieSubscribed = false;
                }

                scooter = FindFirstObjectByType<ScooterController>();
            }

            if (scooter != null)
            {
                target = scooter.transform;
            }
        }

        private void SubscribeWheelieIfNeeded()
        {
            if (scooter == null || _wheelieSubscribed)
            {
                return;
            }

            scooter.WheelieStateChanged += HandleWheelieStateChanged;
            _wheelieSubscribed = true;
        }

        private void HandleWheelieStateChanged(bool isActive)
        {
            _wheelieActive = isActive;
        }

        private void UpdateWheelieOffset()
        {
            Vector3 targetOffset = followOffset + (_wheelieActive ? wheelieOffset : Vector3.zero);
            _currentOffset = Vector3.SmoothDamp(_currentOffset, targetOffset, ref _offsetVelocity, Mathf.Max(0.01f, offsetSmoothTime));
        }

        private void UpdatePosition()
        {
            Quaternion planarRotation = GetPlanarRotation();
            Vector3 desiredPosition = target.position + planarRotation * _currentOffset;
            Vector3 smoothed = Vector3.SmoothDamp(transform.position, desiredPosition, ref _positionVelocity, Mathf.Max(0.01f, positionSmoothTime));
            transform.position = smoothed + GetShakeOffset();
        }

        private void UpdateRotation()
        {
            Vector3 lookTarget = target.position + Vector3.up * lookHeight;
            Vector3 direction = (lookTarget - transform.position).normalized;
            if (direction.sqrMagnitude < 0.0001f)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            float lerp = rotationLerpTime > 0f ? 1f - Mathf.Exp(-Time.deltaTime / rotationLerpTime) : 1f;
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, lerp);
        }

        private void UpdateFov()
        {
            if (_camera == null)
            {
                return;
            }

            float speed = scooter != null ? scooter.ForwardSpeed : 0f;
            float speedRatio = speedForMaxBoost > 0f ? Mathf.Clamp01(speed / speedForMaxBoost) : 0f;
            float targetFov = baseFov + speedRatio * speedFovBoost + (_wheelieActive ? wheelieFovBoost : 0f);
            float smoothTime = Mathf.Max(0.01f, fovSmoothTime);
            float newFov = Mathf.SmoothDamp(_camera.fieldOfView, targetFov, ref _fovVelocity, smoothTime);
            _camera.fieldOfView = newFov;
        }

        private Quaternion GetPlanarRotation()
        {
            Vector3 forward = target.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
            {
                forward = Vector3.forward;
            }

            return Quaternion.LookRotation(forward.normalized, Vector3.up);
        }

        private void UpdateShake(float deltaTime)
        {
            if (_shakeTimer <= 0f)
            {
                return;
            }

            _shakeTimer = Mathf.Max(0f, _shakeTimer - deltaTime);
        }

        private Vector3 GetShakeOffset()
        {
            if (_shakeTimer <= 0f)
            {
                return Vector3.zero;
            }

            float normalized = _shakeTimer / shakeDuration;
            float strength = _shakeStrength * normalized;
            float time = Time.time * shakeFrequency;
            float offsetX = (Mathf.PerlinNoise(time, 0.37f) - 0.5f) * 2f;
            float offsetY = (Mathf.PerlinNoise(0.13f, time) - 0.5f) * 2f;
            float offsetZ = (Mathf.PerlinNoise(time * 0.7f, time * 1.9f) - 0.5f) * 2f;
            return new Vector3(offsetX, offsetY * 0.7f, offsetZ) * strength;
        }

        public void TriggerCrashShake(float intensity = 1f)
        {
            intensity = Mathf.Clamp(intensity, 0.1f, 4f);
            _shakeTimer = shakeDuration * intensity;
            _shakeStrength = shakeMagnitude * intensity;
        }



#if UNITY_EDITOR
        private void OnValidate()
        {
            if (!Application.isPlaying)
            {
                _currentOffset = followOffset;
            }
        }
#endif
    }
}

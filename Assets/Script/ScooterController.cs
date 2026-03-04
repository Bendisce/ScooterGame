using System;
using UnityEngine;

namespace ScooterGame
{
    /// <summary>
    /// Oyuncunun scooterını otomatik ileri hareket ile birlikte yatay eksende kontrol eder.
    /// Dokunmatik UI veya klavye girişleri için SetSteerInput/SetWheelieState metodları kullanılabilir.
    /// </summary>
    public class ScooterController : MonoBehaviour
    {
        [Header("Hareket")]
        [SerializeField] private float forwardSpeed = 20f;
        [SerializeField] private float acceleration = 5f; // New acceleration stat
        [SerializeField] private float horizontalSpeed = 8f;
        [SerializeField] private float horizontalClamp = 4.5f;

        [Header("Tek Teker")]
        [SerializeField, Range(0.1f, 1f)] private float wheelieTurnSlowdown = 0.5f;
        [SerializeField] private float wheelieTiltAngle = 12f;
        [SerializeField] private float wheelieTiltSpeed = 8f;
    [SerializeField] private bool invertWheeliePitch = true; // Ön tekerin kalkması için X ekseni dönüşünü tersle

        [Header("Direksiyon Pozu")]
        [SerializeField] private float steerYawAngle = 18f;
        [SerializeField] private float steerLeanAngle = 9f;
        [SerializeField] private float steerVisualLerpSpeed = 8f;
    [SerializeField] private float steerAutoReturnSpeed = 12f;
    [SerializeField] private Transform bodyPivot;
    [SerializeField] private Transform steeringPivot;

        [Header("Giriş Ayarları")]
        [SerializeField] private bool allowKeyboardInput = true;

        [Header("Çarpışma Cezası")]
        [SerializeField] private float crashStunDuration = 3f;

        // New flags to separate Input from Physics
        public bool IsInputDisabled { get; set; }
        public bool IsPhysicsDisabled { get; set; }

        private float _steerInput;
        private bool _wheelieButtonHeld;
        private bool _isWheelie;
    private float _appliedSteer;
    private float _currentVisualSteer;
        private float _currentTilt;
        private float _currentSteerYaw;
        private float _currentSteerLean;
        private float _stunTimer;
        private float _currentForwardSpeed; // Actual speed for acceleration logic
        private Quaternion _baseRotation;
    private Quaternion _bodyBaseRotation;
    private Quaternion _steeringBaseRotation;

        public float ForwardSpeed => _currentForwardSpeed;
        public float TargetForwardSpeed => forwardSpeed;
        public float AppliedSteer => _appliedSteer;
        public bool IsWheelie => _isWheelie;
        public bool IsStunned => _stunTimer > 0f;
        public float CrashStunDuration => crashStunDuration;
        public float DistanceTraveled { get; private set; } // Total distance run
        public event Action<bool> WheelieStateChanged;

        /// <summary>
        /// Nitro stat'ı: Nitro süresini ve boost hızını belirler.
        /// </summary>
        public float NitroStat { get; private set; } = 5f;
        
        /// <summary>
        /// Hız çarpanı (Nitro gibi sistemler tarafından kullanılır).
        /// 1.0 = normal hız, >1.0 = boost
        /// </summary>
        public float SpeedMultiplier { get; set; } = 1f;
        
        public void ConfigureStats(float speed, float accel, float handling, float nitro)
        {
            this.forwardSpeed = speed;
            this.acceleration = accel;
            this.horizontalSpeed = handling;
            
            // Nitro stat'ını kaydet - NitroSystem tarafından kullanılacak
            this.NitroStat = nitro;
            
            Debug.Log($"ScooterController Configured: Speed={speed}, Accel={accel}, Handling={handling}, Nitro={nitro}");
        }

        public void SetSteerInput(float value)
        {
            _steerInput = Mathf.Clamp(value, -1f, 1f);
        }

        public void SetWheelieState(bool isHeld)
        {
            _wheelieButtonHeld = isHeld;
        }

        private void Update()
        {
            if (_stunTimer > 0f)
            {
                _stunTimer = Mathf.Max(0f, _stunTimer - Time.deltaTime);
                _currentForwardSpeed = 0f; // Instant stop on stun
            }
            else
            {
                // Accelerate towards target speed (with multiplier from nitro etc.)
                float effectiveTargetSpeed = forwardSpeed * SpeedMultiplier;
                _currentForwardSpeed = Mathf.MoveTowards(_currentForwardSpeed, effectiveTargetSpeed, acceleration * Time.deltaTime);
            }

            UpdateWheelieState();
            UpdateHorizontalMovement();
            ApplyVisualPose();
            
            // Update Distance
            if (!IsPhysicsDisabled)
            {
                DistanceTraveled += ForwardSpeed * Time.deltaTime;
            }
        }

        private void UpdateWheelieState()
        {
            bool targetState = IsStunned ? false : _wheelieButtonHeld;

#if ENABLE_LEGACY_INPUT_MANAGER
            if (!IsStunned && allowKeyboardInput && !IsInputDisabled)
            {
                targetState |= Input.GetButton("Jump");
            }
#endif

            if (_isWheelie == targetState)
            {
                return;
            }

            _isWheelie = targetState;
            WheelieStateChanged?.Invoke(_isWheelie);
        }

        private void UpdateHorizontalMovement()
        {
            float steer = IsStunned ? 0f : _steerInput;

#if ENABLE_LEGACY_INPUT_MANAGER
            if (!IsStunned && allowKeyboardInput && !IsInputDisabled)
            {
                float keyboard = Input.GetAxisRaw("Horizontal");
                if (Mathf.Abs(keyboard) > Mathf.Abs(steer))
                {
                    steer = keyboard;
                }
            }
#endif

            float speedModifier = _isWheelie ? wheelieTurnSlowdown : 1f;
            float deltaX = steer * horizontalSpeed * speedModifier * Time.deltaTime;

            if (!IsPhysicsDisabled)
            {
                Vector3 position = transform.localPosition;
                position.x = Mathf.Clamp(position.x + deltaX, -horizontalClamp, horizontalClamp);
                transform.localPosition = position;
            }

            _appliedSteer = steer;
        }

        private void ApplyVisualPose()
        {
            float targetTilt = _isWheelie ? (invertWheeliePitch ? -Mathf.Abs(wheelieTiltAngle) : Mathf.Abs(wheelieTiltAngle)) : 0f;
            _currentTilt = Mathf.Lerp(_currentTilt, targetTilt, wheelieTiltSpeed * Time.deltaTime);

            float targetSteer = IsStunned ? 0f : _appliedSteer;
            float autoReturn = steerAutoReturnSpeed * Time.deltaTime;
            _currentVisualSteer = Mathf.MoveTowards(_currentVisualSteer, targetSteer, autoReturn);

            float targetYaw = _currentVisualSteer * steerYawAngle;
            float targetLean = -_currentVisualSteer * steerLeanAngle; // Ters yön - sola giderken sola eğil

            float lerpFactor = Mathf.Clamp01(steerVisualLerpSpeed * Time.deltaTime);
            _currentSteerYaw = Mathf.Lerp(_currentSteerYaw, targetYaw, lerpFactor);
            _currentSteerLean = Mathf.Lerp(_currentSteerLean, targetLean, lerpFactor);

            Quaternion bodyRotation = Quaternion.Euler(_currentTilt, 0f, _currentSteerLean);
            Quaternion steeringRotation = Quaternion.Euler(0f, _currentSteerYaw, 0f);

            if (bodyPivot != null)
            {
                bodyPivot.localRotation = _bodyBaseRotation * bodyRotation;
                transform.localRotation = _baseRotation;
            }
            else
            {
                transform.localRotation = _baseRotation * (bodyRotation * steeringRotation);
            }

            if (steeringPivot != null)
            {
                steeringPivot.localRotation = _steeringBaseRotation * steeringRotation;
            }
            else if (bodyPivot == null)
            {
                // Steering already applied through root rotation above.
            }
        }

        public void ApplyCrashPenalty(float duration = -1f)
        {
            float target = duration > 0f ? duration : crashStunDuration;
            if (target <= 0f)
            {
                return;
            }

            _stunTimer = Mathf.Max(_stunTimer, target);
            _steerInput = 0f;
            _appliedSteer = 0f;
            _currentVisualSteer = 0f;
            SetWheelieState(false);
        }

        private void Awake()
        {
            _baseRotation = transform.localRotation;
            if (bodyPivot == null)
            {
                bodyPivot = transform.Find("main.001");
            }

            if (steeringPivot == null && bodyPivot != null)
            {
                steeringPivot = bodyPivot.Find("steering.001");
            }

            if (bodyPivot != null)
            {
                _bodyBaseRotation = bodyPivot.localRotation;
            }
            else
            {
                _bodyBaseRotation = Quaternion.identity;
            }

            if (steeringPivot != null)
            {
                _steeringBaseRotation = steeringPivot.localRotation;
            }
            else
            {
                _steeringBaseRotation = Quaternion.identity;
            }
        }
        
        private void Start()
        {
            // Motor mesh'lerine Curved World shader uygula
            ApplyCurvedWorldShaderToScooter();
            
            // Curved World görsel eğilme efekti ekle
            SetupCurvedWorldVisualTilt();
            
            // Tekerlek dönüşü ekle
            SetupWheelRotator();
            
            // NearMissZone ekle (makas tespiti için)
            SetupNearMissZones();
        }
        
        /// <summary>
        /// Makas tespiti için NearMissZone collider'ları ekler
        /// </summary>
        private void SetupNearMissZones()
        {
            // Zaten varsa ekleme
            if (GetComponentInChildren<NearMissZone>() != null)
            {
                return;
            }
            
            // Sol taraf için NearMissZone (daha dar mesafe - 0.8f)
            GameObject leftZone = new GameObject("NearMissZone_Left");
            leftZone.transform.SetParent(transform);
            leftZone.transform.localPosition = new Vector3(-1.0f, 0.5f, 0f); // Daha yakın
            leftZone.transform.localRotation = Quaternion.identity;
            
            BoxCollider leftCol = leftZone.AddComponent<BoxCollider>();
            leftCol.isTrigger = true;
            leftCol.size = new Vector3(0.5f, 1.5f, 2f); // Daha dar
            leftZone.AddComponent<NearMissZone>();
            
            // Sağ taraf için NearMissZone (daha dar mesafe - 0.8f)
            GameObject rightZone = new GameObject("NearMissZone_Right");
            rightZone.transform.SetParent(transform);
            rightZone.transform.localPosition = new Vector3(1.0f, 0.5f, 0f); // Daha yakın
            rightZone.transform.localRotation = Quaternion.identity;
            
            BoxCollider rightCol = rightZone.AddComponent<BoxCollider>();
            rightCol.isTrigger = true;
            rightCol.size = new Vector3(0.5f, 1.5f, 2f); // Daha dar
            rightZone.AddComponent<NearMissZone>();
            
            Debug.Log("[ScooterController] NearMissZone'lar eklendi (makas tespiti için)");
        }
        
        /// <summary>
        /// Curved World görsel eğilme component'ini ekler
        /// </summary>
        private void SetupCurvedWorldVisualTilt()
        {
            var tilt = GetComponent<ScooterGame.Systems.CurvedWorldVisualTilt>();
            if (tilt == null)
            {
                tilt = gameObject.AddComponent<ScooterGame.Systems.CurvedWorldVisualTilt>();
            }
        }
        
        /// <summary>
        /// Tekerlek dönüş component'ini ekler
        /// </summary>
        private void SetupWheelRotator()
        {
            var rotator = GetComponent<ScooterGame.Systems.WheelRotator>();
            if (rotator == null)
            {
                rotator = gameObject.AddComponent<ScooterGame.Systems.WheelRotator>();
            }
        }
        
        /// <summary>
        /// Scooter mesh'lerine Curved World shader uygular (yollarla aynı eğriyi takip etmesi için)
        /// </summary>
        private void ApplyCurvedWorldShaderToScooter()
        {
            Shader curvedShader = Shader.Find("Custom/CurvedSimpleLit");
            if (curvedShader == null)
            {
                Debug.LogWarning("[ScooterController] CurvedSimpleLit shader bulunamadı!");
                return;
            }

            int convertedCount = 0;

            // MeshRenderer'lar (motor parçaları için)
            MeshRenderer[] meshRenderers = GetComponentsInChildren<MeshRenderer>(true);
            foreach (var renderer in meshRenderers)
            {
                Material[] newMaterials = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < renderer.sharedMaterials.Length; i++)
                {
                    Material oldMat = renderer.sharedMaterials[i];
                    if (oldMat == null)
                    {
                        newMaterials[i] = null;
                        continue;
                    }
                    
                    // Zaten curved shader kullanıyorsa atla
                    if (oldMat.shader == curvedShader)
                    {
                        newMaterials[i] = oldMat;
                        continue;
                    }
                    
                    // TAMAMEN YENİ material oluştur (keyword state almamak için)
                    // Önce shader ile boş oluştur, sonra sadece görsel property'leri kopyala
                    Material newMat = new Material(curvedShader);
                    newMat.name = oldMat.name + "_Curved";
                    
                    // Görsel property'leri kopyala
                    if (oldMat.HasProperty("_MainTex") && oldMat.GetTexture("_MainTex") != null)
                        newMat.SetTexture("_BaseMap", oldMat.GetTexture("_MainTex"));
                    else if (oldMat.HasProperty("_BaseMap") && oldMat.GetTexture("_BaseMap") != null)
                        newMat.SetTexture("_BaseMap", oldMat.GetTexture("_BaseMap"));
                    
                    if (oldMat.HasProperty("_Color"))
                        newMat.SetColor("_BaseColor", oldMat.GetColor("_Color"));
                    else if (oldMat.HasProperty("_BaseColor"))
                        newMat.SetColor("_BaseColor", oldMat.GetColor("_BaseColor"));
                    
                    if (oldMat.HasProperty("_Metallic"))
                        newMat.SetFloat("_Metallic", oldMat.GetFloat("_Metallic"));
                    if (oldMat.HasProperty("_Smoothness"))
                        newMat.SetFloat("_Smoothness", oldMat.GetFloat("_Smoothness"));
                    
                    newMaterials[i] = newMat;
                    convertedCount++;
                }
                renderer.materials = newMaterials;
            }
            
            // SkinnedMeshRenderer'lar da olabilir
            SkinnedMeshRenderer[] skinnedRenderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var renderer in skinnedRenderers)
            {
                Material[] newMaterials = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < renderer.sharedMaterials.Length; i++)
                {
                    Material oldMat = renderer.sharedMaterials[i];
                    if (oldMat == null)
                    {
                        newMaterials[i] = null;
                        continue;
                    }
                    
                    if (oldMat.shader == curvedShader)
                    {
                        newMaterials[i] = oldMat;
                        continue;
                    }
                    
                    // TAMAMEN YENİ material oluştur
                    Material newMat = new Material(curvedShader);
                    newMat.name = oldMat.name + "_Curved";
                    
                    if (oldMat.HasProperty("_MainTex") && oldMat.GetTexture("_MainTex") != null)
                        newMat.SetTexture("_BaseMap", oldMat.GetTexture("_MainTex"));
                    else if (oldMat.HasProperty("_BaseMap") && oldMat.GetTexture("_BaseMap") != null)
                        newMat.SetTexture("_BaseMap", oldMat.GetTexture("_BaseMap"));
                    
                    if (oldMat.HasProperty("_Color"))
                        newMat.SetColor("_BaseColor", oldMat.GetColor("_Color"));
                    else if (oldMat.HasProperty("_BaseColor"))
                        newMat.SetColor("_BaseColor", oldMat.GetColor("_BaseColor"));
                    
                    if (oldMat.HasProperty("_Metallic"))
                        newMat.SetFloat("_Metallic", oldMat.GetFloat("_Metallic"));
                    if (oldMat.HasProperty("_Smoothness"))
                        newMat.SetFloat("_Smoothness", oldMat.GetFloat("_Smoothness"));
                    
                    newMaterials[i] = newMat;
                    convertedCount++;
                }
                renderer.materials = newMaterials;
            }
            
            if (convertedCount > 0)
            {
                Debug.Log($"[ScooterController] Curved World shader uygulandı: {convertedCount} material dönüştürüldü");
            }
        }
    }
}

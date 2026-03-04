using UnityEngine;

namespace ScooterGame.Systems
{
    /// <summary>
    /// Creates a "Speed Lines" particle effect that intensifies as the scooter moves faster.
    /// Araç bazlı yoğunluk çarpanı ile hız illüzyonu destekler.
    /// </summary>
    public class SpeedEffectController : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private float activationSpeed = 10f;
        [SerializeField] private float maxSpeed = 25f;
        [SerializeField] private int maxParticles = 50;
        [SerializeField] private float startSize = 0.05f;
        [SerializeField] private float startLength = 0.5f;
        [SerializeField] private Color particleColor = new Color(1f, 1f, 1f, 0.3f);

        private ScooterController _scooter;
        private ParticleSystem _speedLines;
        private ParticleSystem.EmissionModule _emission;
        private ParticleSystem.MainModule _main;
        private float _intensityMultiplier = 1f;
        private int _baseMaxParticles;

        /// <summary>
        /// Araç bazlı speed lines yoğunluğunu ayarlar.
        /// </summary>
        public void ApplyIntensity(float multiplier)
        {
            _intensityMultiplier = Mathf.Max(0.1f, multiplier);
        }

        private void Awake()
        {
            _scooter = GetComponentInParent<ScooterController>();
            if (_scooter == null)
            {
                _scooter = FindFirstObjectByType<ScooterController>();
            }
        }

        private void Start()
        {
            _baseMaxParticles = maxParticles;
            CreateProceduralSpeedLines();
        }

        private void Update()
        {
            if (_scooter == null || _speedLines == null) return;

            float speed = _scooter.ForwardSpeed;
            int effectiveMaxParticles = Mathf.RoundToInt(_baseMaxParticles * _intensityMultiplier);

            if (speed < activationSpeed)
            {
                _emission.rateOverTime = 0f;
            }
            else
            {
                // Calculate intensity (0 to 1)
                float t = Mathf.InverseLerp(activationSpeed, maxSpeed, speed);

                // Scale emission with intensity multiplier
                _emission.rateOverTime = Mathf.Lerp(0f, effectiveMaxParticles, t);

                // Scale speed of particles to match scooter speed roughly (visual trick)
                _main.startSpeed = speed * 1.5f * _intensityMultiplier;
            }
        }

        private void CreateProceduralSpeedLines()
        {
            GameObject go = new GameObject("SpeedLinesVFX");
            go.transform.SetParent(Camera.main != null ? Camera.main.transform : transform);
            go.transform.localPosition = new Vector3(0, 0, 5f); // In front of camera
            go.transform.localRotation = Quaternion.Euler(0, 180, 0); // Facing camera

            _speedLines = go.AddComponent<ParticleSystem>();
            
            _main = _speedLines.main;
            _main.loop = true;
            _main.playOnAwake = true;
            _main.simulationSpace = ParticleSystemSimulationSpace.Local;
            _main.startLifetime = 0.5f;
            _main.startSpeed = 20f;
            _main.startSize = startSize;
            _main.startColor = particleColor;
            _main.scalingMode = ParticleSystemScalingMode.Shape;

            _emission = _speedLines.emission;
            _emission.rateOverTime = 0f; // Start off

            var shape = _speedLines.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 10f;
            shape.radiusThickness = 0f; // Emit from edge only
            
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = new Material(Shader.Find("Particles/Standard Unlit"));
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 5f; // Stretch to look like lines
            renderer.velocityScale = 0.1f;
        }
    }
}

using UnityEngine;

namespace ScooterGame.Systems
{
    /// <summary>
    /// Handles visual effects for the scooter, such as wheelie sparks.
    /// </summary>
    public class ScooterVfxController : MonoBehaviour
    {
        [Header("Wheelie Sparks")]
        [SerializeField] private ParticleSystem wheelieSparksPrefab;
        [SerializeField] private Transform rearWheelPoint;
        [SerializeField] private Vector3 sparkOffset = new Vector3(0, 0.2f, -0.5f);
        [SerializeField] private Vector3 sparkRotation = new Vector3(0, 0, 0); // X=35 shoots Up-Backwards

        private ScooterController _scooter;
        private ParticleSystem _activeSparks;

        private void Awake()
        {
            _scooter = GetComponent<ScooterController>();
        }

        private void Update()
        {
            if (_scooter == null) return;

            if (_scooter.IsWheelie && _scooter.ForwardSpeed > 5f)
            {
                if (_activeSparks == null)
                {
                    CreateSparks();
                }
                else if (!_activeSparks.isPlaying)
                {
                    _activeSparks.Play();
                }
            }
            else
            {
                if (_activeSparks != null && _activeSparks.isPlaying)
                {
                    _activeSparks.Stop();
                }
            }
        }

        private void CreateSparks()
        {
            // If prefab is missing, try to load from Resources or create procedural
            if (wheelieSparksPrefab == null)
            {
                wheelieSparksPrefab = Resources.Load<ParticleSystem>("VFX/WheelieSparks");
            }

            if (wheelieSparksPrefab == null)
            {
                // Fallback: Create procedural sparks using SimpleVfxUtility logic but modified for continuous emission
                CreateProceduralSparks();
                return;
            }

            // If we don't have a specific rear wheel point, try to find one or use transform
            Transform target = rearWheelPoint != null ? rearWheelPoint : transform;

            _activeSparks = Instantiate(wheelieSparksPrefab, target);
            _activeSparks.transform.localPosition = sparkOffset;
            _activeSparks.transform.localRotation = Quaternion.Euler(sparkRotation);
        }

        private void CreateProceduralSparks()
        {
            GameObject go = new GameObject("ProceduralWheelieSparks");
            go.transform.SetParent(rearWheelPoint != null ? rearWheelPoint : transform);
            go.transform.localPosition = new Vector3(0, -0.1f, -0.5f); // Slightly lower
            go.transform.localRotation = Quaternion.Euler(35, 180, 0); // Up-Backwards

            _activeSparks = go.AddComponent<ParticleSystem>();
            var main = _activeSparks.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 0.4f;
            main.startSpeed = 8f;
            main.startSize = 0.15f;
            main.startColor = new Color(1f, 0.8f, 0.2f);
            
            var emission = _activeSparks.emission;
            emission.rateOverTime = 30f;

            var shape = _activeSparks.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 15f;
            
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = new Material(Shader.Find("Particles/Standard Unlit"));
        }

        private void OnDisable()
        {
            if (_activeSparks != null)
            {
                Destroy(_activeSparks.gameObject);
                _activeSparks = null;
            }
        }
    }
}

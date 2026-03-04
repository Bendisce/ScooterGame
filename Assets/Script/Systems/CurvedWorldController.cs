using UnityEngine;

namespace ScooterGame.Systems
{
    [ExecuteAlways]
    public class CurvedWorldController : MonoBehaviour
    {
        [Header("Current Values")]
        [Range(-0.1f, 0.1f)]
        public float curveStrength = 0.01f;
        
        [Range(-0.1f, 0.1f)]
        public float horizontalCurve = 0.0f;

        [Header("Dynamic Curving")]
        public bool enableDynamicCurving = true;
        public float changeInterval = 7.0f;
        public float transitionSpeed = 1.0f;
        
        [Tooltip("Min and Max for Vertical Curve (X=Min, Y=Max). Positive is Down, Negative is Up.")]
        public Vector2 verticalLimits = new Vector2(-0.005f, 0.003f);
        
        [Tooltip("Min and Max for Horizontal Curve (X=Min, Y=Max). Negative Left, Positive Right.")]
        public Vector2 horizontalLimits = new Vector2(-0.01f, 0.01f);

        // ID for the global shader property
        private static readonly int CurveStrengthID = Shader.PropertyToID("_CurveStrength");
        private static readonly int HorizontalCurveID = Shader.PropertyToID("_HorizontalCurve");

        private float _timer;
        private float _targetVertical;
        private float _targetHorizontal;

        private void Start()
        {
            if (Application.isPlaying)
            {
                PickNewTargets();
            }
        }

        private void Update()
        {
            if (Application.isPlaying && enableDynamicCurving)
            {
                _timer += Time.deltaTime;
                if (_timer >= changeInterval)
                {
                    PickNewTargets();
                    _timer = 0f;
                }

                // Smoothly interpolate to targets
                curveStrength = Mathf.Lerp(curveStrength, _targetVertical, Time.deltaTime * transitionSpeed);
                horizontalCurve = Mathf.Lerp(horizontalCurve, _targetHorizontal, Time.deltaTime * transitionSpeed);
            }

            Shader.SetGlobalFloat(CurveStrengthID, curveStrength);
            Shader.SetGlobalFloat(HorizontalCurveID, horizontalCurve);
        }

        private void PickNewTargets()
        {
            _targetVertical = Random.Range(verticalLimits.x, verticalLimits.y);
            _targetHorizontal = Random.Range(horizontalLimits.x, horizontalLimits.y);
        }
        
        private void OnValidate()
        {
            Shader.SetGlobalFloat(CurveStrengthID, curveStrength);
            Shader.SetGlobalFloat(HorizontalCurveID, horizontalCurve);
        }
    }
}

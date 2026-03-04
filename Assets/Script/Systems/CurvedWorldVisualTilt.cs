using UnityEngine;

namespace ScooterGame.Systems
{
    /// <summary>
    /// Oyuncu motorunu Curved World efektine göre görsel olarak eğer.
    /// Yollar eğilirken motor da aynı şekilde eğilmiş gibi görünür.
    /// </summary>
    public class CurvedWorldVisualTilt : MonoBehaviour
    {
        [Header("Referanslar")]
        [Tooltip("Eğilecek görsel transform (boş bırakılırsa bu transform kullanılır)")]
        [SerializeField] private Transform visualTransform;
        
        [Tooltip("CurvedWorldController referansı (boş bırakılırsa otomatik bulunur)")]
        [SerializeField] private CurvedWorldController curvedWorldController;
        
        [Header("Eğilme Ayarları")]
        [Tooltip("Yatay eğilme çarpanı (sağ-sol) - negatif = ters yön")]
        [SerializeField] private float horizontalTiltMultiplier = -1500f;
        
        [Tooltip("Dikey eğilme çarpanı (ileri-geri) - negatif = ters yön")]
        [SerializeField] private float verticalTiltMultiplier = -800f;
        
        [Tooltip("Eğilme geçiş hızı (yumuşak geçiş için)")]
        [SerializeField] private float tiltSmoothSpeed = 8f;
        
        [Tooltip("Maksimum eğilme açısı (derece)")]
        [SerializeField] private float maxTiltAngle = 25f;

        private Vector3 _originalLocalEuler;
        private float _currentHorizontalTilt;
        private float _currentVerticalTilt;
        private bool _initialized;

        private void Start()
        {
            Initialize();
        }

        private void Initialize()
        {
            if (_initialized) return;
            
            if (visualTransform == null)
            {
                visualTransform = transform;
            }
            
            if (curvedWorldController == null)
            {
                curvedWorldController = FindFirstObjectByType<CurvedWorldController>();
            }
            
            _originalLocalEuler = visualTransform.localEulerAngles;
            _initialized = true;
        }

        private void LateUpdate()
        {
            if (!_initialized) Initialize();
            if (curvedWorldController == null) return;
            
            // CurvedWorldController'dan eğilme değerlerini al
            float targetHorizontalTilt = curvedWorldController.horizontalCurve * horizontalTiltMultiplier;
            float targetVerticalTilt = curvedWorldController.curveStrength * verticalTiltMultiplier;
            
            // Maksimum açıyı sınırla
            targetHorizontalTilt = Mathf.Clamp(targetHorizontalTilt, -maxTiltAngle, maxTiltAngle);
            targetVerticalTilt = Mathf.Clamp(targetVerticalTilt, -maxTiltAngle, maxTiltAngle);
            
            // Yumuşak geçiş
            _currentHorizontalTilt = Mathf.Lerp(_currentHorizontalTilt, targetHorizontalTilt, Time.deltaTime * tiltSmoothSpeed);
            _currentVerticalTilt = Mathf.Lerp(_currentVerticalTilt, targetVerticalTilt, Time.deltaTime * tiltSmoothSpeed);
            
            // Eğilmeyi uygula (Z ekseni = sağ-sol yatma, X ekseni = ileri-geri)
            Vector3 newEuler = _originalLocalEuler;
            newEuler.z += _currentHorizontalTilt;  // Yatay eğri = Z rotasyonu (sağa-sola yatma)
            newEuler.x += _currentVerticalTilt;    // Dikey eğri = X rotasyonu (öne-arkaya)
            
            visualTransform.localEulerAngles = newEuler;
        }

        private void OnDisable()
        {
            // Orijinal rotasyona dön
            if (visualTransform != null && _initialized)
            {
                visualTransform.localEulerAngles = _originalLocalEuler;
            }
        }

        /// <summary>
        /// Editor'dan test etmek için
        /// </summary>
        [ContextMenu("Reset Tilt")]
        public void ResetTilt()
        {
            _currentHorizontalTilt = 0f;
            _currentVerticalTilt = 0f;
            if (visualTransform != null)
            {
                visualTransform.localEulerAngles = _originalLocalEuler;
            }
        }
    }
}

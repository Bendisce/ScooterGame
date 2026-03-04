using UnityEngine;

namespace ScooterGame.Systems
{
    /// <summary>
    /// Scooter tekerleklerini döndürür - hız ve yöne göre
    /// </summary>
    public class WheelRotator : MonoBehaviour
    {
        [Header("Tekerlek Referansları")]
        [Tooltip("Ön tekerlek transform'u (boş bırakılırsa otomatik aranır)")]
        [SerializeField] private Transform frontWheel;
        
        [Tooltip("Arka tekerlek transform'u (boş bırakılırsa otomatik aranır)")]
        [SerializeField] private Transform rearWheel;
        
        [Header("Dönüş Ayarları")]
        [Tooltip("Tekerlek dönüş hızı çarpanı")]
        [SerializeField] private float rotationSpeed = 360f;
        
        [Tooltip("Dönüş ekseni (X=sağ, Y=yukarı, Z=ileri) - otomatik algılanır")]
        [SerializeField] private Vector3 rotationAxis = Vector3.right;
        
        [Tooltip("Alternatif eksen dene (otomatik)")]
        [SerializeField] private bool autoDetectAxis = true;
        
        [Header("Hız Referansı")]
        [Tooltip("ScooterController referansı (boş bırakılırsa otomatik aranır)")]
        [SerializeField] private ScooterController scooterController;
        
        [Tooltip("Sabit hız kullan (ScooterController yoksa)")]
        [SerializeField] private float fixedSpeed = 20f;

        private bool _initialized;
        private Vector3 _frontWheelAxis = Vector3.right;
        private Vector3 _rearWheelAxis = Vector3.right;

        private void Start()
        {
            Initialize();
        }

        private void Initialize()
        {
            if (_initialized) return;
            
            // ScooterController'ı bul
            if (scooterController == null)
            {
                scooterController = GetComponentInParent<ScooterController>();
            }
            
            // Tekerlekleri otomatik bul
            if (frontWheel == null || rearWheel == null)
            {
                FindWheels();
            }
            
            // Dönüş eksenlerini belirle
            if (autoDetectAxis)
            {
                DetectRotationAxes();
            }
            else
            {
                _frontWheelAxis = rotationAxis;
                _rearWheelAxis = rotationAxis;
            }
            
            _initialized = true;
        }
        
        private void DetectRotationAxes()
        {
            // Tekerlek orientasyonuna göre dönüş ekseni belirle
            // Genellikle tekerleğin "sağ" vektörü dönüş eksenidir
            if (frontWheel != null)
            {
                // Tekerleğin local right vektörü genellikle dönüş eksenidir
                _frontWheelAxis = Vector3.right;
                
                // Eğer tekerlek farklı orientasyondaysa Z ekseni olabilir
                // Forward vektörü yukarı bakıyorsa Z ekseni kullan
                if (Mathf.Abs(frontWheel.localRotation.eulerAngles.x) > 45f)
                {
                    _frontWheelAxis = Vector3.forward;
                }
            }
            
            if (rearWheel != null)
            {
                _rearWheelAxis = Vector3.right;
                if (Mathf.Abs(rearWheel.localRotation.eulerAngles.x) > 45f)
                {
                    _rearWheelAxis = Vector3.forward;
                }
            }
            
            Debug.Log($"[WheelRotator] Dönüş eksenleri - Ön: {_frontWheelAxis}, Arka: {_rearWheelAxis}");
        }

        private void FindWheels()
        {
            // Tekerlek isimleri
            string[] frontNames = { "teker1" };
            string[] rearNames = { "teker2" };
            
            Transform[] allChildren = GetComponentsInChildren<Transform>(true);
            
            foreach (var child in allChildren)
            {
                string lowerName = child.name.ToLower();
                
                // Ön tekerlek
                if (frontWheel == null)
                {
                    foreach (var name in frontNames)
                    {
                        if (lowerName.Contains(name))
                        {
                            frontWheel = child;
                            Debug.Log($"[WheelRotator] Ön tekerlek bulundu: {child.name}");
                            break;
                        }
                    }
                }
                
                // Arka tekerlek
                if (rearWheel == null)
                {
                    foreach (var name in rearNames)
                    {
                        if (lowerName.Contains(name))
                        {
                            rearWheel = child;
                            Debug.Log($"[WheelRotator] Arka tekerlek bulundu: {child.name}");
                            break;
                        }
                    }
                }
                
                // İkisi de bulunduysa dur
                if (frontWheel != null && rearWheel != null) break;
            }
            
            if (frontWheel == null)
                Debug.LogWarning("[WheelRotator] Ön tekerlek bulunamadı - bu araçta tekerlek dönüşü desteklenmiyor.");
            if (rearWheel == null)
                Debug.LogWarning("[WheelRotator] Arka tekerlek bulunamadı - bu araçta tekerlek dönüşü desteklenmiyor.");
            
            // NOT: Pozisyon tahmini kaldırıldı çünkü yanlış objeler buluyordu
            // Tekerlekler sadece isimle eşleşirse dönecek
        }
        
        private void Update()
        {
            if (!_initialized) Initialize();
            
            // Tekerlekler bulunamadıysa çık
            if (frontWheel == null && rearWheel == null) return;
            
            // Hızı al
            float speed = fixedSpeed;
            if (scooterController != null)
            {
                speed = scooterController.ForwardSpeed;
            }
            
            // Dönüş açısını hesapla
            float rotationAmount = speed * rotationSpeed * Time.deltaTime;
            
            // Tekerlekleri döndür - her biri kendi ekseninde
            if (frontWheel != null)
            {
                frontWheel.Rotate(_frontWheelAxis, rotationAmount, Space.Self);
            }
            
            if (rearWheel != null)
            {
                rearWheel.Rotate(_rearWheelAxis, rotationAmount, Space.Self);
            }
        }

        /// <summary>
        /// Editor'dan tekerlekleri manuel ayarlamak için
        /// </summary>
        [ContextMenu("Find Wheels")]
        public void FindWheelsManual()
        {
            frontWheel = null;
            rearWheel = null;
            FindWheels();
        }
    }
}

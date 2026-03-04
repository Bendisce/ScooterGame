using UnityEngine;

namespace ScooterGame.UI
{
    /// <summary>
    /// Ana menüde motorun/scooter'ın sağa sola hareket etmesini kontrol eder.
    /// Sınırlara gelince yön değiştirir, binalara/nesnelere girmez.
    /// </summary>
    public class MenuScooterController : MonoBehaviour
    {
        [Header("Hareket Ayarları")]
        [Tooltip("Yatay hareket hızı")]
        [SerializeField] private float moveSpeed = 2f;
        
        [Tooltip("Maksimum yatay mesafe (merkeze göre)")]
        [SerializeField] private float maxHorizontalDistance = 5f;
        
        [Tooltip("Minimum yatay mesafe (merkeze göre)")]
        [SerializeField] private float minHorizontalDistance = -5f;
        
        [Header("Raycast Ayarları")]
        [Tooltip("Engel tespiti için raycast mesafesi")]
        [SerializeField] private float raycastDistance = 2f;
        
        [Tooltip("Raycast yüksekliği (yerden)")]
        [SerializeField] private float raycastHeight = 1f;
        
        [Tooltip("Tespit edilecek layer'lar")]
        [SerializeField] private LayerMask obstacleLayerMask = -1;
        
        [Header("Görsel")]
        [Tooltip("Yön değiştirirken hafif eğim")]
        [SerializeField] private float tiltAngle = 10f;
        
        [Tooltip("Eğim yumuşaklığı")]
        [SerializeField] private float tiltSpeed = 5f;
        
        private float _currentDirection = 1f; // 1 = sağa, -1 = sola
        private Vector3 _startPosition;
        private float _currentTilt;
        private float _targetTilt;
        
        private void Start()
        {
            _startPosition = transform.position;
            
            // Rastgele başlangıç yönü
            _currentDirection = Random.value > 0.5f ? 1f : -1f;
        }
        
        private void Update()
        {
            CheckBounds();
            CheckObstacles();
            Move();
            ApplyTilt();
        }
        
        private void CheckBounds()
        {
            float currentX = transform.position.x - _startPosition.x;
            
            // Sağ sınıra ulaştıysa sola dön
            if (currentX >= maxHorizontalDistance && _currentDirection > 0)
            {
                _currentDirection = -1f;
            }
            // Sol sınıra ulaştıysa sağa dön
            else if (currentX <= minHorizontalDistance && _currentDirection < 0)
            {
                _currentDirection = 1f;
            }
        }
        
        private void CheckObstacles()
        {
            Vector3 rayOrigin = transform.position + Vector3.up * raycastHeight;
            Vector3 rayDirection = Vector3.right * _currentDirection;
            
            // İleriye doğru raycast at
            if (Physics.Raycast(rayOrigin, rayDirection, out RaycastHit hit, raycastDistance, obstacleLayerMask))
            {
                // Engel var, yön değiştir
                _currentDirection *= -1f;
                
                Debug.Log($"[MenuScooterController] Engel tespit edildi: {hit.collider.name}, yön değiştirildi");
            }
            
            // Debug görselleştirme
            Debug.DrawRay(rayOrigin, rayDirection * raycastDistance, 
                _currentDirection > 0 ? Color.green : Color.red);
        }
        
        private void Move()
        {
            Vector3 movement = Vector3.right * _currentDirection * moveSpeed * Time.deltaTime;
            transform.position += movement;
        }
        
        private void ApplyTilt()
        {
            // Yöne göre hedef eğim
            _targetTilt = -_currentDirection * tiltAngle;
            
            // Yumuşak geçiş
            _currentTilt = Mathf.Lerp(_currentTilt, _targetTilt, tiltSpeed * Time.deltaTime);
            
            // Mevcut rotasyonu koru, sadece Z ekseninde eğ
            Vector3 currentEuler = transform.localEulerAngles;
            transform.localEulerAngles = new Vector3(currentEuler.x, currentEuler.y, _currentTilt);
        }
        
        private void OnDrawGizmosSelected()
        {
            // Sınırları göster
            Vector3 center = Application.isPlaying ? _startPosition : transform.position;
            
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(
                center + Vector3.right * (maxHorizontalDistance + minHorizontalDistance) * 0.5f,
                new Vector3(maxHorizontalDistance - minHorizontalDistance, 3f, 2f)
            );
            
            // Raycast mesafesini göster
            Gizmos.color = Color.cyan;
            Vector3 rayOrigin = transform.position + Vector3.up * raycastHeight;
            Gizmos.DrawLine(rayOrigin, rayOrigin + Vector3.right * raycastDistance);
            Gizmos.DrawLine(rayOrigin, rayOrigin + Vector3.left * raycastDistance);
        }
    }
}

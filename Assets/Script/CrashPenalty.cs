using UnityEngine;

namespace ScooterGame
{
    /// <summary>
    /// Scooter'ın trafiğe çarpmasını yakalar ve skor cezası uygular.
    /// Şimdilik yalnızca fiziksel çarpışmaları dinler; alternatif modlar ileride eklenebilir.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class CrashPenalty : MonoBehaviour
    {
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private MatchController matchController;
        [SerializeField] private ScooterController scooter;
    [SerializeField] private PowerupManager powerupManager;
    [SerializeField] private CameraFollow cameraFollow;
        [SerializeField] private AudioClip crashSfx;
        [SerializeField] private ParticleSystem crashVfxPrefab;
        [SerializeField] private Vector3 crashVfxOffset = new Vector3(0f, 0.5f, 0f);
        [SerializeField] private float stunDurationOverride = -1f;

    [Header("Çarpışma Filtresi")]
    [Tooltip("Hangi katmanlarla çarpışmanın 'gerçek' sayılacağını belirler.")]
        [SerializeField] private LayerMask crashLayers = ~0; // Varsayılan: tüm katmanlar

    [Tooltip("Trigger collider çarpmalarını say (yalnızca gerçek geometrik örtüşme varsa). Varsayılan: Açık")]
    [SerializeField] private bool allowTriggerCrash = true;

        [Tooltip("Trigger çarpmalarında geometrik örtüşme için minimum penetrasyon (metre)")]
        [Range(0f, 0.2f)]
        [SerializeField] private float minCrashPenetration = 0.02f;

        [Tooltip("Tanılama için sahnede basit çizimler yap")]
        [SerializeField] private bool debugDraw = false;

    [Tooltip("Sadece isTrigger=false gövde collider'larında çarpma say (önerilir). Varsayılan: Kapalı (trigger gövdeler de desteklenir)")]
    [SerializeField] private bool requireNonTriggerBody = false;

    [Tooltip("Marker'ı parent üzerinde kabul et (root'a eklenen CrashableCollider da geçerli sayılır)")]
    [SerializeField] private bool allowParentMarker = true;

    [Header("Fiziksel Bloklama (Opsiyonel)")]
    [Tooltip("Açıksa kaza anında scooter'ı kısa süre geri iterek 'bloklama' hissi verir. Varsayılan: Kapalı")]
    [SerializeField] private bool physicalBlockOnCrash = false;
    [SerializeField] private float pushbackDistance = 1.25f;
    [SerializeField, Range(0.05f, 0.6f)] private float pushbackDuration = 0.22f;

        private Collider[] _selfColliders;
        private Collider[] _selfBodyColliders; // isTrigger=false olan kendi gövde collider'ları
        private Coroutine _pushbackRoutine;
        private float _shieldGraceUntil; // kalkan tüketildikten sonra kısa bir bağışıklık penceresi

    [Header("Kalkan Bağışıklığı")]
    [Tooltip("Kalkan harcandığında aynı çarpışmadan doğan tekrar çağrıları (tetikleyici vs) yoksaymak için saniye cinsinden bağışıklık penceresi.")]
    [SerializeField, Range(0f, 5f)] private float shieldGraceDuration = 2.5f;

    [Header("Sürekli Örtüşme Tarama (Kaçan Kazalar İçin)")]
    [Tooltip("Etkinse fizik olaylarını kaçırdığımız durumlarda periyodik olarak overlap taraması yapar.")]
    [SerializeField] private bool continuousProbeEnabled = true;
    [Tooltip("Tarama zaman aralığı (saniye)")]
    [SerializeField, Range(0.01f, 0.5f)] private float probeInterval = 0.08f;
    [Tooltip("Aynı hedef için kazalar arasında minimum süre (spam önlemek için)")]
    [SerializeField, Range(0.05f, 0.5f)] private float probeCrashCooldown = 0.15f;
    [Tooltip("Tarama hacmini collider'ların bounds'unu bu oranda büyüterek oluştur.")]
    [SerializeField, Range(0f, 1f)] private float probeBoundsInflation = 0.15f;

    private float _nextProbeTime;
    private float _lastProbeCrashTime;
    private Collider _lastProbeCollider;
    
    [Header("Başlangıç Bağışıklığı")]
    [Tooltip("Oyun başladığında kısa bir süre çarpışma algılanmaz (spawn sırasında yanlış çarpışma önleme).")]
    [SerializeField, Range(0f, 2f)] private float startupGraceDuration = 0.5f;
    private float _startupGraceUntil;

        private void Awake()
        {
            CacheDependencies();
            _selfColliders = GetComponentsInChildren<Collider>(includeInactive: false);
        }

        private void OnEnable()
        {
            CacheDependencies();
            
            // Başlangıç bağışıklığı - spawn sırasında yanlış çarpışma önleme
            _startupGraceUntil = Time.time + startupGraceDuration;
            
            // Debug: Collider bilgilerini logla
            if (debugDraw)
            {
                Debug.Log($"[CrashPenalty] {gameObject.name}: _selfColliders={_selfColliders?.Length ?? 0}, _selfBodyColliders={_selfBodyColliders?.Length ?? 0}");
                if (_selfBodyColliders != null)
                {
                    foreach (var col in _selfBodyColliders)
                    {
                        if (col is BoxCollider box)
                        {
                            Debug.Log($"[CrashPenalty] {gameObject.name}: BoxCollider center={box.center}, size={box.size}");
                        }
                    }
                }
            }
        }

        private void Update()
        {
            if (!continuousProbeEnabled) return;
            if (Time.time < _nextProbeTime) return;
            _nextProbeTime = Time.time + probeInterval;
            RunContinuousProbe();
        }

        private void CacheDependencies()
        {
            if (scoreManager == null)
            {
                scoreManager = FindFirstObjectByType<ScoreManager>();
            }

            if (matchController == null)
            {
                matchController = FindFirstObjectByType<MatchController>();
            }

            // Önce kendi üzerimizdeki ScooterController'ı bul
            if (scooter == null)
            {
                scooter = GetComponent<ScooterController>();
            }
            // Eğer yoksa parent'ta ara
            if (scooter == null)
            {
                scooter = GetComponentInParent<ScooterController>();
            }
            // Son çare: sahnede ara (single player için)
            if (scooter == null)
            {
                scooter = FindFirstObjectByType<ScooterController>();
            }
            
            // PowerupManager'ı her zaman yeniden bul (prefab instantiate sorunlarını önlemek için)
            if (powerupManager == null)
            {
                powerupManager = FindFirstObjectByType<PowerupManager>();
            }
            cameraFollow ??= FindFirstObjectByType<CameraFollow>();
            if (_selfColliders == null || _selfColliders.Length == 0)
            {
                _selfColliders = GetComponentsInChildren<Collider>(includeInactive: false);
            }
            // Sadece gövde (non-trigger) çarpışmalarını penetrasyon için temel al
            _selfBodyColliders = System.Array.FindAll(_selfColliders, c => c != null && c.enabled && !c.isTrigger);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (Time.time <= _shieldGraceUntil) return;
            if (Time.time <= _startupGraceUntil) return; // Başlangıç bağışıklığı
            // Fiziksel temas garanti (trigger değil). Katman filtresini ve trafik filtresini kontrol et.
            if (!IsInCrashLayers(collision.collider)) return;
            if (requireNonTriggerBody && collision.collider.isTrigger) return;
            if (debugDraw)
            {
                Debug.Log($"CrashPenalty: OnCollisionEnter from '{collision.collider.name}' layer={collision.collider.gameObject.layer} trigger={collision.collider.isTrigger}");
            }
            // Ek güvenlik: gerçek penetrasyon var mı kontrol et
            if (!IsPhysicallyOverlapping(collision.collider, out var debug)) return;
            HandleCrash(collision.collider);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Time.time <= _shieldGraceUntil) return;
            if (!allowTriggerCrash) return;
            if (requireNonTriggerBody) return; // yalnızca non-trigger gövde istendiğinde trigger'ları tamamen yoksay
            if (!IsInCrashLayers(other)) return;
            // Trigger çarpışmalarında "gerçek" örtüşme (penetrasyon) kontrolü yap.
            if (!IsPhysicallyOverlapping(other, out var debug))
            {
                return;
            }
            if (debugDraw)
            {
                Debug.Log($"CrashPenalty: OnTriggerEnter from '{other.name}' layer={other.gameObject.layer} trigger={other.isTrigger}");
            }
            if (debugDraw && debug.HasValue)
            {
                DrawDebugPenetration(debug.Value);
            }
            HandleCrash(other);
        }

        private void HandleCrash(Collider other)
        {
            if (other == null)
            {
                return;
            }
            
            // PowerupManager'ı çarpışma anında yeniden bul (kritik!)
            if (powerupManager == null)
            {
                powerupManager = FindFirstObjectByType<PowerupManager>();
            }
            
            // Bağışıklık süreleri kontrolü
            if (Time.time <= _shieldGraceUntil) return;
            if (Time.time <= _startupGraceUntil) return; // Başlangıç bağışıklığı
            
            // Only process crash for local player or server authority
            if (scooter != null && scooter.IsInputDisabled)
            {
                return;
            }

            // CrashableCollider marker kontrolü - bu en önemli filtre
            // CrashableCollider olan her obje çarpışma sayılır (yol, zemin gibi objelere eklenmemeli)
            bool hasMarkerOnSelf = other.GetComponent<CrashableCollider>() != null;
            bool hasMarkerOnParent = allowParentMarker && other.GetComponentInParent<CrashableCollider>() != null;
            if (!hasMarkerOnSelf && !hasMarkerOnParent)
            {
                if (debugDraw)
                {
                    Debug.Log($"CrashPenalty: '{other.name}' (root: {other.transform.root.name}) üzerinde CrashableCollider YOK -> kaza sayılmadı.");
                }
                return;
            }

            if (scooter != null && scooter.IsStunned)
            {
                return;
            }

            // DEBUG: Kalkan durumunu kontrol et
            Debug.Log($"[CrashPenalty] Çarpışma tespit edildi! PowerupManager: {(powerupManager != null ? "VAR" : "YOK")}, HasShield: {(powerupManager != null ? powerupManager.HasShield.ToString() : "N/A")}, ShieldCharges: {(powerupManager != null ? powerupManager.ShieldCharges.ToString() : "N/A")}, ShieldTimer: {(powerupManager != null ? powerupManager.ShieldRemainingTime.ToString("F1") : "N/A")}");

            if (powerupManager != null && powerupManager.TryConsumeShield())
            {
                Debug.Log("[CrashPenalty] KALKAN KULLANILDI! Çarpışma engellendi.");
                // Kalkan harcandı: tekrar eden çağrıları bir süre yoksay
                HandleShieldGrace();
                
                // Kalkan görsel efektini tetikle
                var shieldVisual = FindFirstObjectByType<ScooterGame.Systems.ShieldVisualEffect>();
                if (shieldVisual != null)
                {
                    shieldVisual.OnShieldHit();
                }
                
                return;
            }

            // Game Over Logic
            if (matchController != null)
            {
                // CRITICAL DEBUG: Hangi obje ile çarpıştığımızı logla
                Debug.LogError($"[CrashPenalty] CRASH DETECTED! Object: '{other.name}', Root: '{other.transform.root.name}', Tag: '{other.tag}'");
                
                // Liderlik tablosuna kaydet
                SaveToLeaderboard();
                
                matchController.TriggerGameOver();
            }

            // Play Announcer Crash Line
            ScooterGame.Systems.AnnouncerSystem.Instance?.PlayCrash();

            // Stop scooter indefinitely
            scooter?.ApplyCrashPenalty(999f);

            Vector3 basePosition = scooter != null ? scooter.transform.position : transform.position;
            Vector3 crashPoint = GetCrashPoint(other, basePosition);
            PlayCrashFeedback(crashPoint);
        }

        private bool IsInCrashLayers(Collider col)
        {
            int mask = 1 << col.gameObject.layer;
            return (crashLayers.value & mask) != 0;
        }

        private struct PenetrationDebug
        {
            public Vector3 PointA; // bizim taraf
            public Vector3 PointB; // diğer taraf
            public Vector3 Direction; // A'dan B'ye itme yönü
            public float Distance; // penetrasyon miktarı
        }

        private bool IsPhysicallyOverlapping(Collider other, out PenetrationDebug? debug)
        {
            debug = null;
            // Kendi tarafımızda yalnızca non-trigger gövde collider'larını kullan (yakınlaşma sensörleri hariç)
            var sources = (_selfBodyColliders != null && _selfBodyColliders.Length > 0) ? _selfBodyColliders : _selfColliders;
            if (sources == null || sources.Length == 0) return false;

            bool anyOverlap = false;
            
            // Hedef objede CrashableCollider var mı kontrol et
            bool hasCrashableMarker = other.GetComponent<CrashableCollider>() != null || 
                                      other.GetComponentInParent<CrashableCollider>() != null;

            foreach (var selfCol in sources)
            {
                if (selfCol == null || !selfCol.enabled) continue;
                
                // Önce bounds intersection kontrolü yap (hızlı ve her collider tipiyle çalışır)
                if (!selfCol.bounds.Intersects(other.bounds))
                {
                    continue; // Bounds bile çakışmıyorsa atla
                }
                
                // ComputePenetration dene (convex collider'lar için çalışır)
                // Non-convex MeshCollider'lar için false döner
                bool penetrationFound = false;
                float dist = 0f;
                Vector3 dir = Vector3.up;
                
                try
                {
                    penetrationFound = Physics.ComputePenetration(
                        selfCol, selfCol.transform.position, selfCol.transform.rotation,
                        other, other.transform.position, other.transform.rotation,
                        out dir, out dist);
                }
                catch (System.Exception)
                {
                    // Non-convex collider'lar hata fırlatabilir
                    penetrationFound = false;
                }
                
                if (penetrationFound && dist > minCrashPenetration)
                {
                    anyOverlap = true;
                    if (debugDraw)
                    {
                        Vector3 pointB = selfCol.bounds.ClosestPoint(other.bounds.center);
                        Vector3 pointA = pointB - dir * dist;
                        debug = new PenetrationDebug { PointA = pointA, PointB = pointB, Direction = dir, Distance = dist };
                    }
                    break;
                }
                // NOT: Bounds fallback kaldırıldı - false positive'lere neden oluyordu
                // MeshCollider olan obstacle'lara BoxCollider eklenmeli
            }

            return anyOverlap;
        }

        private void DrawDebugPenetration(PenetrationDebug data)
        {
            Color c = Color.red;
            Debug.DrawLine(data.PointA, data.PointB, c, 1.0f);
            Debug.DrawRay(data.PointA, data.Direction.normalized * data.Distance, Color.magenta, 1.0f);
        }

        /// <summary>
        /// Unity'nin <see cref="Collider.ClosestPoint"/> fonksiyonunun desteklemediği (ör. non-convex MeshCollider, TerrainCollider, WheelCollider) durumlarda
        /// hata almamak için güvenli bir yakın nokta hesabı yapar.
        /// </summary>
        private Vector3 GetCrashPoint(Collider col, Vector3 reference)
        {
            if (col == null) return reference;

            // Desteklenen basit tipler
            if (col is BoxCollider || col is SphereCollider || col is CapsuleCollider)
            {
                return col.ClosestPoint(reference);
            }

            if (col is MeshCollider mesh)
            {
                if (mesh.convex)
                {
                    return mesh.ClosestPoint(reference);
                }
                // Non-convex mesh: Physics.ClosestPoint desteklemez -> bounds fallback
                return mesh.bounds.ClosestPoint(reference);
            }

            // TerrainCollider, WheelCollider vb. için bounds tabanlı fallback
            return col.bounds.ClosestPoint(reference);
        }

        private void PlayCrashFeedback(Vector3 position)
        {
            AudioClip clipToPlay = crashSfx != null ? crashSfx : SfxLibrary.CrashClip;
            
            if (Systems.AudioManager.Instance != null)
            {
                Systems.AudioManager.Instance.PlaySFX(clipToPlay, 0.8f);
            }
            else if (crashSfx != null)
            {
                AudioSource.PlayClipAtPoint(clipToPlay, position);
            }

            // Play Announcer Line
            if (Systems.AnnouncerSystem.Instance != null)
            {
                Systems.AnnouncerSystem.Instance.PlayCrash();
            }

            // Play "Game Over" / Funny Crash Melody if configured
            var gameOverProfile = Systems.Audio.AudioContentManager.GetSelectedGameOverProfile();
            if (gameOverProfile != null && gameOverProfile.clip != null && Systems.AudioManager.Instance != null)
            {
                // Play slightly delayed or mixed
                Systems.AudioManager.Instance.PlaySFX(gameOverProfile.clip, 1.0f);
            }

            if (crashVfxPrefab != null)
            {
                ParticleSystem vfx = Instantiate(crashVfxPrefab, position + crashVfxOffset, Quaternion.identity);
                float lifetime = vfx.main.duration + vfx.main.startLifetime.constantMax + 0.5f;
                Destroy(vfx.gameObject, lifetime);
            }
            else
            {
                SimpleVfxUtility.PlayCrashSpark(position + crashVfxOffset);
            }

            cameraFollow?.TriggerCrashShake();
        }

        private System.Collections.IEnumerator PushbackRoutine()
        {
            // Stun sırasında ileri hız 0'a düşüyor; küçük bir geri itme hareketi ekleyelim.
            Transform t = scooter.transform;
            Vector3 start = t.position;
            Vector3 end = start + Vector3.back * Mathf.Max(0.01f, pushbackDistance);
            float dur = Mathf.Max(0.05f, pushbackDuration);
            float tNorm = 0f;

            // Easing: outQuad
            while (tNorm < 1f)
            {
                tNorm = Mathf.Min(1f, tNorm + Time.deltaTime / dur);
                float eased = 1f - (1f - tNorm) * (1f - tNorm);
                t.position = Vector3.Lerp(start, end, eased);
                yield return null;
            }

            _pushbackRoutine = null;
        }

        private void HandleShieldGrace()
        {
            if (shieldGraceDuration <= 0f)
            {
                return;
            }
            _shieldGraceUntil = Mathf.Max(_shieldGraceUntil, Time.time + shieldGraceDuration);
        }

        // Not: Multiplayer için önceki geçici setter'lar kaldırıldı; referanslar sahneden bulunuyor.

        private void RunContinuousProbe()
        {
            if (scooter == null) return;
            if (Time.time <= _shieldGraceUntil) return; // kalkan bağışıklığı aktifken tarama yok
            if (Time.time <= _startupGraceUntil) return; // başlangıç bağışıklığı aktifken tarama yok
            if (_selfBodyColliders == null || _selfBodyColliders.Length == 0) return;
            // Kaza sonrası stun ise isteğe bağlı: yine de kazayı tekrar saymak istemiyoruz.
            if (scooter.IsStunned) return;

            // Birleşik bounds oluştur
            Bounds combined = _selfBodyColliders[0].bounds;
            for (int i = 1; i < _selfBodyColliders.Length; i++)
            {
                combined.Encapsulate(_selfBodyColliders[i].bounds);
            }
            Vector3 size = combined.size * (1f + probeBoundsInflation);
            Vector3 center = combined.center;

            // Layer filtresini kullan: crashLayers mask'i ile Physics.OverlapBox
            Collider[] hits = Physics.OverlapBox(center, size * 0.5f, Quaternion.identity, crashLayers);
            if (hits == null || hits.Length == 0) return;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i];
                if (col == null || col.isTrigger && !allowTriggerCrash) continue;
                if (requireNonTriggerBody && col.isTrigger) continue;

                // CrashableCollider marker kontrolü - bu en önemli filtre
                bool hasMarkerOnSelf = col.GetComponent<CrashableCollider>() != null;
                bool hasMarkerOnParent = allowParentMarker && col.GetComponentInParent<CrashableCollider>() != null;
                if (!hasMarkerOnSelf && !hasMarkerOnParent) continue;

                // Penetrasyon doğrula (hafif bir maliyet ama güvenilir)
                if (!IsPhysicallyOverlapping(col, out var debug)) continue;

                // Cooldown
                if (col == _lastProbeCollider && Time.time < _lastProbeCrashTime + probeCrashCooldown) continue;

                _lastProbeCollider = col;
                _lastProbeCrashTime = Time.time;
                HandleCrash(col);
                break; // Tek crash yeterli bu taramada
            }
        }
        
        /// <summary>
        /// Skoru liderlik tablosuna kaydet
        /// </summary>
        private void SaveToLeaderboard()
        {
            try
            {
                // Skor ve distance bilgilerini al
                float distance = scooter != null ? scooter.DistanceTraveled : 0f;
                int score = scoreManager != null ? Mathf.RoundToInt(scoreManager.CurrentScore) : 0;
                int nearMisses = scoreManager != null ? scoreManager.NearMissCount : 0;
                
                Debug.LogError($"[CrashPenalty] Liderlik tablosuna kayıt: score={score}, distance={distance:F0}, nearMisses={nearMisses}");
                
                // LeaderboardManager'ı kontrol et veya oluştur
                ScooterGame.Systems.LeaderboardManager leaderboard = ScooterGame.Systems.LeaderboardManager.Instance;
                if (leaderboard == null)
                {
                    Debug.LogError("[CrashPenalty] LeaderboardManager oluşturuluyor...");
                    GameObject lmGO = new GameObject("LeaderboardManager");
                    Object.DontDestroyOnLoad(lmGO);
                    leaderboard = lmGO.AddComponent<ScooterGame.Systems.LeaderboardManager>();
                }
                
                // Oyuncu adını al
                string playerName = PlayerPrefs.GetString("PlayerName", "Oyuncu");
                
                // Kaydet
                bool isHighScore = leaderboard.AddScore(
                    playerName, score, Mathf.RoundToInt(distance), nearMisses);
                
                Debug.LogError($"[CrashPenalty] Liderlik tablosu kayıt tamamlandı. isHighScore={isHighScore}");
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[CrashPenalty] SaveToLeaderboard HATA: {ex.Message}\n{ex.StackTrace}");
            }
        }
    }
}

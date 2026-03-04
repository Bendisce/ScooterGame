using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

namespace ScooterGame.Memes
{
    /// <summary>
    /// Tek bir meme popup UI elementi.
    /// Sprite Sheet Animasyonu destekler — frame dizisini video gibi oynatır.
    /// Sprite sheet yoksa eski davranış: statik resim veya renkli kart + metin.
    /// Object pooling için tasarlanmıştır.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [RequireComponent(typeof(CanvasGroup))]
    public class MemePopupUI : MonoBehaviour
    {
        [Header("Bileşenler")]
        [SerializeField] private Image memeImage;
        [SerializeField] private TextMeshProUGUI memeText;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private CanvasGroup canvasGroup;
        
        [Header("Animasyon Ayarları")]
        [SerializeField] private float popInDuration = 0.15f;
        [SerializeField] private float overshootScale = 1.2f;
        [SerializeField] private float horizontalDrift = 40f;
        [SerializeField] private float verticalBounce = 10f;
        [SerializeField] private float rotationRange = 10f;
        [SerializeField] private float fadeOutDuration = 0.3f;
        [SerializeField] private float baseScale = 1.0f;
        
        [Header("Animasyonlu Meme Boyutu (Mobil Uyumlu)")]
        [SerializeField] private float animatedMaxWidth = 240f;
        [SerializeField] private float animatedMaxHeight = 240f;
        
        private RectTransform _rectTransform;
        private Vector2 _startPosition;
        private float _targetScale;
        private float _driftDirection;
        private float _rotationDirection;
        private float _displayDuration;
        private Coroutine _animationCoroutine;
        
        // Sprite sheet animasyonu
        private MemeSpriteAnimator _spriteAnimator;
        private bool _isAnimatedMeme;
        
        public bool IsActive { get; private set; }
        
        public event System.Action<MemePopupUI> OnAnimationComplete;
        
        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();
            
            if (memeImage == null)
                memeImage = GetComponentInChildren<Image>();
            
            // MemeSpriteAnimator ekle/bul
            _spriteAnimator = GetComponent<MemeSpriteAnimator>();
            if (_spriteAnimator == null && memeImage != null)
                _spriteAnimator = memeImage.gameObject.AddComponent<MemeSpriteAnimator>();
            
            // Metin popup için TextMeshProUGUI oluştur
            if (memeText == null)
            {
                memeText = GetComponentInChildren<TextMeshProUGUI>();
                if (memeText == null)
                {
                    GameObject textObj = new GameObject("MemeText");
                    textObj.transform.SetParent(transform, false);
                    RectTransform textRT = textObj.AddComponent<RectTransform>();
                    textRT.anchorMin = Vector2.zero;
                    textRT.anchorMax = Vector2.one;
                    textRT.offsetMin = new Vector2(10, 5);
                    textRT.offsetMax = new Vector2(-10, -5);
                    
                    memeText = textObj.AddComponent<TextMeshProUGUI>();
                    memeText.alignment = TextAlignmentOptions.Center;
                    memeText.fontStyle = FontStyles.Bold;
                    memeText.fontSize = 28;
                    memeText.color = Color.white;
                    memeText.enableWordWrapping = true;
                    memeText.overflowMode = TextOverflowModes.Ellipsis;
                    memeText.raycastTarget = false;
                }
            }
            
            // Background (text modu için)
            if (backgroundImage == null)
                backgroundImage = GetComponentInChildren<Image>(true);
        }
        
        /// <summary>
        /// Meme popup'ını başlatır.
        /// Animasyonlu meme → sprite sheet frame'lerini video gibi oynatır.
        /// Statik sprite → eski davranış (tek resim).
        /// Hiç görsel yok → renkli kart + metin.
        /// </summary>
        public void Show(MemeData meme, Vector2 spawnPosition)
        {
            if (meme == null)
            {
                Debug.LogWarning("[MemePopupUI] Geçersiz meme verisi!");
                return;
            }
            
            IsActive = true;
            gameObject.SetActive(true);
            _isAnimatedMeme = meme.IsAnimated;
            
            // Animatörü sıfırla
            if (_spriteAnimator != null)
                _spriteAnimator.Reset();
            
            if (_isAnimatedMeme)
            {
                // ═══ ANİMASYONLU MEME — Sprite Sheet ═══
                SetupAnimatedMeme(meme);
            }
            else if (meme.sprite != null)
            {
                // ═══ STATİK GÖRSEL ═══
                SetupStaticSpriteMeme(meme);
            }
            else
            {
                // ═══ METİN MODU (görsel yok) ═══
                SetupTextMeme(meme);
            }
            
            // Tüm popup'lar için aynı sabit boyut — mobil uyumlu
            _targetScale = baseScale;
            _driftDirection = Random.Range(-1f, 1f);
            _rotationDirection = Random.Range(-rotationRange, rotationRange);
            _displayDuration = meme.EffectiveDisplayDuration;
            _startPosition = spawnPosition;
            
            // Başlangıç durumu
            _rectTransform.anchoredPosition = _startPosition;
            _rectTransform.localScale = Vector3.zero;
            _rectTransform.localRotation = Quaternion.Euler(0f, 0f, _rotationDirection);
            canvasGroup.alpha = 1f;
            
            // Popup animasyonunu başlat
            if (_animationCoroutine != null)
                StopCoroutine(_animationCoroutine);
            _animationCoroutine = StartCoroutine(AnimationRoutine());
        }
        
        /// <summary>
        /// Popup'ı havuza geri döndürmek için sıfırlar.
        /// </summary>
        public void Hide()
        {
            IsActive = false;
            
            if (_animationCoroutine != null)
            {
                StopCoroutine(_animationCoroutine);
                _animationCoroutine = null;
            }
            
            if (_spriteAnimator != null)
                _spriteAnimator.Stop();
            
            gameObject.SetActive(false);
        }
        
        // ═══════════════════════════════════════════════════════════
        //  Meme Modu Kurulumları
        // ═══════════════════════════════════════════════════════════
        
        private void SetupAnimatedMeme(MemeData meme)
        {
            memeImage.enabled = true;
            memeImage.color = Color.white;
            if (memeText != null) memeText.gameObject.SetActive(false);
            
            // Frame dizisini al ve animasyonu başlat
            Sprite[] frames = meme.GetAnimationFrames();
            if (frames.Length > 0)
            {
                // İlk frame'den aspect ratio hesapla
                Sprite firstFrame = frames[0];
                float aspect = firstFrame.rect.width / firstFrame.rect.height;
                
                // Boyutu sınırla ama oranı koru
                float w, h;
                if (aspect >= 1f)
                {
                    w = animatedMaxWidth;
                    h = w / aspect;
                    if (h > animatedMaxHeight) { h = animatedMaxHeight; w = h * aspect; }
                }
                else
                {
                    h = animatedMaxHeight;
                    w = h * aspect;
                    if (w > animatedMaxWidth) { w = animatedMaxWidth; h = w / aspect; }
                }
                
                _rectTransform.sizeDelta = new Vector2(w, h);
                
                // İlk frame'i göster
                memeImage.sprite = firstFrame;
                
                // Animatörü başlat — her zaman loop, ses bitince manager durdurur
                if (_spriteAnimator != null)
                    _spriteAnimator.Play(frames, meme.frameRate, true);
            }
        }
        
        private void SetupStaticSpriteMeme(MemeData meme)
        {
            memeImage.enabled = true;
            memeImage.sprite = meme.sprite;
            memeImage.SetNativeSize();
            memeImage.color = Color.white;
            
            if (memeText != null) memeText.gameObject.SetActive(false);
            
            // Boyutu sınırla — telefonda görünür ama oyunu kapatmayacak boyut
            Vector2 size = _rectTransform.sizeDelta;
            float maxSize = 200f;
            if (size.x > maxSize || size.y > maxSize)
            {
                float ratio = Mathf.Min(maxSize / size.x, maxSize / size.y);
                _rectTransform.sizeDelta = size * ratio;
            }
            // Çok küçükse minimum boyuta getir
            float minSize = 100f;
            size = _rectTransform.sizeDelta;
            if (size.x < minSize && size.y < minSize)
            {
                float ratio = Mathf.Max(minSize / size.x, minSize / size.y);
                _rectTransform.sizeDelta = size * ratio;
            }
        }
        
        private void SetupTextMeme(MemeData meme)
        {
            if (memeText != null)
            {
                memeText.gameObject.SetActive(true);
                memeText.text = meme.memeName;
            }
            
            if (memeImage != null)
            {
                memeImage.enabled = true;
                memeImage.sprite = null;
                Color bgColor = Color.HSVToRGB(Random.Range(0f, 1f), 0.7f, 0.85f);
                bgColor.a = 0.92f;
                memeImage.color = bgColor;
            }
            
            float textWidth = Mathf.Clamp(meme.memeName.Length * 12f, 120f, 280f);
            _rectTransform.sizeDelta = new Vector2(textWidth, 55f);
        }
        
        // ═══════════════════════════════════════════════════════════
        //  Popup Animasyonu (Pop-in → Süzülme → Fade Out)
        // ═══════════════════════════════════════════════════════════
        
        private IEnumerator AnimationRoutine()
        {
            // AŞAMA 1: Elastik Pop-in
            float elapsed = 0f;
            
            while (elapsed < popInDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / popInDuration;
                float scale = EaseOutBack(t) * _targetScale;
                _rectTransform.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }
            
            _rectTransform.localScale = new Vector3(_targetScale, _targetScale, 1f);
            
            // AŞAMA 2: Ses bitene kadar görünür kal
            // MemePopupManager ses bitince anında durdurur.
            // Güvenlik timeout: displayDuration + 2 saniye.
            float maxWait = _displayDuration + 2f;
            float waited = 0f;
            
            while (waited < maxWait)
            {
                waited += Time.deltaTime;
                
                // Minimal hareket (canlı görünsün)
                float xOffset = Mathf.Sin(waited * 1.5f) * horizontalDrift * _driftDirection * 0.15f;
                float yOffset = Mathf.Sin(waited * 2f) * verticalBounce * 0.15f;
                _rectTransform.anchoredPosition = _startPosition + new Vector2(xOffset, yOffset);
                
                float rot = Mathf.Sin(waited * 1.2f) * _rotationDirection * 0.3f;
                _rectTransform.localRotation = Quaternion.Euler(0f, 0f, rot);
                
                yield return null;
            }
            
            // Güvenlik: manager durdurmazsa biz durduralım
            if (_spriteAnimator != null)
                _spriteAnimator.Stop();
            
            IsActive = false;
            gameObject.SetActive(false);
            OnAnimationComplete?.Invoke(this);
        }
        
        private float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }
    }
}

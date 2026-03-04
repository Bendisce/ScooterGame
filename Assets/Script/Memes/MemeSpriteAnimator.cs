using UnityEngine;
using UnityEngine.UI;

namespace ScooterGame.Memes
{
    /// <summary>
    /// Bir UI Image üzerinde sprite sheet animasyonu oynatır.
    /// MemePopupUI tarafından kullanılır — video benzeri meme efekti sağlar.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class MemeSpriteAnimator : MonoBehaviour
    {
        private Image _image;
        private Sprite[] _frames;
        private float _frameRate;
        private bool _loop;
        private bool _playing;
        
        private int _currentFrame;
        private float _timer;
        private float _frameDuration;
        
        /// <summary>Şu an çalıyor mu?</summary>
        public bool IsPlaying => _playing;
        
        /// <summary>Toplam frame sayısı</summary>
        public int FrameCount => _frames != null ? _frames.Length : 0;
        
        /// <summary>Mevcut frame indeksi</summary>
        public int CurrentFrameIndex => _currentFrame;
        
        private void Awake()
        {
            _image = GetComponent<Image>();
        }
        
        /// <summary>
        /// Animasyonu başlatır.
        /// </summary>
        /// <param name="frames">Sprite frame dizisi</param>
        /// <param name="frameRate">Saniyedeki frame sayısı (FPS)</param>
        /// <param name="loop">Döngüye alsın mı?</param>
        public void Play(Sprite[] frames, float frameRate = 10f, bool loop = true)
        {
            if (frames == null || frames.Length == 0)
            {
                Debug.LogWarning("[MemeSpriteAnimator] Frame dizisi boş!");
                return;
            }
            
            if (_image == null)
                _image = GetComponent<Image>();
            
            _frames = frames;
            _frameRate = Mathf.Max(1f, frameRate);
            _frameDuration = 1f / _frameRate;
            _loop = loop;
            _currentFrame = 0;
            _timer = 0f;
            _playing = true;
            
            // İlk frame'i göster
            ShowFrame(0);
        }
        
        /// <summary>
        /// Animasyonu durdurur.
        /// </summary>
        public void Stop()
        {
            _playing = false;
        }
        
        /// <summary>
        /// Animator'ı sıfırlar ve frame referanslarını temizler.
        /// </summary>
        public void Reset()
        {
            _playing = false;
            _frames = null;
            _currentFrame = 0;
            _timer = 0f;
        }
        
        private void Update()
        {
            if (!_playing || _frames == null || _frames.Length == 0)
                return;
            
            _timer += Time.deltaTime;
            
            if (_timer >= _frameDuration)
            {
                _timer -= _frameDuration;
                _currentFrame++;
                
                if (_currentFrame >= _frames.Length)
                {
                    if (_loop)
                    {
                        _currentFrame = 0;
                    }
                    else
                    {
                        _currentFrame = _frames.Length - 1;
                        _playing = false;
                        return;
                    }
                }
                
                ShowFrame(_currentFrame);
            }
        }
        
        private void ShowFrame(int index)
        {
            if (_image != null && _frames != null && index >= 0 && index < _frames.Length)
            {
                _image.sprite = _frames[index];
            }
        }
    }
}

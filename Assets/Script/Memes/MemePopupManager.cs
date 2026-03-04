using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ScooterGame.Shop;

namespace ScooterGame.Memes
{
    /// <summary>
    /// Meme popup sisteminin merkezi yöneticisi.
    /// - Ses Çalar (Shuffle Mode) YOKSA: Sahip olunan meme'lerden rastgele biri çalar
    /// - Ses Çalar (Shuffle Mode) VARSA: Playlist sırasıyla çalar
    /// Object pooling ile performanslı popup yönetimi sağlar.
    /// </summary>
    public class MemePopupManager : MonoBehaviour
    {
        public static MemePopupManager Instance { get; private set; }
        
        [Header("Varsayılan Meme")]
        [Tooltip("Oyun başlangıcında ücretsiz gelen meme")]
        [SerializeField] private MemeData defaultMeme;
        
        [Header("Pool Ayarları")]
        [Tooltip("Başlangıçta oluşturulacak popup sayısı")]
        [SerializeField] private int initialPoolSize = 10;
        
        [Header("Spawn Ayarları")]
        [Tooltip("Popup'ların çıkacağı ekran bölgesi (üst kısım - yolu kapatmaz)")]
        [SerializeField] private float spawnYPercent = 0.80f;
        [Tooltip("Yatay spawn aralığı (ekran genişliğinin yüzdesi)")]
        [SerializeField] private float spawnXRange = 0.6f;
        [Tooltip("Popup boyut çarpanı (küçültme için)")]
        [SerializeField] private float popupSizeMultiplier = 0.5f;
        
        [Header("Ses Ayarları")]
        [Tooltip("Meme seslerinin çalınacağı AudioSource")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private float volume = 0.8f;
        
        [Header("Cooldown")]
        [Tooltip("Meme'ler arası minimum süre (saniye)")]
        [SerializeField] private float memeCooldown = 1.5f;
        
        // Sahip olunan meme'ler
        private List<MemeData> _ownedMemes = new List<MemeData>();
        
        // Playlist (Ses Çalar modu için)
        private List<MemeData> _playlist = new List<MemeData>();
        private int _playlistIndex = 0;
        private bool _shuffleModeActive = false;
        
        // Object Pool
        private Canvas _canvas;
        private RectTransform _canvasRect;
        private readonly Queue<MemePopupUI> _pool = new Queue<MemePopupUI>();
        private readonly List<MemePopupUI> _activePopups = new List<MemePopupUI>();
        
        // Cooldown & Aktif meme takibi
        private float _lastMemeTime = -10f;
        private MemePopupUI _currentPopup;
        private bool _memeActive;
        private float _memeStartTime;
        private float _memeMaxDuration;
        
        // Random
        private int _lastMemeIndex = -1;
        private System.Random _random = new System.Random();
        
        public bool IsShuffleModeActive => _shuffleModeActive;
        public IReadOnlyList<MemeData> OwnedMemes => _ownedMemes;
        public IReadOnlyList<MemeData> Playlist => _playlist;
        
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            
            SetupCanvas();
            InitializePool();
            SetupAudioSource();
        }
        
        private void Start()
        {
            // Biraz bekle, ShopInventoryManager'ın yüklenmesini bekle
            Invoke(nameof(LoadOwnedMemes), 0.5f);
            
            // Event'lere abone ol
            if (ShopInventoryManager.Instance != null)
            {
                ShopInventoryManager.Instance.OnItemPurchased += HandleItemPurchased;
            }
        }
        
        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            
            if (ShopInventoryManager.Instance != null)
            {
                ShopInventoryManager.Instance.OnItemPurchased -= HandleItemPurchased;
            }
        }
        
        private void Update()
        {
            if (!_memeActive || _currentPopup == null) return;
            
            // Grace period: Play() gecikmesi için ilk 0.3 saniye atla
            if (Time.time - _memeStartTime < 0.3f) return;
            
            // Ses bitti mi?
            bool audioFinished = (audioSource == null || !audioSource.isPlaying);
            // Güvenlik: max süre aşıldı mı?
            bool timedOut = (Time.time - _memeStartTime > _memeMaxDuration);
            
            if (audioFinished || timedOut)
            {
                StopCurrentMeme();
            }
        }
        
        #region Public Methods
        
        /// <summary>
        /// Makas atıldığında çağrılır.
        /// </summary>
        public void TriggerMemePopup()
        {
            // Zaten bir meme oynatılıyorsa → atla (aynı anda tek meme)
            if (_memeActive)
                return;
            
            // Meme bitişi sonrası cooldown
            if (Time.time - _lastMemeTime < memeCooldown)
                return;
            
            // Meme seç
            MemeData meme = GetNextMeme();
            if (meme == null)
            {
                Debug.LogWarning("[MemePopupManager] Gösterilecek meme yok!");
                return;
            }
            
            // Önceki popup'ları temizle (güvenlik)
            HideAllActivePopups();
            
            // Popup göster
            ShowPopup(meme);
            
            // Ses çal
            PlayMemeSound(meme);
            
            // Durum güncelle
            _memeActive = true;
            _memeStartTime = Time.time;
            _memeMaxDuration = meme.EffectiveDisplayDuration + 1f;
        }
        
        /// <summary>
        /// Belirli bir meme'i gösterir (test için).
        /// </summary>
        public void TriggerSpecificMeme(string memeName)
        {
            if (_memeActive) return;
            
            MemeData meme = _ownedMemes.Find(m => m.memeName == memeName);
            if (meme != null)
            {
                HideAllActivePopups();
                ShowPopup(meme);
                PlayMemeSound(meme);
                _memeActive = true;
                _memeStartTime = Time.time;
                _memeMaxDuration = meme.EffectiveDisplayDuration + 1f;
            }
        }
        
        /// <summary>
        /// Playlist'e meme ekle (Ses Çalar modu için).
        /// </summary>
        public void AddToPlaylist(MemeData meme)
        {
            if (meme != null && !_playlist.Contains(meme))
            {
                _playlist.Add(meme);
                SavePlaylist();
                Debug.Log($"[MemePopupManager] Playlist'e eklendi: {meme.memeName}");
            }
        }
        
        /// <summary>
        /// Playlist'ten meme çıkar.
        /// </summary>
        public void RemoveFromPlaylist(MemeData meme)
        {
            if (_playlist.Remove(meme))
            {
                if (_playlistIndex >= _playlist.Count)
                {
                    _playlistIndex = 0;
                }
                SavePlaylist();
                Debug.Log($"[MemePopupManager] Playlist'ten çıkarıldı: {meme.memeName}");
            }
        }
        
        /// <summary>
        /// Playlist sırasını değiştir.
        /// </summary>
        public void ReorderPlaylist(int fromIndex, int toIndex)
        {
            if (fromIndex < 0 || fromIndex >= _playlist.Count) return;
            if (toIndex < 0 || toIndex >= _playlist.Count) return;
            
            var meme = _playlist[fromIndex];
            _playlist.RemoveAt(fromIndex);
            _playlist.Insert(toIndex, meme);
            SavePlaylist();
        }
        
        /// <summary>
        /// Meme'i runtime'da ekle.
        /// </summary>
        public void AddMeme(MemeData meme)
        {
            if (meme != null && !_ownedMemes.Contains(meme))
            {
                _ownedMemes.Add(meme);
            }
        }
        
        /// <summary>
        /// Sahip olunan meme'leri yeniden yükle.
        /// </summary>
        public void RefreshOwnedMemes()
        {
            LoadOwnedMemes();
        }
        
        #endregion
        
        #region Private Methods
        
        private void LoadOwnedMemes()
        {
            _ownedMemes.Clear();
            
            // Varsayılan meme'i ekle
            if (defaultMeme != null)
            {
                _ownedMemes.Add(defaultMeme);
            }
            
            // ShopInventoryManager'dan satın alınan meme'leri yükle
            var inventory = ShopInventoryManager.Instance;
            if (inventory == null)
            {
                Debug.LogWarning("[MemePopupManager] ShopInventoryManager bulunamadı!");
                LoadAllMemesAsFallback();
                return;
            }
            
            // Shuffle Mode kontrolü
            _shuffleModeActive = inventory.IsItemPurchased("shuffle_mode");
            
            // Tüm MemeData'ları Resources'tan yükle
            MemeData[] allMemes = Resources.LoadAll<MemeData>("Memes");
            
            // ShopCatalog'dan meme item'larını kontrol et
            ShopCatalog catalog = Resources.Load<ShopCatalog>("Shop/ShopCatalog");
            
            // ShopItemData → MemeData eşleştirmesi oluştur (memeData referansı ile)
            Dictionary<MemeData, ShopItemData> memeToShopItem = new Dictionary<MemeData, ShopItemData>();
            if (catalog != null)
            {
                foreach (var shopItem in catalog.MemeItems)
                {
                    if (shopItem != null && shopItem.memeData != null)
                    {
                        memeToShopItem[shopItem.memeData] = shopItem;
                    }
                }
            }
            
            foreach (MemeData meme in allMemes)
            {
                // Zaten eklendiyse atla
                if (_ownedMemes.Contains(meme)) continue;
                
                // 1) MemeData referansı ile ShopItemData'yı bul (en güvenilir)
                if (memeToShopItem.TryGetValue(meme, out ShopItemData linkedItem))
                {
                    if (inventory.IsItemPurchased(linkedItem.itemId))
                    {
                        _ownedMemes.Add(meme);
                        continue;
                    }
                    if (linkedItem.isDefaultUnlocked)
                    {
                        _ownedMemes.Add(meme);
                        continue;
                    }
                }
                
                // 2) Fallback: string ID eşleştirmesi (eski ve yeni format dene)
                string idOld = $"meme_{SanitizeId(meme.memeName)}";
                string idNew = $"meme_{SanitizeIdCompat(meme.memeName)}";
                
                if (inventory.IsItemPurchased(idOld) || inventory.IsItemPurchased(idNew))
                {
                    _ownedMemes.Add(meme);
                }
                else if (catalog != null)
                {
                    var shopItem = catalog.GetItemById(idOld) ?? catalog.GetItemById(idNew);
                    if (shopItem != null && shopItem.isDefaultUnlocked)
                    {
                        _ownedMemes.Add(meme);
                    }
                }
            }
            
            // Playlist'i yükle
            LoadPlaylist();
            
            Debug.Log($"[MemePopupManager] Yüklendi: {_ownedMemes.Count} meme, Shuffle Mode: {_shuffleModeActive}, Playlist: {_playlist.Count}");
        }
        
        private void LoadAllMemesAsFallback()
        {
            // Fallback: Tüm meme'leri yükle (development için)
            MemeData[] allMemes = Resources.LoadAll<MemeData>("Memes");
            foreach (MemeData meme in allMemes)
            {
                if (!_ownedMemes.Contains(meme))
                {
                    _ownedMemes.Add(meme);
                }
            }
            Debug.Log($"[MemePopupManager] Fallback: {_ownedMemes.Count} meme yüklendi");
        }
        
        private string SanitizeId(string name)
        {
            return name.ToLower()
                .Replace(" ", "_")
                .Replace("'", "")
                .Replace("\"", "")
                .Replace("(", "")
                .Replace(")", "");
        }
        
        /// <summary>
        /// MemeAutoGenerator ile uyumlu ID formatı.
        /// SanitizeFileName mantığını taklit eder: parantez/özel karakter korur, 50 karakter sınırı.
        /// </summary>
        private string SanitizeIdCompat(string name)
        {
            // System.IO.Path.GetInvalidFileNameChars() ile aynı temizleme
            char[] invalid = System.IO.Path.GetInvalidFileNameChars();
            foreach (char c in invalid)
            {
                name = name.Replace(c, '_');
            }
            if (name.Length > 50)
            {
                name = name.Substring(0, 50);
            }
            return name.ToLower().Replace(" ", "_");
        }
        
        private MemeData GetNextMeme()
        {
            if (_ownedMemes.Count == 0) return null;
            
            if (_shuffleModeActive && _playlist.Count > 0)
            {
                // Ses Çalar modu: Playlist sırasıyla
                MemeData meme = _playlist[_playlistIndex];
                _playlistIndex = (_playlistIndex + 1) % _playlist.Count;
                return meme;
            }
            else
            {
                // Normal mod: Rastgele
                return GetRandomMeme();
            }
        }
        
        private MemeData GetRandomMeme()
        {
            if (_ownedMemes.Count == 0) return null;
            if (_ownedMemes.Count == 1) return _ownedMemes[0];
            
            // Aynı meme'in art arda gelmesini engelle
            int index;
            int attempts = 0;
            do
            {
                index = _random.Next(_ownedMemes.Count);
                attempts++;
            } while (index == _lastMemeIndex && attempts < 5);
            
            _lastMemeIndex = index;
            return _ownedMemes[index];
        }
        
        private void HandleItemPurchased(string itemId)
        {
            // Shuffle Mode satın alındıysa
            if (itemId == "shuffle_mode")
            {
                _shuffleModeActive = true;
                Debug.Log("[MemePopupManager] Shuffle Mode aktif!");
                return;
            }
            
            // Meme satın alındıysa
            if (itemId.StartsWith("meme_"))
            {
                // Yeniden yükle
                LoadOwnedMemes();
            }
        }
        
        private void SavePlaylist()
        {
            // Playlist'i PlayerPrefs'e kaydet
            List<string> memeNames = new List<string>();
            foreach (var meme in _playlist)
            {
                memeNames.Add(meme.memeName);
            }
            string json = JsonUtility.ToJson(new PlaylistData { memeNames = memeNames.ToArray() });
            PlayerPrefs.SetString("MemePlaylist", json);
            PlayerPrefs.Save();
        }
        
        private void LoadPlaylist()
        {
            _playlist.Clear();
            
            string json = PlayerPrefs.GetString("MemePlaylist", "");
            if (string.IsNullOrEmpty(json)) return;
            
            try
            {
                PlaylistData data = JsonUtility.FromJson<PlaylistData>(json);
                if (data.memeNames != null)
                {
                    foreach (string name in data.memeNames)
                    {
                        MemeData meme = _ownedMemes.Find(m => m.memeName == name);
                        if (meme != null)
                        {
                            _playlist.Add(meme);
                        }
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[MemePopupManager] Playlist yüklenemedi: {e.Message}");
            }
        }
        
        [System.Serializable]
        private class PlaylistData
        {
            public string[] memeNames;
        }
        
        #endregion
        
        #region UI & Pool
        
        private void SetupCanvas()
        {
            _canvas = GetComponentInChildren<Canvas>();
            
            if (_canvas == null)
            {
                GameObject canvasObj = new GameObject("MemePopupCanvas");
                canvasObj.transform.SetParent(transform);
                
                _canvas = canvasObj.AddComponent<Canvas>();
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _canvas.sortingOrder = 90;
                
                // Mobil uyumlu CanvasScaler — ekran boyutuna göre ölçekle
                CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080f, 1920f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
                
                canvasObj.AddComponent<GraphicRaycaster>();
            }
            
            _canvasRect = _canvas.GetComponent<RectTransform>();
        }
        
        private void InitializePool()
        {
            for (int i = 0; i < initialPoolSize; i++)
            {
                MemePopupUI popup = CreatePopup();
                popup.gameObject.SetActive(false);
                _pool.Enqueue(popup);
            }
        }
        
        private MemePopupUI CreatePopup()
        {
            GameObject popupObj = new GameObject("MemePopup");
            popupObj.transform.SetParent(_canvas.transform, false);
            
            RectTransform rect = popupObj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(120f, 120f);
            
            Image image = popupObj.AddComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            
            // Sprite sheet animasyonu için animator ekle
            popupObj.AddComponent<MemeSpriteAnimator>();
            
            CanvasGroup canvasGroup = popupObj.AddComponent<CanvasGroup>();
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
            
            MemePopupUI popup = popupObj.AddComponent<MemePopupUI>();
            popup.OnAnimationComplete += ReturnToPool;
            
            return popup;
        }
        
        private void SetupAudioSource()
        {
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
                if (audioSource == null)
                {
                    audioSource = gameObject.AddComponent<AudioSource>();
                }
            }
            
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
        }
        
        private void ShowPopup(MemeData meme)
        {
            MemePopupUI popup = GetFromPool();
            Vector2 spawnPos = CalculateSpawnPosition();
            
            popup.Show(meme, spawnPos);
            _activePopups.Add(popup);
            _currentPopup = popup;
        }
        
        private Vector2 CalculateSpawnPosition()
        {
            float screenWidth = _canvasRect.rect.width;
            float screenHeight = _canvasRect.rect.height;
            
            float y = -screenHeight * (1f - spawnYPercent);
            float xRange = screenWidth * spawnXRange * 0.5f;
            float x = Random.Range(-xRange, xRange);
            
            return new Vector2(x, y);
        }
        
        private void PlayMemeSound(MemeData meme)
        {
            if (meme.audioClip != null && audioSource != null)
            {
                // Önceki sesi durdur
                audioSource.Stop();
                
                // Ayarlardan meme sesi seviyesi + klip bazlı normalizasyon
                float memeVolume = ScooterGame.UI.SettingsUIController.MemeVolume;
                float finalVolume = memeVolume * meme.volumeMultiplier;
                audioSource.pitch = Random.Range(0.95f, 1.05f);
                audioSource.clip = meme.audioClip;
                audioSource.volume = finalVolume;
                audioSource.Play();
            }
        }
        
        private MemePopupUI GetFromPool()
        {
            if (_pool.Count > 0)
            {
                return _pool.Dequeue();
            }
            return CreatePopup();
        }
        
        private void ReturnToPool(MemePopupUI popup)
        {
            _activePopups.Remove(popup);
            popup.Hide();
            _pool.Enqueue(popup);
            
            // Mevcut popup'sa durumu temizle
            if (_currentPopup == popup)
            {
                _currentPopup = null;
                _memeActive = false;
                _lastMemeTime = Time.time;
                if (audioSource != null && audioSource.isPlaying)
                    audioSource.Stop();
            }
        }
        
        /// <summary>
        /// Mevcut meme'i anında durdurur (ses + popup).
        /// </summary>
        private void StopCurrentMeme()
        {
            _memeActive = false;
            _lastMemeTime = Time.time;
            
            // Sesi durdur
            if (audioSource != null)
            {
                audioSource.Stop();
                audioSource.clip = null;
            }
            
            // Popup'ı kaldır
            if (_currentPopup != null)
            {
                _activePopups.Remove(_currentPopup);
                _currentPopup.Hide();
                _pool.Enqueue(_currentPopup);
                _currentPopup = null;
            }
        }
        
        /// <summary>
        /// Tüm aktif popup'ları havuza geri döndürür.
        /// </summary>
        private void HideAllActivePopups()
        {
            for (int i = _activePopups.Count - 1; i >= 0; i--)
            {
                var popup = _activePopups[i];
                popup.Hide();
                _pool.Enqueue(popup);
            }
            _activePopups.Clear();
            _currentPopup = null;
        }
        
        #endregion
    }
}

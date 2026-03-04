using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScooterGame.Shop
{
    /// <summary>
    /// Oyun içi ses yönetimi - mağazadan satın alınan sesler burada kullanılır
    /// </summary>
    public class GameSoundManager : MonoBehaviour
    {
        public static GameSoundManager Instance { get; private set; }
        
        [Header("Referanslar")]
        [SerializeField] private ShopCatalog shopCatalog;
        [SerializeField] private AudioSource sfxAudioSource;
        [SerializeField] private AudioSource engineAudioSource;
        
        [Header("Varsayılan Sesler")]
        [SerializeField] private AudioClip defaultScissorSound;
        [SerializeField] private AudioClip defaultEngineSound;
        [SerializeField] private AudioClip defaultHornSound;
        
        // Şu an aktif sesler
        private AudioClip _currentScissorSound;
        private AudioClip _currentEngineSound;
        private AudioClip _currentHornSound;
        
        // Shuffle mode için sahip olunan sesler listesi
        private List<AudioClip> _ownedVoiceSounds = new List<AudioClip>();
        private bool _shuffleModeActive = false;
        private System.Random _random = new System.Random();
        
        // Makas sesi cooldown
        private float _lastScissorSoundTime = -100f;
        private float _lastScissorSoundLength = 0f;
        
        public event Action<ShopItemType> OnSoundChanged;
        public bool IsShuffleModeActive => _shuffleModeActive;
        
        public AudioClip CurrentScissorSound => _currentScissorSound ?? defaultScissorSound;
        public AudioClip CurrentEngineSound => _currentEngineSound ?? defaultEngineSound;
        public AudioClip CurrentHornSound => _currentHornSound ?? defaultHornSound;
        
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            // ShopCatalog'u Resources'tan yükle
            if (shopCatalog == null)
            {
                shopCatalog = Resources.Load<ShopCatalog>("Shop/ShopCatalog");
                if (shopCatalog != null)
                {
                    Debug.Log("[GameSoundManager] ShopCatalog Resources'tan yüklendi.");
                }
            }
            
            // AudioSource'ları oluştur
            if (sfxAudioSource == null)
            {
                sfxAudioSource = gameObject.AddComponent<AudioSource>();
                sfxAudioSource.playOnAwake = false;
            }
            
            if (engineAudioSource == null)
            {
                engineAudioSource = gameObject.AddComponent<AudioSource>();
                engineAudioSource.playOnAwake = false;
                engineAudioSource.loop = true;
            }
            
            // Awake'te ShopInventoryManager hazır olmayabilir, Start'ta tekrar dene
        }
        
        private void Start()
        {
            // ShopCatalog'u Resources'tan yükle (Awake'te yüklenememiş olabilir)
            if (shopCatalog == null)
            {
                shopCatalog = Resources.Load<ShopCatalog>("Shop/ShopCatalog");
            }
            
            // Envanter değişikliklerini dinle
            if (ShopInventoryManager.Instance != null)
            {
                ShopInventoryManager.Instance.OnItemEquipped += HandleItemEquipped;
                
                // Sesleri yükle (artık ShopInventoryManager hazır)
                LoadEquippedSounds();
            }
            else
            {
                Debug.LogWarning("[GameSoundManager] ShopInventoryManager.Instance null - sesler yüklenemedi!");
            }
        }
        
        private void OnDestroy()
        {
            if (ShopInventoryManager.Instance != null)
            {
                ShopInventoryManager.Instance.OnItemEquipped -= HandleItemEquipped;
            }
        }
        
        /// <summary>
        /// Kuşanılan sesleri yükle
        /// </summary>
        public void LoadEquippedSounds()
        {
            if (shopCatalog == null || ShopInventoryManager.Instance == null) 
            {
                Debug.LogWarning("[GameSoundManager] shopCatalog veya ShopInventoryManager null!");
                return;
            }
            
            // Shuffle mode kontrolü
            _shuffleModeActive = ShopInventoryManager.Instance.IsItemPurchased("shuffle_mode");
            
            // Sahip olunan tüm VoiceSound'ları yükle (shuffle mode için)
            LoadOwnedVoiceSounds();
            
            // Makas sesi
            string scissorId = ShopInventoryManager.Instance.GetEquippedItem(ShopItemType.ScissorSound);
            var scissorItem = shopCatalog.GetItemById(scissorId);
            _currentScissorSound = scissorItem?.GetAudioClip() ?? defaultScissorSound;
            Debug.Log($"[GameSoundManager] Makas sesi: {scissorId} -> {(_currentScissorSound != null ? _currentScissorSound.name : "null")}");
            
            // Motor sesi
            string engineId = ShopInventoryManager.Instance.GetEquippedItem(ShopItemType.EngineSound);
            var engineItem = shopCatalog.GetItemById(engineId);
            _currentEngineSound = engineItem?.GetAudioClip() ?? defaultEngineSound;
            Debug.Log($"[GameSoundManager] Motor sesi: {engineId} -> {(_currentEngineSound != null ? _currentEngineSound.name : "null")}");
            
            // Korna sesi
            string hornId = ShopInventoryManager.Instance.GetEquippedItem(ShopItemType.HornSound);
            var hornItem = shopCatalog.GetItemById(hornId);
            _currentHornSound = hornItem?.GetAudioClip() ?? defaultHornSound;
            Debug.Log($"[GameSoundManager] Korna sesi: {hornId} -> {(_currentHornSound != null ? _currentHornSound.name : "null")}");
            
            Debug.Log($"[GameSoundManager] Sesler yüklendi. Shuffle mode: {_shuffleModeActive}, Sahip olunan ses sayısı: {_ownedVoiceSounds.Count}");
        }
        
        /// <summary>
        /// Sahip olunan tüm VoiceSound'ları yükle
        /// </summary>
        private void LoadOwnedVoiceSounds()
        {
            _ownedVoiceSounds.Clear();
            
            if (shopCatalog == null || ShopInventoryManager.Instance == null) return;
            
            foreach (var item in shopCatalog.GetAllItems())
            {
                if (item.itemType == ShopItemType.VoiceSound && 
                    ShopInventoryManager.Instance.IsItemPurchased(item.itemId))
                {
                    var clip = item.GetAudioClip();
                    if (clip != null)
                    {
                        _ownedVoiceSounds.Add(clip);
                    }
                }
            }
        }
        
        /// <summary>
        /// Shuffle moddan rastgele bir ses döndür
        /// </summary>
        private AudioClip GetRandomOwnedSound()
        {
            if (_ownedVoiceSounds.Count == 0) return CurrentScissorSound;
            
            int index = _random.Next(_ownedVoiceSounds.Count);
            return _ownedVoiceSounds[index];
        }
        
        private void HandleItemEquipped(ShopItemType type, string itemId)
        {
            if (shopCatalog == null) return;
            
            var item = shopCatalog.GetItemById(itemId);
            if (item == null) 
            {
                Debug.LogWarning($"[GameSoundManager] Item bulunamadı: {itemId}");
                return;
            }
            
            var clip = item.GetAudioClip();
            Debug.Log($"[GameSoundManager] Item kuşanıldı: {itemId}, clip: {(clip != null ? clip.name : "null")}");
            
            switch (type)
            {
                case ShopItemType.ScissorSound:
                    _currentScissorSound = clip ?? defaultScissorSound;
                    break;
                case ShopItemType.EngineSound:
                    _currentEngineSound = clip ?? defaultEngineSound;
                    break;
                case ShopItemType.HornSound:
                    _currentHornSound = clip ?? defaultHornSound;
                    break;
                case ShopItemType.ShuffleMode:
                    _shuffleModeActive = true;
                    LoadOwnedVoiceSounds();
                    Debug.Log($"[GameSoundManager] Shuffle mode aktif! Sahip olunan ses sayısı: {_ownedVoiceSounds.Count}");
                    break;
            }
            
            OnSoundChanged?.Invoke(type);
        }
        
        #region Ses Çalma
        
        /// <summary>
        /// Makas sesini çal - ses bitene kadar + 1.5 saniye cooldown
        /// Shuffle mode aktifse rastgele ses çalar
        /// </summary>
        public void PlayScissorSound()
        {
            // Ses hala çalıyorsa veya cooldown aktifse çalma
            float timeSinceLastSound = Time.time - _lastScissorSoundTime;
            float requiredCooldown = _lastScissorSoundLength + 1.5f; // Ses uzunluğu + 1.5 saniye
            
            if (timeSinceLastSound < requiredCooldown)
            {
                Debug.Log($"[GameSoundManager] Makas sesi cooldown aktif. Kalan: {requiredCooldown - timeSinceLastSound:F1}s");
                return;
            }
            
            // Shuffle mode aktifse rastgele ses seç
            AudioClip clipToPlay;
            if (_shuffleModeActive && _ownedVoiceSounds.Count > 0)
            {
                clipToPlay = GetRandomOwnedSound();
                Debug.Log($"[GameSoundManager] Shuffle mode - Rastgele ses seçildi: {clipToPlay.name}");
            }
            else
            {
                clipToPlay = CurrentScissorSound;
            }
            
            if (clipToPlay == null)
            {
                Debug.LogWarning("[GameSoundManager] Çalınacak ses NULL!");
                return;
            }
            
            _lastScissorSoundTime = Time.time;
            _lastScissorSoundLength = clipToPlay.length;
            
            Debug.Log($"[GameSoundManager] Makas sesi çalınıyor: {clipToPlay.name} (uzunluk: {_lastScissorSoundLength:F1}s)");
            PlaySfx(clipToPlay);
        }
        
        /// <summary>
        /// Korna sesini çal
        /// </summary>
        public void PlayHornSound()
        {
            PlaySfx(CurrentHornSound);
        }
        
        /// <summary>
        /// Motor sesini başlat
        /// </summary>
        public void StartEngineSound()
        {
            if (engineAudioSource == null || CurrentEngineSound == null) return;
            
            engineAudioSource.clip = CurrentEngineSound;
            engineAudioSource.loop = true;
            engineAudioSource.Play();
        }
        
        /// <summary>
        /// Motor sesini durdur
        /// </summary>
        public void StopEngineSound()
        {
            if (engineAudioSource != null && engineAudioSource.isPlaying)
            {
                engineAudioSource.Stop();
            }
        }
        
        /// <summary>
        /// Motor ses tonunu ayarla (hız bazlı)
        /// </summary>
        public void SetEnginePitch(float pitch)
        {
            if (engineAudioSource != null)
            {
                engineAudioSource.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            }
        }
        
        /// <summary>
        /// Genel SFX çal
        /// </summary>
        public void PlaySfx(AudioClip clip, float volume = 1f)
        {
            Debug.Log($"[GameSoundManager] PlaySfx: sfxAudioSource={sfxAudioSource != null}, clip={clip?.name ?? "NULL"}");
            if (sfxAudioSource != null && clip != null)
            {
                sfxAudioSource.PlayOneShot(clip, volume);
                Debug.Log($"[GameSoundManager] SES ÇALINIYOR: {clip.name}");
            }
        }
        
        /// <summary>
        /// Belirli bir ses önizlemesi çal
        /// </summary>
        public void PreviewSound(ShopItemData item)
        {
            var clip = item?.GetAudioClip();
            if (clip != null)
            {
                PlaySfx(clip);
            }
        }
        
        #endregion
    }
}

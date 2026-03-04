using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

namespace ScooterGame.Systems
{
    /// <summary>
    /// Liderlik tablosu UI kontrolcüsü
    /// </summary>
    public class LeaderboardUI : MonoBehaviour
    {
        public static LeaderboardUI Instance { get; private set; }
        
        [Header("UI Referansları")]
        [SerializeField] private GameObject leaderboardPanel;
        [SerializeField] private Transform entriesContainer;
        [SerializeField] private GameObject entryPrefab;
        [SerializeField] private Button closeButton;
        
        private List<GameObject> _entryObjects = new List<GameObject>();
        private bool _initialized = false;
        
        // Unity objesinin gerçekten geçerli olup olmadığını kontrol et
        // Unity'nin "fake null" durumunu güvenli şekilde kontrol eder
        private bool IsValidUnityObject(Object obj)
        {
            // Önce C# null kontrolü (referans null mı?)
            if (object.ReferenceEquals(obj, null)) return false;
            
            try
            {
                // Unity'nin == operator override'ını kullanarak "fake null" kontrolü
                // Destroyed objeler için Unity == null döner
                if (obj == null) return false;
                
                // Ek güvenlik: name property'sine erişmeyi dene
                // Bu destroyed objeler için exception fırlatır
                var testName = obj.name;
                return true;
            }
            catch (System.Exception)
            {
                return false;
            }
        }
        
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            
            // Awake'te hemen initialize et
            Initialize();
        }
        
        private void Start()
        {
            // Start'ta da çağır (Awake'te yapılamadıysa)
            Initialize();
        }
        
        private void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            
            // Serialized referansları kontrol et - bozuksa temizle
            if (!IsValidUnityObject(leaderboardPanel))
            {
                leaderboardPanel = null;
            }
            
            if (!IsValidUnityObject(entriesContainer))
            {
                entriesContainer = null;
            }
            
            if (!IsValidUnityObject(closeButton))
            {
                closeButton = null;
            }
            
            // Panel veya container yoksa oluştur
            if (leaderboardPanel == null || entriesContainer == null)
            {
                CreateLeaderboardUI();
            }
            
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(Hide);
            }
            
            // Panel varsa gizle
            if (IsValidUnityObject(leaderboardPanel))
            {
                leaderboardPanel.SetActive(false);
            }
        }
        
        /// <summary>
        /// Liderlik tablosu UI'sini oluştur
        /// </summary>
        private void CreateLeaderboardUI()
        {
            Debug.Log("[LeaderboardUI] CreateLeaderboardUI başlıyor...");
            
            // Önce eski paneli temizle
            if (IsValidUnityObject(leaderboardPanel))
            {
                Destroy(leaderboardPanel);
            }
            leaderboardPanel = null;
            entriesContainer = null;
            closeButton = null;
            
            // Ana canvas'ı bul veya oluştur
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasGO = new GameObject("LeaderboardCanvas");
                canvas = canvasGO.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 100;
                canvasGO.AddComponent<CanvasScaler>();
                canvasGO.AddComponent<GraphicRaycaster>();
            }
            
            // Panel oluştur
            leaderboardPanel = new GameObject("LeaderboardPanel");
            leaderboardPanel.transform.SetParent(canvas.transform, false);
            
            RectTransform panelRect = leaderboardPanel.AddComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            
            // Arka plan
            Image bg = leaderboardPanel.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.9f);
            
            // İçerik container
            GameObject content = new GameObject("Content");
            content.transform.SetParent(leaderboardPanel.transform, false);
            RectTransform contentRect = content.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0.15f, 0.1f);
            contentRect.anchorMax = new Vector2(0.85f, 0.9f);
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;
            
            Image contentBg = content.AddComponent<Image>();
            contentBg.color = new Color(0.1f, 0.1f, 0.15f, 1f);
            
            // Başlık
            GameObject titleGO = new GameObject("Title");
            titleGO.transform.SetParent(content.transform, false);
            RectTransform titleRect = titleGO.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0, 0.85f);
            titleRect.anchorMax = new Vector2(1, 1f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;
            
            TextMeshProUGUI titleText = titleGO.AddComponent<TextMeshProUGUI>();
            titleText.text = "LIDERLIK TABLOSU";
            titleText.fontSize = 36;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = Color.yellow;
            
            // Entries container - ÖNEMLİ: Bu referansı mutlaka set et
            GameObject entriesGO = new GameObject("entriesContainer");
            entriesGO.transform.SetParent(content.transform, false);
            entriesContainer = entriesGO.transform;
            
            RectTransform entriesRect = entriesGO.AddComponent<RectTransform>();
            entriesRect.anchorMin = new Vector2(0.05f, 0.15f);
            entriesRect.anchorMax = new Vector2(0.95f, 0.82f);
            entriesRect.offsetMin = Vector2.zero;
            entriesRect.offsetMax = Vector2.zero;
            
            VerticalLayoutGroup layout = entriesGO.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8;
            layout.childControlHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            
            // ContentSizeFitter ekle
            ContentSizeFitter fitter = entriesGO.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            
            // Kapat butonu
            GameObject closeGO = new GameObject("CloseButton");
            closeGO.transform.SetParent(content.transform, false);
            RectTransform closeRect = closeGO.AddComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(0.3f, 0.02f);
            closeRect.anchorMax = new Vector2(0.7f, 0.12f);
            closeRect.offsetMin = Vector2.zero;
            closeRect.offsetMax = Vector2.zero;
            
            Image closeBg = closeGO.AddComponent<Image>();
            closeBg.color = new Color(0.8f, 0.2f, 0.2f, 1f);
            
            closeButton = closeGO.AddComponent<Button>();
            closeButton.targetGraphic = closeBg;
            closeButton.onClick.AddListener(Hide);
            
            GameObject closeTextGO = new GameObject("Text");
            closeTextGO.transform.SetParent(closeGO.transform, false);
            RectTransform closeTextRect = closeTextGO.AddComponent<RectTransform>();
            closeTextRect.anchorMin = Vector2.zero;
            closeTextRect.anchorMax = Vector2.one;
            closeTextRect.offsetMin = Vector2.zero;
            closeTextRect.offsetMax = Vector2.zero;
            
            TextMeshProUGUI closeText = closeTextGO.AddComponent<TextMeshProUGUI>();
            closeText.text = "KAPAT";
            closeText.fontSize = 24;
            closeText.alignment = TextAlignmentOptions.Center;
            closeText.color = Color.white;
            
            Debug.Log($"[LeaderboardUI] CreateLeaderboardUI tamamlandı. Panel: {(leaderboardPanel != null ? leaderboardPanel.name : "null")}, Container: {(entriesContainer != null ? entriesContainer.name : "null")}");
        }
        
        /// <summary>
        /// Liderlik tablosunu göster
        /// </summary>
        public void Show()
        {
            Debug.Log("[LeaderboardUI] Show() çağrıldı");
            
            // Panel referansı bozuksa temizle
            if (!IsValidUnityObject(leaderboardPanel))
            {
                leaderboardPanel = null;
                entriesContainer = null;
                closeButton = null;
            }
            
            if (!IsValidUnityObject(entriesContainer))
            {
                entriesContainer = null;
            }
            
            // Panel veya container yoksa oluştur
            if (leaderboardPanel == null || entriesContainer == null)
            {
                CreateLeaderboardUI();
            }
            
            if (!IsValidUnityObject(leaderboardPanel))
            {
                Debug.LogError("[LeaderboardUI] Panel oluşturulamadı!");
                return;
            }
            
            Debug.Log("[LeaderboardUI] Liderlik tablosu açılıyor...");
            leaderboardPanel.SetActive(true);
            RefreshEntries();
        }
        
        /// <summary>
        /// Liderlik tablosunu gizle
        /// </summary>
        public void Hide()
        {
            Debug.Log("[LeaderboardUI] Hide() çağrıldı");
            
            if (IsValidUnityObject(leaderboardPanel))
            {
                leaderboardPanel.SetActive(false);
                Debug.Log("[LeaderboardUI] Panel kapatıldı");
            }
        }
        
        /// <summary>
        /// Kayıtları yenile
        /// </summary>
        private void RefreshEntries()
        {
            Debug.Log("[LeaderboardUI] RefreshEntries başlıyor...");
            
            // Eski kayıtları temizle
            foreach (var obj in _entryObjects)
            {
                if (IsValidUnityObject(obj)) 
                {
                    Destroy(obj);
                }
            }
            _entryObjects.Clear();
            
            // entriesContainer geçerli mi kontrol et
            if (!IsValidUnityObject(entriesContainer))
            {
                entriesContainer = null;
                Debug.LogWarning("[LeaderboardUI] entriesContainer geçersiz, yeniden oluşturuluyor...");
                CreateLeaderboardUI();
                
                if (IsValidUnityObject(leaderboardPanel))
                {
                    leaderboardPanel.SetActive(true);
                }
                
                // Hala geçersiz ise çık
                if (!IsValidUnityObject(entriesContainer))
                {
                    Debug.LogError("[LeaderboardUI] KRITIK HATA: CreateLeaderboardUI çağrıldı ama entriesContainer hala geçersiz!");
                    return;
                }
            }
            
            if (LeaderboardManager.Instance == null)
            {
                // LeaderboardManager oluştur
                GameObject lmGO = new GameObject("LeaderboardManager");
                DontDestroyOnLoad(lmGO);
                lmGO.AddComponent<LeaderboardManager>();
            }
            
            var entries = LeaderboardManager.Instance.GetEntries();
            
            Debug.Log($"[LeaderboardUI] RefreshEntries: {entries.Count} kayıt bulundu, container: {(IsValidUnityObject(entriesContainer) ? entriesContainer.name : "GEÇERSİZ")}");
            
            if (entries.Count == 0)
            {
                CreateEntryRow(-1, "Henüz kayıt yok", 0, 0, 0, "");
                return;
            }
            
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                Debug.Log($"[LeaderboardUI] Kayıt {i+1}: {entry.playerName} - {entry.score} puan");
                CreateEntryRow(i + 1, entry.playerName, entry.score, entry.distance, entry.nearMisses, entry.date);
            }
        }
        
        /// <summary>
        /// Kayıt satırı oluştur
        /// </summary>
        private void CreateEntryRow(int rank, string name, int score, int distance, int nearMisses, string date)
        {
            if (!IsValidUnityObject(entriesContainer))
            {
                Debug.LogError($"[LeaderboardUI] CreateEntryRow: entriesContainer NULL! Rank: {rank}");
                return;
            }
            
            GameObject row = new GameObject($"Entry_{rank}");
            row.transform.SetParent(entriesContainer, false);
            Debug.Log($"[LeaderboardUI] Satir olusturuldu: Entry_{rank}, Parent: {entriesContainer.name}");
            
            RectTransform rowRect = row.AddComponent<RectTransform>();
            rowRect.sizeDelta = new Vector2(0, 50);
            
            Image rowBg = row.AddComponent<Image>();
            
            // Sıralamaya göre renk
            if (rank == 1)
                rowBg.color = new Color(1f, 0.84f, 0f, 0.3f); // Altın
            else if (rank == 2)
                rowBg.color = new Color(0.75f, 0.75f, 0.75f, 0.3f); // Gümüş
            else if (rank == 3)
                rowBg.color = new Color(0.8f, 0.5f, 0.2f, 0.3f); // Bronz
            else
                rowBg.color = new Color(0.2f, 0.2f, 0.3f, 0.5f);
            
            HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10;
            layout.padding = new RectOffset(10, 10, 5, 5);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlHeight = false;
            layout.childControlWidth = false;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = false;
            
            // Sıralama
            if (rank > 0)
            {
                string rankText = rank switch
                {
                    1 => "1.",
                    2 => "2.",
                    3 => "3.",
                    _ => $"{rank}."
                };
                CreateTextElement(row.transform, rankText, 60, 24, TextAlignmentOptions.Center);
                CreateTextElement(row.transform, name, 200, 20, TextAlignmentOptions.Left);
                CreateTextElement(row.transform, $"{score:N0}", 120, 22, TextAlignmentOptions.Right, Color.yellow);
                CreateTextElement(row.transform, $"{distance}m", 100, 18, TextAlignmentOptions.Right, Color.cyan);
                CreateTextElement(row.transform, $"x{nearMisses}", 80, 18, TextAlignmentOptions.Right, Color.green);
                CreateTextElement(row.transform, date, 100, 16, TextAlignmentOptions.Right, Color.gray);
            }
            else
            {
                CreateTextElement(row.transform, name, 400, 24, TextAlignmentOptions.Center, Color.gray);
            }
            
            _entryObjects.Add(row);
        }
        
        private void CreateTextElement(Transform parent, string text, float width, float fontSize, 
            TextAlignmentOptions alignment, Color? color = null)
        {
            GameObject textGO = new GameObject("Text");
            textGO.transform.SetParent(parent, false);
            
            RectTransform rect = textGO.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(width, 40);
            
            TextMeshProUGUI tmp = textGO.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = color ?? Color.white;
        }
    }
}

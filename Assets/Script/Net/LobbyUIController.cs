using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using TMPro;

namespace ScooterGame.Net
{
    /// <summary>
    /// Basit çevrimiçi lobi arayüzü: Host / Join, oda adı, oyuncu listesi, Host oyunu başlat.
    /// Bu script UI_MainMenu sahnesindeki bir Panel'e eklenmeli.
    /// </summary>
    public class LobbyUIController : MonoBehaviour
    {
        [Header("Referanslar")]
        [SerializeField] private GameObject lobbyRoot;
        [SerializeField] private TMP_InputField roomNameInput;
        [SerializeField] private TMP_Text playersLabel;
        [SerializeField] private GameObject startGameButton; // sadece host görünür
        [SerializeField] private GameObject readyButton; // host olmayan oyuncu hazır durumu
        [SerializeField] private TMP_Text statusLabel; // durum (bekleniyor vs)
        [SerializeField] private RectTransform roomsScrollContent; // oda listesi content

        private NetworkBootstrap _bootstrap;
        private float _refreshTimer;
        private const float RefreshInterval = 0.5f;
        private float _roomsRefreshTimer;
        private const float RoomsRefreshInterval = 1.0f;

        private void Start()
        {
            ShowLobby();
        }

        private void SetupAudioUI()
        {
            // Removed - integrated into AutoBuildUI
        }

        private Graphic CreatePlaceholder(Transform parent)
        {
            GameObject go = new GameObject("Placeholder");
            go.transform.SetParent(parent, false);
            TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
            text.text = "Enter file path...";
            text.fontSize = 18;
            text.color = new Color(0.5f, 0.5f, 0.5f);
            text.fontStyle = FontStyles.Italic;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(10, 0);
            rect.offsetMax = new Vector2(-10, 0);
            return text;
        }

        private void CreateButton(Transform parent, string name, string label, UnityEngine.Events.UnityAction onClick)
        {
            if (parent.Find(name) != null) return;
            
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);
            Image img = btnObj.AddComponent<Image>();
            img.color = new Color(0.3f, 0.7f, 0.3f);
            
            Button btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            
            RectTransform rect = btnObj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(150, 40);
            
            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(btnObj.transform, false);
            TextMeshProUGUI text = textObj.AddComponent<TextMeshProUGUI>();
            text.text = label;
            text.fontSize = 20;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.black;
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
        }

        public void ShowLobby()
        {
            EnsureBootstrap();
            EnsureEventSystem();

            // Lobi paneli sadece OnlineLobby sahnesinde otomatik kurulmalı.
            // UI_MainMenu gibi ana menü sahnelerinde otomatik panel spawn etme.
            var activeSceneName = SceneManager.GetActiveScene().name;

            if (lobbyRoot == null)
            {
                TryBindExistingUI();
                if (lobbyRoot == null)
                {
                    if (string.Equals(activeSceneName, "OnlineLobby", System.StringComparison.OrdinalIgnoreCase))
                    {
                        AutoBuildUI();
                    }
                    else
                    {
                        // Yanlış sahnedeyiz ve hazır bir UI yok; menu sahnelerinde lobby açma.
                        Debug.LogWarning($"LobbyUI: Aktif sahne '{activeSceneName}', lobi UI'si sadece 'OnlineLobby' içinde otomatik oluşturuluyor.");
                        return;
                    }
                }
                else
                {
                    EnsureButtonBindings();
                }
            }
            if (lobbyRoot != null) lobbyRoot.SetActive(true);
            _refreshTimer = 0f;
            EnsureLayoutDefaults();
            TrySubscribeReadyStates();
            TrySubscribeSessions();

            // READY butonu başlangıçta gizli, odaya bağlanınca gösterilecek.
            if (readyButton != null)
            {
                readyButton.SetActive(false);
            }
            _bootstrap?.JoinLobbyForListing();
            RefreshPlayerList();
            RefreshRoomList();
            RefreshStatus();
        }

        public void HideLobby()
        {
            var activeScene = SceneManager.GetActiveScene().name;
            if (!string.IsNullOrEmpty(activeScene) && string.Equals(activeScene, "OnlineLobby", System.StringComparison.OrdinalIgnoreCase))
            {
                string main = FindSceneNameCaseInsensitive("UI_MainMenu") ?? "UI_MainMenu";
                if (Application.CanStreamedLevelBeLoaded(main))
                {
                    SceneManager.LoadScene(main);
                    return;
                }
            }
            if (lobbyRoot != null) lobbyRoot.SetActive(false);
        }

        private void EnsureBootstrap()
        {
            if (_bootstrap != null) return;
            _bootstrap = FindSingleton<NetworkBootstrap>();
            if (_bootstrap == null)
            {
                var go = new GameObject("NetworkBootstrap_Auto");
                DontDestroyOnLoad(go); // Sahne değişikliğinde silinmesin
                _bootstrap = go.AddComponent<NetworkBootstrap>();
                go.AddComponent<FusionRunnerCallbacks>();
            }
        }

        public void OnClickHost()
        {
            EnsureBootstrap();
            NetworkBootstrap.PendingRoomName = GetRoomName();
            _bootstrap.StartHost();
            Debug.Log("LobbyUI: Host başlatıldı (void).");
            RefreshPlayerList();
        }

        public void OnClickJoin()
        {
            EnsureBootstrap();
            NetworkBootstrap.PendingRoomName = GetRoomName();
            _bootstrap.StartClient();
            Debug.Log("LobbyUI: Join talebi gönderildi (void).");
            RefreshPlayerList();
        }

        public void OnClickStartGame()
        {
            if (_bootstrap == null || _bootstrap.gameObject == null)
            {
                Debug.LogWarning("LobbyUI: Bootstrap yok, oyunu başlatamıyor.");
                return;
            }
            var runner = FindSingleton<Fusion.NetworkRunner>();
            if (runner == null || !runner.IsServer)
            {
                Debug.LogWarning("LobbyUI: Sadece host oyunu başlatabilir.");
                return;
            }
            int activeCountStart = GetActivePlayerCount(runner);
            if (activeCountStart < 2)
            {
                Debug.LogWarning("LobbyUI: Oyunu başlatmak için en az 2 oyuncu gerekiyor.");
                return;
            }
            if (!FusionRunnerCallbacks.AllPlayersReady(activeCountStart))
            {
                Debug.LogWarning("LobbyUI: Tüm oyuncular hazır değil (READY). Başlatılamaz.");
                return;
            }
            _bootstrap.StartGameplayScene();
            // HideLobby(); // Host için sahne geçişini NetworkBootstrap yönetiyor, burada HideLobby çağırmak MainMenu'ye atıyor.
        }

        private void Update()
        {
            if (lobbyRoot == null || !lobbyRoot.activeSelf) return;
            _refreshTimer += Time.deltaTime;
            if (_refreshTimer >= RefreshInterval)
            {
                _refreshTimer = 0f;
                RefreshPlayerList();
                RefreshStatus();
            }
            _roomsRefreshTimer += Time.deltaTime;
            if (_roomsRefreshTimer >= RoomsRefreshInterval)
            {
                _roomsRefreshTimer = 0f;
                RefreshRoomList();
            }
        }

        private string GetRoomName()
        {
            if (roomNameInput != null && !string.IsNullOrWhiteSpace(roomNameInput.text))
                return roomNameInput.text.Trim();
            return "scootergame"; // varsayılan
        }

        private void RefreshPlayerList()
        {
            var runner = FindSingleton<Fusion.NetworkRunner>();
            if (playersLabel == null)
            {
                return;
            }
            if (runner == null)
            {
                playersLabel.text = "Oyuncular: (bağlantı yok)";
                if (startGameButton) startGameButton.SetActive(false);
                if (readyButton) readyButton.SetActive(false);
                return;
            }

            bool inRoom = runner.IsRunning && !string.IsNullOrEmpty(runner.SessionInfo.Name);

            // Host mu?
            bool isHost = runner.IsServer && inRoom;
            bool readyToStart = inRoom && FusionRunnerCallbacks.AllPlayersReady(2);
            if (startGameButton)
            {
                startGameButton.SetActive(isHost);
                var btn = startGameButton.GetComponent<UnityEngine.UI.Button>();
                if (btn) btn.interactable = isHost && readyToStart;
            }
            if (readyButton)
            {
                // READY sadece odaya gerçekten bağlanınca görünür olsun.
                readyButton.SetActive(inRoom);
                if (inRoom)
                {
                    UpdateReadyButtonLabel();
                }
            }

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append("Oyuncular:\n");
            int i = 0;
            foreach (var p in runner.ActivePlayers)
            {
                sb.Append("• ");
                sb.Append(p.ToString());
                if (i == 0 && isHost) sb.Append(" (HOST)");
                bool ready = ScooterGame.Net.FusionRunnerCallbacks.ReadyStates.ContainsKey(p) && ScooterGame.Net.FusionRunnerCallbacks.ReadyStates[p];
                sb.Append(ready ? " [READY]" : " [..]");
                sb.Append('\n');
                i++;
            }
            if (i == 0) sb.Append("(yok)\n");
            playersLabel.text = sb.ToString();
        }

        private void AutoBuildUI()
        {
            // Mevcut sahnede Canvas arayın
            Canvas canvas = FindSingleton<Canvas>();
            if (canvas == null)
            {
                var canvasGO = new GameObject("AutoCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = canvasGO.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasGO.GetComponent<CanvasScaler>();
                if (scaler != null)
                {
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920, 1080);
                    scaler.matchWidthOrHeight = 0.5f;
                }
            }

            lobbyRoot = new GameObject("LobbyPanel", typeof(RectTransform), typeof(CanvasGroup));
            lobbyRoot.transform.SetParent(canvas.transform, false);
            var panelRT = lobbyRoot.GetComponent<RectTransform>();
            panelRT.anchorMin = new Vector2(0.5f, 0.5f);
            panelRT.anchorMax = new Vector2(0.5f, 0.5f);
            panelRT.pivot = new Vector2(0.5f, 0.5f);
            panelRT.anchoredPosition = Vector2.zero;
            panelRT.sizeDelta = new Vector2(700, 750);
            
            var image = lobbyRoot.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.7f);

            var layout = lobbyRoot.AddComponent<VerticalLayoutGroup>();
            layout.childControlHeight = true; layout.childControlWidth = true; layout.childForceExpandHeight = false; layout.childForceExpandWidth = true; layout.spacing = 12f; layout.padding = new RectOffset(24,24,24,24);

            // Başlık
            var titleGO = new GameObject("Title", typeof(RectTransform));
            titleGO.transform.SetParent(lobbyRoot.transform, false);
            var titleTxt = titleGO.AddComponent<TextMeshProUGUI>();
            titleTxt.text = "ÇEVRİMİÇİ LOBİ"; titleTxt.fontSize = 40; titleTxt.alignment = TextAlignmentOptions.Center; titleTxt.color = new Color(1f, 0.85f, 0.3f, 1f);
            titleTxt.fontStyle = FontStyles.Bold;
            var titleLE = titleGO.AddComponent<LayoutElement>();
            titleLE.minHeight = 50; titleLE.preferredHeight = 50;

            // --- Audio Upload UI (Inserted) ---
            var audioContainer = new GameObject("AudioUploadContainer", typeof(RectTransform));
            audioContainer.transform.SetParent(lobbyRoot.transform, false);
            var audioLayout = audioContainer.AddComponent<HorizontalLayoutGroup>();
            audioLayout.childControlWidth = false; audioLayout.childControlHeight = false;
            audioLayout.childForceExpandWidth = false; audioLayout.childForceExpandHeight = false;
            audioLayout.spacing = 10; audioLayout.childAlignment = TextAnchor.MiddleCenter;
            var audioLE = audioContainer.AddComponent<LayoutElement>();
            audioLE.minHeight = 50; audioLE.preferredHeight = 50;

            // Path Input
            var pathInputGO = new GameObject("PathInput", typeof(RectTransform));
            pathInputGO.transform.SetParent(audioContainer.transform, false);
            var pathImg = pathInputGO.AddComponent<Image>(); pathImg.color = new Color(0.2f, 0.2f, 0.2f);
            var pathInput = pathInputGO.AddComponent<TMP_InputField>();
            var pathRT = pathInputGO.GetComponent<RectTransform>(); pathRT.sizeDelta = new Vector2(350, 40);
            
            var pathTextGO = new GameObject("Text", typeof(RectTransform));
            pathTextGO.transform.SetParent(pathInputGO.transform, false);
            var pathText = pathTextGO.AddComponent<TextMeshProUGUI>();
            pathText.fontSize = 18; pathText.color = Color.white; pathText.alignment = TextAlignmentOptions.MidlineLeft;
            var pathTextRT = pathTextGO.GetComponent<RectTransform>();
            pathTextRT.anchorMin = Vector2.zero; pathTextRT.anchorMax = Vector2.one;
            pathTextRT.offsetMin = new Vector2(10, 0); pathTextRT.offsetMax = new Vector2(-10, 0);
            pathInput.textComponent = pathText;
            pathInput.textViewport = pathTextRT;
            pathInput.text = "C:/Windows/Media/tada.wav";

            // Select Button
            var selectBtnGO = new GameObject("SelectButton", typeof(RectTransform));
            selectBtnGO.transform.SetParent(audioContainer.transform, false);
            // Insert before Upload button (index 1, assuming PathInput is 0)
            selectBtnGO.transform.SetSiblingIndex(1); 
            var selectImg = selectBtnGO.AddComponent<Image>(); selectImg.color = new Color(0.4f, 0.4f, 0.5f);
            var selectBtn = selectBtnGO.AddComponent<Button>();
            var selectBtnRT = selectBtnGO.GetComponent<RectTransform>(); selectBtnRT.sizeDelta = new Vector2(40, 40);
            
            var selectLabelGO = new GameObject("Label", typeof(RectTransform));
            selectLabelGO.transform.SetParent(selectBtnGO.transform, false);
            var selectLabel = selectLabelGO.AddComponent<TextMeshProUGUI>();
            selectLabel.text = "..."; selectLabel.fontSize = 20; selectLabel.alignment = TextAlignmentOptions.Center; selectLabel.color = Color.white;
            var selectLabelRT = selectLabelGO.GetComponent<RectTransform>();
            selectLabelRT.anchorMin = Vector2.zero; selectLabelRT.anchorMax = Vector2.one; selectLabelRT.offsetMin = Vector2.zero; selectLabelRT.offsetMax = Vector2.zero;

            selectBtn.onClick.AddListener(() => {
                // Supported file types
                string[] fileTypes = new string[] { "audio/wav", "audio/mpeg", "audio/ogg" };

                // Use NativeFilePicker
                NativeFilePicker.PickFile((path) =>
                {
                    if (path == null)
                    {
                        Debug.Log("Operation cancelled");
                    }
                    else
                    {
                        // Update input field
                        // Note: On Android, path might be a content URI or temporary file
                        pathInput.text = path;
                    }
                }, fileTypes);
            });

            // Upload Button
            var uploadBtnGO = new GameObject("UploadButton", typeof(RectTransform));
            uploadBtnGO.transform.SetParent(audioContainer.transform, false);
            var uploadImg = uploadBtnGO.AddComponent<Image>(); uploadImg.color = new Color(0.3f, 0.6f, 0.3f);
            var uploadBtn = uploadBtnGO.AddComponent<Button>();
            var uploadBtnRT = uploadBtnGO.GetComponent<RectTransform>(); uploadBtnRT.sizeDelta = new Vector2(120, 40);
            
            var uploadLabelGO = new GameObject("Label", typeof(RectTransform));
            uploadLabelGO.transform.SetParent(uploadBtnGO.transform, false);
            var uploadLabel = uploadLabelGO.AddComponent<TextMeshProUGUI>();
            uploadLabel.text = "Upload"; uploadLabel.fontSize = 20; uploadLabel.alignment = TextAlignmentOptions.Center; uploadLabel.color = Color.black;
            var uploadLabelRT = uploadLabelGO.GetComponent<RectTransform>();
            uploadLabelRT.anchorMin = Vector2.zero; uploadLabelRT.anchorMax = Vector2.one; uploadLabelRT.offsetMin = Vector2.zero; uploadLabelRT.offsetMax = Vector2.zero;

            uploadBtn.onClick.AddListener(() => {
                if (CustomHornManager.Instance != null)
                    CustomHornManager.Instance.UploadLocalAudio(pathInput.text);
            });
            // ----------------------------------

            // Oda adı input
            var roomGO = new GameObject("RoomInput", typeof(RectTransform));
            roomGO.transform.SetParent(lobbyRoot.transform, false);
            var roomBG = roomGO.AddComponent<Image>();
            roomBG.color = new Color(0.18f,0.18f,0.2f,0.9f);
            roomNameInput = roomGO.AddComponent<TMP_InputField>();
            var roomTextGO = new GameObject("Text", typeof(RectTransform));
            roomTextGO.transform.SetParent(roomGO.transform, false);
            var roomText = roomTextGO.AddComponent<TextMeshProUGUI>();
            roomText.text = ""; roomText.fontSize = 28; roomText.alignment = TextAlignmentOptions.MidlineLeft;
            roomText.margin = new Vector4(8, 0, 8, 0);
            var roomTextRT = roomText.GetComponent<RectTransform>();
            roomTextRT.anchorMin = Vector2.zero; roomTextRT.anchorMax = Vector2.one;
            roomTextRT.offsetMin = new Vector2(8, 0); roomTextRT.offsetMax = new Vector2(-8, 0);
            
            var placeholderGO = new GameObject("Placeholder", typeof(RectTransform));
            placeholderGO.transform.SetParent(roomGO.transform, false);
            var placeholder = placeholderGO.AddComponent<TextMeshProUGUI>();
            placeholder.text = "Oda Adı"; placeholder.fontSize = 28; placeholder.alignment = TextAlignmentOptions.MidlineLeft; placeholder.color = new Color(1,1,1,0.4f);
            placeholder.margin = new Vector4(8, 0, 8, 0);
            var placeholderRT = placeholder.GetComponent<RectTransform>();
            placeholderRT.anchorMin = Vector2.zero; placeholderRT.anchorMax = Vector2.one;
            placeholderRT.offsetMin = new Vector2(8, 0); placeholderRT.offsetMax = new Vector2(-8, 0);
            
            roomNameInput.textComponent = roomText; roomNameInput.placeholder = placeholder;
            roomNameInput.text = "scootergame";
            var roomLE = roomGO.AddComponent<LayoutElement>();
            roomLE.minHeight = 50; roomLE.preferredHeight = 50;

            // Buton fabrikası
            Button MakeButton(string name, string label, UnityEngine.Events.UnityAction onClick)
            {
                var bGO = new GameObject(name, typeof(RectTransform));
                bGO.transform.SetParent(lobbyRoot.transform, false);
                var img = bGO.AddComponent<Image>();
                img.color = new Color(0.2f,0.2f,0.22f,0.95f);
                var btn = bGO.AddComponent<Button>();
                btn.onClick.AddListener(onClick);
                var colors = btn.colors;
                colors.normalColor = new Color(0.2f, 0.2f, 0.22f, 1f);
                colors.highlightedColor = new Color(0.3f, 0.3f, 0.35f, 1f);
                colors.pressedColor = new Color(0.15f, 0.15f, 0.18f, 1f);
                btn.colors = colors;
                
                var tGO = new GameObject("Label", typeof(RectTransform));
                tGO.transform.SetParent(bGO.transform, false);
                var txt = tGO.AddComponent<TextMeshProUGUI>();
                txt.text = label; txt.alignment = TextAlignmentOptions.Center; txt.fontSize = 32;
                txt.fontStyle = FontStyles.Bold;
                var labelRT = txt.rectTransform;
                labelRT.anchorMin = Vector2.zero;
                labelRT.anchorMax = Vector2.one;
                labelRT.offsetMin = Vector2.zero;
                labelRT.offsetMax = Vector2.zero;
                
                var leBtn = bGO.AddComponent<LayoutElement>();
                leBtn.minHeight = 55; leBtn.preferredHeight = 55;
                return btn;
            }

            MakeButton("HostButton", "ODA OLUŞTUR", OnClickHost);
            MakeButton("JoinButton", "ODA KATIL", OnClickJoin);
            var backBtn = MakeButton("BackButton", "GERİ", HideLobby);

            // Oda listesi Scroll
            var scrollRoot = new GameObject("RoomsScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scrollRoot.transform.SetParent(lobbyRoot.transform, false);
            var scrollImg = scrollRoot.GetComponent<Image>(); scrollImg.color = new Color(0.1f,0.1f,0.12f,0.6f);
            var scrollRect = scrollRoot.GetComponent<ScrollRect>();
            scrollRect.horizontal = false; scrollRect.vertical = true;
            var viewportGO = new GameObject("Viewport", typeof(RectTransform));
            viewportGO.transform.SetParent(scrollRoot.transform, false);
            var viewportRT = viewportGO.GetComponent<RectTransform>();
            viewportRT.anchorMin = Vector2.zero; viewportRT.anchorMax = Vector2.one; viewportRT.offsetMin = Vector2.zero; viewportRT.offsetMax = Vector2.zero;
            var viewportImg = viewportGO.AddComponent<Image>(); viewportImg.color = new Color(0,0,0,0);
            viewportGO.AddComponent<Mask>().showMaskGraphic = false;
            var contentGO = new GameObject("Content", typeof(RectTransform));
            contentGO.transform.SetParent(viewportGO.transform, false);
            var contentRT = contentGO.GetComponent<RectTransform>();
            var contentLayout = contentGO.AddComponent<VerticalLayoutGroup>();
            contentLayout.spacing = 8; contentLayout.padding = new RectOffset(8,8,8,8);
            contentLayout.childControlWidth = true; contentLayout.childControlHeight = true; contentLayout.childForceExpandWidth = true; contentLayout.childForceExpandHeight = false;
            var fitter = contentGO.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize; fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            roomsScrollContent = contentRT;
            scrollRect.content = contentRT; scrollRect.viewport = viewportRT;
            var scrollLE = scrollRoot.AddComponent<LayoutElement>(); scrollLE.minHeight = 180; scrollLE.preferredHeight = 200; scrollLE.flexibleHeight = 0;

            // Oyuncu listesi
            var playersGO = new GameObject("PlayersLabel", typeof(RectTransform));
            playersGO.transform.SetParent(lobbyRoot.transform, false);
            playersLabel = playersGO.AddComponent<TextMeshProUGUI>();
            playersLabel.fontSize = 24; playersLabel.alignment = TextAlignmentOptions.TopLeft;
            var playersLE = playersGO.AddComponent<LayoutElement>();
            playersLE.minHeight = 80; playersLE.preferredHeight = 90; playersLE.flexibleHeight = 0;

            // READY butonu (en alta)
            var readyBtn = MakeButton("ReadyButton", "HAZIR", OnClickReadyToggle);
            readyButton = readyBtn.gameObject; readyButton.SetActive(false);
            
            // START GAME butonu (sadece host görür)
            var startBtn = MakeButton("StartGameButton", "OYUNU BAŞLAT", OnClickStartGame);
            startGameButton = startBtn.gameObject; startGameButton.SetActive(false);

            // Durum etiketi
            var statusGO = new GameObject("StatusLabel", typeof(RectTransform));
            statusGO.transform.SetParent(lobbyRoot.transform, false);
            statusLabel = statusGO.AddComponent<TextMeshProUGUI>();
            statusLabel.fontSize = 20; statusLabel.alignment = TextAlignmentOptions.MidlineLeft; statusLabel.color = new Color(1f,0.9f,0.25f,1f);
            var statusLE = statusGO.AddComponent<LayoutElement>(); statusLE.minHeight = 35; statusLE.preferredHeight = 35;
        }

        private void TryBindExistingUI()
        {
            // Sahnedeki mevcut objeleri ada göre bağla
            var existingPanel = GameObject.Find("LobbyPanel");
            if (existingPanel != null)
            {
                lobbyRoot = existingPanel;
                var inputGO = GameObject.Find("RoomInput");
                if (inputGO != null)
                {
                    roomNameInput = inputGO.GetComponent<TMP_InputField>();
                    if (roomNameInput != null && roomNameInput.textComponent == null)
                    {
                        var txtGO = new GameObject("Text", typeof(RectTransform));
                        txtGO.transform.SetParent(inputGO.transform, false);
                        var txt = txtGO.AddComponent<TextMeshProUGUI>();
                        txt.text = "Oda Adı"; txt.fontSize = 32;
                        roomNameInput.textComponent = txt;
                        roomNameInput.placeholder = txt;
                    }
                }
                var playersGO = GameObject.Find("PlayersLabel");
                if (playersGO != null) playersLabel = playersGO.GetComponent<TMP_Text>();
                var startGO = GameObject.Find("StartGameButton");
                if (startGO != null) startGameButton = startGO;
                var statusGO = GameObject.Find("StatusLabel");
                if (statusGO != null) statusLabel = statusGO.GetComponent<TMP_Text>();
            }
        }

        private void EnsureButtonBindings()
        {
            var hostBtnGO = GameObject.Find("HostButton");
            var joinBtnGO = GameObject.Find("JoinButton");
            var startBtnGO = GameObject.Find("StartGameButton");
            var backBtnGO = GameObject.Find("BackButton");
            var readyBtnGO = GameObject.Find("ReadyButton");

            if (hostBtnGO)
            {
                var b = hostBtnGO.GetComponent<Button>();
                if (b != null) b.onClick.AddListener(OnClickHost);
                NormalizeButtonLabel(hostBtnGO, "HOST");
            }
            if (joinBtnGO)
            {
                var b = joinBtnGO.GetComponent<Button>();
                if (b != null) b.onClick.AddListener(OnClickJoin);
                NormalizeButtonLabel(joinBtnGO, "JOIN");
            }
            if (startBtnGO)
            {
                var b = startBtnGO.GetComponent<Button>();
                if (b != null) b.onClick.AddListener(OnClickStartGame);
                NormalizeButtonLabel(startBtnGO, "START GAME");
            }
            if (backBtnGO)
            {
                var b = backBtnGO.GetComponent<Button>();
                if (b != null) b.onClick.AddListener(HideLobby);
                NormalizeButtonLabel(backBtnGO, "BACK");
            }
            if (readyBtnGO)
            {
                var b = readyBtnGO.GetComponent<Button>();
                if (b != null) b.onClick.AddListener(OnClickReadyToggle);
                NormalizeButtonLabel(readyBtnGO, "READY");
                readyButton = readyBtnGO;
            }
        }

        private void EnsureReadyButtonExists()
        {
            if (readyButton != null) return;
            if (lobbyRoot == null) return;
            var existing = lobbyRoot.transform.Find("ReadyButton");
            if (existing != null)
            {
                readyButton = existing.gameObject;
                return;
            }
            // Create under lobbyRoot after JoinButton
            var btnGO = new GameObject("ReadyButton", typeof(RectTransform));
            btnGO.transform.SetParent(lobbyRoot.transform, false);
            var img = btnGO.AddComponent<Image>();
            img.color = new Color(0.15f,0.15f,0.15f,0.9f);
            var btn = btnGO.AddComponent<Button>();
            btn.onClick.AddListener(OnClickReadyToggle);
            var labelGO = new GameObject("Label", typeof(RectTransform));
            labelGO.transform.SetParent(btnGO.transform, false);
            var txt = labelGO.AddComponent<TextMeshProUGUI>();
            txt.text = "READY"; txt.fontSize = 36; txt.alignment = TextAlignmentOptions.Center;
            var le = btnGO.AddComponent<LayoutElement>(); le.minHeight = 64; le.preferredHeight = 64;
            var lrt = txt.rectTransform; lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
            readyButton = btnGO;
        }

        private void NormalizeButtonLabel(GameObject buttonGO, string text)
        {
            if (buttonGO == null) return;
            var rt = buttonGO.GetComponent<RectTransform>();
            if (rt == null) rt = buttonGO.AddComponent<RectTransform>();
            var le = buttonGO.GetComponent<LayoutElement>();
            if (le == null) le = buttonGO.AddComponent<LayoutElement>();
            le.minHeight = 64; le.preferredHeight = 64;

            TextMeshProUGUI label = null;
            var labelT = buttonGO.transform.Find("Label");
            if (labelT == null)
            {
                var lGO = new GameObject("Label", typeof(RectTransform));
                lGO.transform.SetParent(buttonGO.transform, false);
                label = lGO.AddComponent<TextMeshProUGUI>();
            }
            else
            {
                label = labelT.GetComponent<TextMeshProUGUI>();
                if (label == null) label = labelT.gameObject.AddComponent<TextMeshProUGUI>();
            }

            var lrt = label.rectTransform;
            lrt.anchorMin = new Vector2(0, 0); lrt.anchorMax = new Vector2(1, 1);
            lrt.pivot = new Vector2(0.5f, 0.5f); lrt.anchoredPosition = Vector2.zero;
            lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;

            label.text = text; label.fontSize = 36; label.alignment = TextAlignmentOptions.Center;
            var img = buttonGO.GetComponent<Image>();
            if (img == null) img = buttonGO.AddComponent<Image>();
            img.color = new Color(0.15f, 0.15f, 0.15f, 0.9f);
        }

        private void EnsureLayoutDefaults()
        {
            if (lobbyRoot == null) return;
            var rtPanel = lobbyRoot.GetComponent<RectTransform>();
            if (rtPanel != null)
            {
                rtPanel.anchorMin = rtPanel.anchorMax = new Vector2(0.5f, 0.5f);
                rtPanel.pivot = new Vector2(0.5f, 0.5f);
                rtPanel.anchoredPosition = Vector2.zero;
                if (rtPanel.sizeDelta == Vector2.zero)
                    rtPanel.sizeDelta = new Vector2(700, 700);
            }

            void SizeGO(string name, float h)
            {
                var go = GameObject.Find(name);
                if (!go) return;
                var rt = go.GetComponent<RectTransform>();
                if (rt == null) rt = go.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(0, h);
                var le = go.GetComponent<LayoutElement>();
                if (le == null) le = go.AddComponent<LayoutElement>();
                le.minHeight = h; le.preferredHeight = h;
            }

            SizeGO("RoomInput", 56);
            SizeGO("HostButton", 64);
            SizeGO("JoinButton", 64);
            SizeGO("ReadyButton", 64);
            SizeGO("StartGameButton", 64);
            SizeGO("BackButton", 60);
            SizeGO("StatusLabel", 44);
        }

        private void TrySubscribeSessions()
        {
            FusionRunnerCallbacks.SessionsUpdated -= OnSessionsUpdated;
            FusionRunnerCallbacks.SessionsUpdated += OnSessionsUpdated;
        }

        private void TrySubscribeReadyStates()
        {
            FusionRunnerCallbacks.ReadyStatesChanged -= OnReadyStatesChanged;
            FusionRunnerCallbacks.ReadyStatesChanged += OnReadyStatesChanged;
        }

        private void OnSessionsUpdated(System.Collections.Generic.List<Fusion.SessionInfo> sessions)
        {
            Debug.Log($"[LobbyUIController] OnSessionsUpdated event geldi! Oda sayısı: {sessions?.Count ?? 0}");
            RefreshRoomList();
        }

        private void RefreshRoomList()
        {
            if (roomsScrollContent == null) return;
            // Clear children
            for (int i = roomsScrollContent.childCount - 1; i >= 0; i--)
            {
                Destroy(roomsScrollContent.GetChild(i).gameObject);
            }
            var list = FusionRunnerCallbacks.LatestSessions;
            if (list == null || list.Count == 0)
            {
                var emptyGO = new GameObject("NoRooms", typeof(RectTransform), typeof(Image));
                emptyGO.transform.SetParent(roomsScrollContent, false);
                var img = emptyGO.GetComponent<Image>(); img.color = new Color(0.12f,0.12f,0.16f,0.75f);
                var layout = emptyGO.AddComponent<VerticalLayoutGroup>();
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.spacing = 10;
                layout.childControlWidth = true; layout.childForceExpandWidth = true;
                layout.padding = new RectOffset(16,16,20,20);
                var txtGO = new GameObject("Label", typeof(RectTransform));
                txtGO.transform.SetParent(emptyGO.transform, false);
                var txt = txtGO.AddComponent<TextMeshProUGUI>();
                txt.text = "Aktif oda bulunamadı"; txt.alignment = TextAlignmentOptions.Midline; txt.fontSize = 28;
                var hintGO = new GameObject("Hint", typeof(RectTransform));
                hintGO.transform.SetParent(emptyGO.transform, false);
                var hint = hintGO.AddComponent<TextMeshProUGUI>();
                hint.text = "Yeni bir oda kurmak için aşağıdaki butona tıkla.";
                hint.fontSize = 22; hint.alignment = TextAlignmentOptions.Midline;
                // Boş listede sadece bilgi göster; odasız JOIN/READY kafasını karıştırmasın.
                return;
            }
            foreach (var s in list)
            {
                var item = CreateRoomItem(s);
                item.transform.SetParent(roomsScrollContent, false);
            }
        }

        private GameObject CreateRoomItem(Fusion.SessionInfo s)
        {
            var go = new GameObject($"Room_{s.Name}", typeof(RectTransform), typeof(Image));
            go.GetComponent<Image>().color = new Color(0.18f,0.18f,0.2f,0.9f);
            var layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 12f;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.padding = new RectOffset(16,16,12,12);
            layout.childAlignment = TextAnchor.MiddleLeft;

            var infoGO = new GameObject("Info", typeof(RectTransform));
            infoGO.transform.SetParent(go.transform, false);
            var txt = infoGO.AddComponent<TextMeshProUGUI>();
            txt.alignment = TextAlignmentOptions.MidlineLeft; txt.fontSize = 30;
            txt.text = $"{s.Name}  ({s.PlayerCount}/{s.MaxPlayers})";
            var infoLE = infoGO.AddComponent<LayoutElement>();
            infoLE.flexibleWidth = 1f;

            var joinBtn = CreateInlineButton(go.transform, "JOIN", () => JoinRoomFromList(s.Name));
            var joinLE = joinBtn.gameObject.GetComponent<LayoutElement>() ?? joinBtn.gameObject.AddComponent<LayoutElement>();
            joinLE.minWidth = 140; joinLE.preferredWidth = 150; joinLE.preferredHeight = 48;

            var le = go.AddComponent<LayoutElement>(); le.minHeight = 60; le.preferredHeight = 68;
            return go;
        }

        private void JoinRoomFromList(string roomName)
        {
            if (roomNameInput != null) roomNameInput.text = roomName;
            OnClickJoin();
        }

        private Button CreateInlineButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick)
        {
            var btnGO = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGO.transform.SetParent(parent, false);
            var img = btnGO.GetComponent<Image>(); img.color = new Color(0.25f,0.25f,0.28f,0.95f);
            var btn = btnGO.GetComponent<Button>();
            btn.onClick.AddListener(onClick);
            var labelGO = new GameObject("Label", typeof(RectTransform));
            labelGO.transform.SetParent(btnGO.transform, false);
            var txt = labelGO.AddComponent<TextMeshProUGUI>();
            txt.text = label;
            txt.fontSize = 28;
            txt.alignment = TextAlignmentOptions.Center;
            var lrt = txt.rectTransform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
            return btn;
        }

        private int GetActivePlayerCount(Fusion.NetworkRunner runner)
        {
            int c = 0;
            if (runner == null) return 0;
            foreach (var _ in runner.ActivePlayers) c++;
            return c;
        }

        public void OnClickReadyToggle()
        {
            FusionRunnerCallbacks.ToggleLocalReady();
            UpdateReadyButtonLabel();
            RefreshPlayerList();
        }

        private void UpdateReadyButtonLabel()
        {
            if (readyButton == null) return;
            var runner = FindSingleton<Fusion.NetworkRunner>();
            if (runner == null) return;
            var txt = readyButton.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
            if (txt == null) return;
            bool ready = FusionRunnerCallbacks.ReadyStates.ContainsKey(runner.LocalPlayer) && FusionRunnerCallbacks.ReadyStates[runner.LocalPlayer];
            txt.text = ready ? "UNREADY" : "READY"; // toggle label
            var img = readyButton.GetComponent<Image>();
            if (img) img.color = ready ? new Color(0.1f,0.4f,0.15f,0.9f) : new Color(0.15f,0.15f,0.15f,0.9f);
        }

        private void OnReadyStatesChanged()
        {
            RefreshPlayerList();
            UpdateReadyButtonLabel();
            RefreshStatus();
        }

        private string FindSceneNameCaseInsensitive(string desired)
        {
            if (string.IsNullOrEmpty(desired)) return null;
            int count = SceneManager.sceneCountInBuildSettings;
            for (int i = 0; i < count; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                if (string.IsNullOrEmpty(path)) continue;
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (string.Equals(name, desired, System.StringComparison.OrdinalIgnoreCase))
                {
                    return name;
                }
            }
            return null;
        }

        private void RefreshStatus()
        {
            if (statusLabel == null) return;
            var runner = FindSingleton<Fusion.NetworkRunner>();
            if (runner == null)
            {
                statusLabel.text = "Bağlantı bekleniyor...";
                return;
            }
            int playerCount = GetActivePlayerCount(runner);
            if (playerCount < 2)
            {
                statusLabel.text = "Oyuncu bekleniyor (min 2)";
                return;
            }
            int readyCount = CountReadyPlayers(runner);
            if (readyCount < playerCount)
            {
                statusLabel.text = $"Hazır oyuncular: {readyCount}/{playerCount}";
                return;
            }
            statusLabel.text = "Başlatmaya hazır";
        }

        private int CountReadyPlayers(Fusion.NetworkRunner runner)
        {
            int ready = 0;
            if (runner == null) return ready;
            foreach (var p in runner.ActivePlayers)
            {
                if (FusionRunnerCallbacks.ReadyStates.TryGetValue(p, out bool state) && state)
                {
                    ready++;
                }
            }
            return ready;
        }

        private void EnsureEventSystem()
        {
#if UNITY_2023_1_OR_NEWER
            var existing = FindFirstObjectByType<EventSystem>();
#else
            var existing = FindObjectOfType<EventSystem>();
#endif
            if (existing != null) return;
            var esGO = new GameObject("EventSystem", typeof(EventSystem));
            esGO.AddComponent<StandaloneInputModule>();
        }

        private static T FindSingleton<T>() where T : UnityEngine.Object
        {
#if UNITY_2023_1_OR_NEWER
            return UnityEngine.Object.FindFirstObjectByType<T>();
#else
            return UnityEngine.Object.FindObjectOfType<T>();
#endif
        }
    }
}
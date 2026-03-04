using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

namespace ScooterGame.UI
{
    public class SettingsUIController : MonoBehaviour
    {
        public static SettingsUIController Instance { get; private set; }

        private GameObject _settingsPanel;
        private Slider _volumeSlider;
        private Slider _memeVolumeSlider;
        private TMP_InputField _nameInput;

        private const string PREF_VOLUME = "MasterVolume";
        private const string PREF_MEME_VOLUME = "MemeVolume";
        private const string PREF_QUALITY = "QualityLevel";
        private const string PREF_VIBRATION = "Vibration";
        private const string PREF_SHOW_FPS = "ShowFPS";
        private const string PREF_PLAYER_NAME = "PlayerName";

        /// <summary>
        /// Meme ses seviyesi — diğer scriptlerden okumak için.
        /// </summary>
        public static float MemeVolume => PlayerPrefs.GetFloat("MemeVolume", 0.8f);

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            float savedVol = PlayerPrefs.GetFloat(PREF_VOLUME, 1.0f);
            AudioListener.volume = savedVol;

            int savedQuality = PlayerPrefs.GetInt(PREF_QUALITY, QualitySettings.GetQualityLevel());
            QualitySettings.SetQualityLevel(savedQuality);
        }

        public void ShowSettings()
        {
            // Destroy old panel if exists to ensure fresh UI with updated layout
            if (_settingsPanel != null)
            {
                var oldCanvas = _settingsPanel.transform.parent?.gameObject;
                Destroy(_settingsPanel);
                if (oldCanvas != null && oldCanvas.name == "SettingsCanvas")
                {
                    Destroy(oldCanvas);
                }
                _settingsPanel = null;
            }
            
            BuildUI();
            _settingsPanel.SetActive(true);
            RefreshUI();
        }

        public void HideSettings()
        {
            if (_settingsPanel != null)
            {
                _settingsPanel.SetActive(false);
            }
        }

        private void RefreshUI()
        {
            if (_volumeSlider != null)
                _volumeSlider.value = AudioListener.volume;
            
            if (_memeVolumeSlider != null)
                _memeVolumeSlider.value = PlayerPrefs.GetFloat(PREF_MEME_VOLUME, 0.8f);
            
            if (_nameInput != null)
                _nameInput.text = PlayerPrefs.GetString(PREF_PLAYER_NAME, "Racer");
        }

        private void BuildUI()
        {
            GameObject canvasGO = new GameObject("SettingsCanvas");
            DontDestroyOnLoad(canvasGO);
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 2000; // Very high to be on top

            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); // Landscape
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();

            // --- Main Panel ---
            _settingsPanel = new GameObject("SettingsPanel");
            _settingsPanel.transform.SetParent(canvas.transform, false);
            RectTransform panelRT = _settingsPanel.AddComponent<RectTransform>();
            panelRT.anchorMin = Vector2.zero; panelRT.anchorMax = Vector2.one;
            panelRT.offsetMin = Vector2.zero; panelRT.offsetMax = Vector2.zero;
            
            Image panelImg = _settingsPanel.AddComponent<Image>();
            panelImg.color = new Color(0.1f, 0.1f, 0.12f, 0.98f); // Dark background

            // --- Header (Title) ---
            GameObject header = new GameObject("Header");
            header.transform.SetParent(_settingsPanel.transform, false);
            RectTransform headerRT = header.AddComponent<RectTransform>();
            headerRT.anchorMin = new Vector2(0, 1); headerRT.anchorMax = new Vector2(1, 1);
            headerRT.pivot = new Vector2(0.5f, 1);
            headerRT.sizeDelta = new Vector2(0, 150);
            headerRT.anchoredPosition = Vector2.zero;

            TextMeshProUGUI titleTxt = header.AddComponent<TextMeshProUGUI>();
            titleTxt.text = "AYARLAR";
            titleTxt.fontSize = 64;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.alignment = TextAlignmentOptions.Center;
            titleTxt.color = new Color(1f, 0.8f, 0.2f);

            // --- Footer (Close Button) ---
            // Fixed at bottom so it's always accessible
            GameObject footer = new GameObject("Footer");
            footer.transform.SetParent(_settingsPanel.transform, false);
            RectTransform footerRT = footer.AddComponent<RectTransform>();
            footerRT.anchorMin = new Vector2(0, 0); footerRT.anchorMax = new Vector2(1, 0);
            footerRT.pivot = new Vector2(0.5f, 0);
            footerRT.sizeDelta = new Vector2(0, 150);
            footerRT.anchoredPosition = new Vector2(0, 50); // Margin from bottom

            CreateButton(footer.transform, "KAYDET VE KAPAT", () => HideSettings());

            // --- Scroll View (Content) ---
            GameObject scrollRoot = new GameObject("ScrollRoot");
            scrollRoot.transform.SetParent(_settingsPanel.transform, false);
            RectTransform scrollRT = scrollRoot.AddComponent<RectTransform>();
            // Stretch between Header and Footer with proper margins for all screen sizes
            scrollRT.anchorMin = Vector2.zero; scrollRT.anchorMax = Vector2.one;
            scrollRT.offsetMin = new Vector2(100, 220); // Bottom and left margin - increased left margin
            scrollRT.offsetMax = new Vector2(-50, -160); // Top and right margin for header

            ScrollRect scrollRect = scrollRoot.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 20;
            
            // Viewport
            GameObject viewport = new GameObject("Viewport");
            viewport.transform.SetParent(scrollRoot.transform, false);
            RectTransform viewportRT = viewport.AddComponent<RectTransform>();
            viewportRT.anchorMin = Vector2.zero; viewportRT.anchorMax = Vector2.one;
            viewportRT.offsetMin = Vector2.zero; viewportRT.offsetMax = Vector2.zero;
            viewport.AddComponent<Mask>().showMaskGraphic = true; // Changed to true to ensure mask works
            Image viewportImg = viewport.AddComponent<Image>();
            viewportImg.color = new Color(1,1,1,0.01f); // Invisible but raycast target

            // Content
            GameObject content = new GameObject("Content");
            content.transform.SetParent(viewport.transform, false);
            RectTransform contentRT = content.AddComponent<RectTransform>();
            contentRT.anchorMin = new Vector2(0, 1); contentRT.anchorMax = new Vector2(1, 1);
            contentRT.pivot = new Vector2(0.5f, 1);
            
            VerticalLayoutGroup layout = content.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 40;
            layout.padding = new RectOffset(80, 20, 20, 20); // Increased left padding significantly
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;

            ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.content = contentRT;
            scrollRect.viewport = viewportRT;

            // --- Settings Items ---

            // Profile
            CreateSectionHeader(content.transform, "PROFİL");
            _nameInput = CreateInputField(content.transform, "Oyuncu Adı", (val) => {
                PlayerPrefs.SetString(PREF_PLAYER_NAME, val);
            });

            // Audio
            CreateSectionHeader(content.transform, "SES");
            _volumeSlider = CreateSlider(content.transform, "Ana Ses", (val) => {
                AudioListener.volume = val;
                PlayerPrefs.SetFloat(PREF_VOLUME, val);
            });
            _memeVolumeSlider = CreateSlider(content.transform, "Meme Sesi", (val) => {
                PlayerPrefs.SetFloat(PREF_MEME_VOLUME, val);
            });

            // Graphics
            CreateSectionHeader(content.transform, "GRAFİK");
            CreateQualityCycler(content.transform, "Kalite");
            CreateToggle(content.transform, "FPS Göster", PREF_SHOW_FPS, false);

            // Gameplay
            CreateSectionHeader(content.transform, "OYNANIŞ");
            CreateToggle(content.transform, "Titreşim", PREF_VIBRATION, true);
        }

        // --- Helper Methods ---

        private void CreateSectionHeader(Transform parent, string title)
        {
            GameObject go = new GameObject("Header_" + title);
            go.transform.SetParent(parent, false);
            TextMeshProUGUI txt = go.AddComponent<TextMeshProUGUI>();
            txt.text = title;
            txt.fontSize = 42;
            txt.fontStyle = FontStyles.Bold;
            txt.color = new Color(0.4f, 0.8f, 1f);
            txt.alignment = TextAlignmentOptions.BottomLeft;
            go.AddComponent<LayoutElement>().minHeight = 80;
        }

        private TMP_InputField CreateInputField(Transform parent, string label, UnityEngine.Events.UnityAction<string> onEndEdit)
        {
            GameObject container = new GameObject("InputContainer");
            container.transform.SetParent(parent, false);
            VerticalLayoutGroup vlg = container.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10;
            container.AddComponent<LayoutElement>().minHeight = 120;

            // Label
            GameObject lblObj = new GameObject("Label");
            lblObj.transform.SetParent(container.transform, false);
            TextMeshProUGUI lbl = lblObj.AddComponent<TextMeshProUGUI>();
            lbl.text = label; lbl.fontSize = 32; lbl.color = Color.white;

            // Input
            GameObject inputObj = new GameObject("InputField");
            inputObj.transform.SetParent(container.transform, false);
            Image img = inputObj.AddComponent<Image>();
            img.color = new Color(0.2f, 0.2f, 0.2f);
            inputObj.AddComponent<LayoutElement>().minHeight = 70;

            TMP_InputField input = inputObj.AddComponent<TMP_InputField>();
            
            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(inputObj.transform, false);
            RectTransform textRT = textObj.AddComponent<RectTransform>();
            textRT.anchorMin = Vector2.zero; textRT.anchorMax = Vector2.one;
            textRT.offsetMin = new Vector2(20, 0); textRT.offsetMax = new Vector2(-20, 0);
            
            TextMeshProUGUI txt = textObj.AddComponent<TextMeshProUGUI>();
            txt.fontSize = 32; txt.color = Color.white; txt.alignment = TextAlignmentOptions.MidlineLeft;
            
            input.textComponent = txt;
            input.textViewport = textRT;
            input.onEndEdit.AddListener(onEndEdit);

            return input;
        }

        private Slider CreateSlider(Transform parent, string label, UnityEngine.Events.UnityAction<float> onValueChanged)
        {
            GameObject container = new GameObject("SliderContainer");
            container.transform.SetParent(parent, false);
            VerticalLayoutGroup vlg = container.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10;
            container.AddComponent<LayoutElement>().minHeight = 120;

            // Label
            GameObject lblObj = new GameObject("Label");
            lblObj.transform.SetParent(container.transform, false);
            TextMeshProUGUI lbl = lblObj.AddComponent<TextMeshProUGUI>();
            lbl.text = label; lbl.fontSize = 32; lbl.color = Color.white;

            // Slider Root
            GameObject sliderObj = new GameObject("Slider");
            sliderObj.transform.SetParent(container.transform, false);
            sliderObj.AddComponent<LayoutElement>().minHeight = 60;
            Slider slider = sliderObj.AddComponent<Slider>();

            // Background
            GameObject bg = new GameObject("Background");
            bg.transform.SetParent(sliderObj.transform, false);
            RectTransform bgRT = bg.AddComponent<RectTransform>();
            bgRT.anchorMin = new Vector2(0, 0.25f); bgRT.anchorMax = new Vector2(1, 0.75f);
            bgRT.offsetMin = Vector2.zero; bgRT.offsetMax = Vector2.zero;
            Image bgImg = bg.AddComponent<Image>();
            bgImg.color = new Color(0.3f, 0.3f, 0.35f);

            // Fill Area
            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform fillAreaRT = fillArea.AddComponent<RectTransform>();
            fillAreaRT.anchorMin = new Vector2(0, 0.25f); fillAreaRT.anchorMax = new Vector2(1, 0.75f);
            fillAreaRT.offsetMin = new Vector2(0, 0); fillAreaRT.offsetMax = new Vector2(0, 0);

            // Fill
            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fillRT = fill.AddComponent<RectTransform>();
            fillRT.sizeDelta = Vector2.zero;
            Image fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color(0.2f, 0.8f, 0.2f);

            // Handle Area
            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderObj.transform, false);
            RectTransform handleAreaRT = handleArea.AddComponent<RectTransform>();
            handleAreaRT.anchorMin = new Vector2(0, 0); handleAreaRT.anchorMax = new Vector2(1, 1);
            handleAreaRT.offsetMin = new Vector2(0, 0); handleAreaRT.offsetMax = new Vector2(0, 0);

            // Handle
            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            RectTransform handleRT = handle.AddComponent<RectTransform>();
            handleRT.sizeDelta = new Vector2(60, 0); // Width 60, Height stretches due to anchors? No, anchors are center by default for new obj
            handleRT.anchorMin = new Vector2(0, 0); handleRT.anchorMax = new Vector2(0, 1); // Stretch vertical
            // Actually standard slider handle is usually just a centered sprite
            handleRT.anchorMin = new Vector2(0.5f, 0.5f); handleRT.anchorMax = new Vector2(0.5f, 0.5f);
            handleRT.sizeDelta = new Vector2(60, 60); // Big square handle

            Image handleImg = handle.AddComponent<Image>();
            handleImg.color = Color.white;

            slider.targetGraphic = handleImg;
            slider.fillRect = fillRT;
            slider.handleRect = handleRT;
            slider.onValueChanged.AddListener(onValueChanged);

            return slider;
        }

        private void CreateQualityCycler(Transform parent, string label)
        {
            GameObject container = new GameObject("QualityContainer");
            container.transform.SetParent(parent, false);
            VerticalLayoutGroup vlg = container.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10;
            container.AddComponent<LayoutElement>().minHeight = 120;

            // Label
            GameObject lblObj = new GameObject("Label");
            lblObj.transform.SetParent(container.transform, false);
            TextMeshProUGUI lbl = lblObj.AddComponent<TextMeshProUGUI>();
            lbl.text = label; lbl.fontSize = 32; lbl.color = Color.white;

            // Button
            GameObject btnObj = new GameObject("Button");
            btnObj.transform.SetParent(container.transform, false);
            btnObj.AddComponent<LayoutElement>().minHeight = 70;
            Image img = btnObj.AddComponent<Image>();
            img.color = new Color(0.25f, 0.25f, 0.3f);
            Button btn = btnObj.AddComponent<Button>();

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform txtRT = txtObj.AddComponent<RectTransform>();
            txtRT.anchorMin = Vector2.zero; txtRT.anchorMax = Vector2.one;
            txtRT.offsetMin = Vector2.zero; txtRT.offsetMax = Vector2.zero;
            
            TextMeshProUGUI valTxt = txtObj.AddComponent<TextMeshProUGUI>();
            valTxt.fontSize = 32; valTxt.alignment = TextAlignmentOptions.Center; valTxt.color = Color.white;

            void UpdateLabel()
            {
                string[] names = QualitySettings.names;
                int current = QualitySettings.GetQualityLevel();
                valTxt.text = (current < names.Length) ? names[current] : "Unknown";
            }
            UpdateLabel();

            btn.onClick.AddListener(() => {
                int current = QualitySettings.GetQualityLevel();
                int next = (current + 1) % QualitySettings.names.Length;
                QualitySettings.SetQualityLevel(next);
                PlayerPrefs.SetInt(PREF_QUALITY, next);
                UpdateLabel();
            });
        }

        private void CreateToggle(Transform parent, string label, string prefKey, bool defaultValue)
        {
            GameObject container = new GameObject("ToggleContainer");
            container.transform.SetParent(parent, false);
            HorizontalLayoutGroup hlg = container.AddComponent<HorizontalLayoutGroup>();
            hlg.childControlWidth = true; hlg.childForceExpandWidth = true;
            container.AddComponent<LayoutElement>().minHeight = 80;

            // Label
            GameObject lblObj = new GameObject("Label");
            lblObj.transform.SetParent(container.transform, false);
            TextMeshProUGUI lbl = lblObj.AddComponent<TextMeshProUGUI>();
            lbl.text = label; lbl.fontSize = 32; lbl.color = Color.white; lbl.alignment = TextAlignmentOptions.MidlineLeft;

            // Checkbox
            GameObject checkObj = new GameObject("CheckBg");
            checkObj.transform.SetParent(container.transform, false);
            LayoutElement le = checkObj.AddComponent<LayoutElement>();
            le.minWidth = 80; le.preferredWidth = 80; le.flexibleWidth = 0;
            
            Image bg = checkObj.AddComponent<Image>();
            bg.color = new Color(0.2f, 0.2f, 0.2f);

            GameObject checkMark = new GameObject("CheckMark");
            checkMark.transform.SetParent(checkObj.transform, false);
            RectTransform cmRT = checkMark.AddComponent<RectTransform>();
            cmRT.anchorMin = new Vector2(0.1f, 0.1f); cmRT.anchorMax = new Vector2(0.9f, 0.9f);
            cmRT.offsetMin = Vector2.zero; cmRT.offsetMax = Vector2.zero;
            
            Image cmImg = checkMark.AddComponent<Image>();
            cmImg.color = Color.green;

            Button btn = checkObj.AddComponent<Button>();
            
            bool isOn = PlayerPrefs.GetInt(prefKey, defaultValue ? 1 : 0) == 1;
            cmImg.enabled = isOn;

            btn.onClick.AddListener(() => {
                isOn = !isOn;
                cmImg.enabled = isOn;
                PlayerPrefs.SetInt(prefKey, isOn ? 1 : 0);
            });
        }

        private void CreateButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick)
        {
            GameObject btnObj = new GameObject("Button_" + label);
            btnObj.transform.SetParent(parent, false);
            
            // Center the button horizontally
            RectTransform btnRT = btnObj.AddComponent<RectTransform>();
            btnRT.sizeDelta = new Vector2(400, 100);
            
            Image img = btnObj.AddComponent<Image>();
            img.color = new Color(0.8f, 0.2f, 0.2f);
            
            Button btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(onClick);

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform txtRT = txtObj.AddComponent<RectTransform>();
            txtRT.anchorMin = Vector2.zero; txtRT.anchorMax = Vector2.one;
            
            TextMeshProUGUI txt = txtObj.AddComponent<TextMeshProUGUI>();
            txt.text = label; txt.fontSize = 36; txt.fontStyle = FontStyles.Bold;
            txt.alignment = TextAlignmentOptions.Center; txt.color = Color.white;
        }
    }
}

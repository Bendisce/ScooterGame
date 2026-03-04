using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ScooterGame.Systems;
using System.Collections.Generic;

namespace ScooterGame.Garage
{
    public class GarageUIController : MonoBehaviour
    {
        public static GarageUIController Instance { get; private set; }

        [Header("References")]
        public GarageManager garageManager;
        
        private GameObject _garagePanel;
        private TextMeshProUGUI _moneyText;
        private TextMeshProUGUI _scooterNameText;
        private Button _buyButton;
        private TextMeshProUGUI _buyButtonText;
        private Button _selectButton;
        private TextMeshProUGUI _selectButtonText;

        // Stats UI
        private Dictionary<string, (Slider slider, Button btn, TextMeshProUGUI costText)> _statUI 
            = new Dictionary<string, (Slider, Button, TextMeshProUGUI)>();

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        private void Start()
        {
            if (garageManager == null)
                garageManager = FindFirstObjectByType<GarageManager>();

            if (garageManager == null)
            {
                Debug.LogError("GarageUIController: GarageManager not found!");
                return;
            }

            BuildUI();
            
            EconomyManager.Instance.OnMoneyChanged += UpdateMoneyUI;
            UpdateMoneyUI(EconomyManager.Instance.CurrentMoney);
            
            // Initial Refresh
            RefreshUI();
        }

        private void OnDestroy()
        {
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnMoneyChanged -= UpdateMoneyUI;
        }

        public void ShowGarage()
        {
            if (_garagePanel != null) _garagePanel.SetActive(true);
            
            // Hide Main Menu
            var mainMenu = FindFirstObjectByType<MainMenuController>();
            if (mainMenu != null) mainMenu.SetMenuVisibility(false);

            RefreshUI();
        }

        public void HideGarage()
        {
            if (_garagePanel != null) _garagePanel.SetActive(false);

            // Show Main Menu
            var mainMenu = FindFirstObjectByType<MainMenuController>();
            if (mainMenu != null) mainMenu.SetMenuVisibility(true);
        }

        private void UpdateMoneyUI(int money)
        {
            if (_moneyText != null)
                _moneyText.text = $"🪙 {money:N0}";
        }

        private void RefreshUI()
        {
            if (garageManager == null || garageManager.availableScooters.Count == 0) return;

            var data = garageManager.CurrentScooter;
            
            if (_scooterNameText != null)
                _scooterNameText.text = data.scooterName;

            bool isOwned = garageManager.IsOwned;
            bool isSelected = garageManager.IsSelected;

            // Buy / Select Buttons
            if (_buyButton != null)
            {
                _buyButton.gameObject.SetActive(!isOwned);
                if (!isOwned)
                {
                    _buyButtonText.text = $"SATIN AL (🪙 {data.basePrice:N0})";
                    _buyButton.interactable = EconomyManager.Instance.CurrentMoney >= data.basePrice;
                }
            }

            if (_selectButton != null)
            {
                _selectButton.gameObject.SetActive(isOwned);
                if (isOwned)
                {
                    _selectButton.interactable = !isSelected;
                    _selectButtonText.text = isSelected ? "SEÇİLDİ" : "SEÇ";
                }
            }

            // Stats
            UpdateStatUI("Speed", data.maxLevel);
            UpdateStatUI("Accel", data.maxLevel);
            UpdateStatUI("Handling", data.maxLevel);
            UpdateStatUI("Nitro", data.maxLevel);
        }

        private void UpdateStatUI(string stat, int maxLevel)
        {
            if (!_statUI.ContainsKey(stat)) return;

            var ui = _statUI[stat];
            
            float val = garageManager.GetTotalStat(stat);
            // Max olası değer: SuperMotors_9_ maxed Speed = 32 + 5*3 = 47
            ui.slider.value = val / 50f; // Normalize for display

            int level = garageManager.GetStatLevel(stat);
            int cost = garageManager.GetUpgradeCost(stat);
            bool canUpgrade = level < maxLevel && garageManager.IsOwned;

            ui.btn.interactable = canUpgrade && EconomyManager.Instance.CurrentMoney >= cost;
            
            if (level >= maxLevel)
                ui.costText.text = "MAX";
            else
                ui.costText.text = $"🪙 {cost:N0}";
        }

        // --- UI Builder ---

        private void BuildUI()
        {
            GameObject canvasGO = new GameObject("GarageCanvas");
            DontDestroyOnLoad(canvasGO);
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();

            _garagePanel = new GameObject("GaragePanel");
            _garagePanel.transform.SetParent(canvas.transform, false);
            RectTransform panelRT = _garagePanel.AddComponent<RectTransform>();
            panelRT.anchorMin = Vector2.zero; panelRT.anchorMax = Vector2.one;
            panelRT.offsetMin = Vector2.zero; panelRT.offsetMax = Vector2.zero;

            // Top Bar (Money & Back)
            CreateTopBar(_garagePanel.transform);

            // Bottom Panel (Stats & Controls)
            CreateBottomPanel(_garagePanel.transform);

            // Navigation Arrows (Left/Right)
            CreateNavButtons(_garagePanel.transform);
        }

        private void CreateTopBar(Transform parent)
        {
            GameObject topBar = new GameObject("TopBar");
            topBar.transform.SetParent(parent, false);
            RectTransform rt = topBar.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.sizeDelta = new Vector2(0, 150);
            rt.anchoredPosition = Vector2.zero;

            // Money Display
            GameObject moneyObj = new GameObject("MoneyDisplay");
            moneyObj.transform.SetParent(topBar.transform, false);
            RectTransform moneyRT = moneyObj.AddComponent<RectTransform>();
            moneyRT.anchorMin = new Vector2(1, 0.5f); moneyRT.anchorMax = new Vector2(1, 0.5f);
            moneyRT.pivot = new Vector2(1, 0.5f);
            moneyRT.anchoredPosition = new Vector2(-50, 0);
            
            _moneyText = moneyObj.AddComponent<TextMeshProUGUI>();
            _moneyText.fontSize = 48;
            _moneyText.color = Color.green;
            _moneyText.alignment = TextAlignmentOptions.Right;
            _moneyText.text = "$ 0";

            // Close Button
            GameObject closeBtn = new GameObject("CloseButton");
            closeBtn.transform.SetParent(topBar.transform, false);
            RectTransform closeRT = closeBtn.AddComponent<RectTransform>();
            closeRT.anchorMin = new Vector2(0, 0.5f); closeRT.anchorMax = new Vector2(0, 0.5f);
            closeRT.pivot = new Vector2(0, 0.5f);
            closeRT.anchoredPosition = new Vector2(50, 0);
            closeRT.sizeDelta = new Vector2(100, 100);

            Image img = closeBtn.AddComponent<Image>();
            img.color = Color.red;
            Button btn = closeBtn.AddComponent<Button>();
            btn.onClick.AddListener(() => HideGarage());

            GameObject xTxt = new GameObject("X");
            xTxt.transform.SetParent(closeBtn.transform, false);
            RectTransform xRT = xTxt.AddComponent<RectTransform>();
            xRT.anchorMin = Vector2.zero; xRT.anchorMax = Vector2.one;
            TextMeshProUGUI txt = xTxt.AddComponent<TextMeshProUGUI>();
            txt.text = "X"; txt.fontSize = 60; txt.alignment = TextAlignmentOptions.Center;
        }

        private void CreateBottomPanel(Transform parent)
        {
            GameObject bottomPanel = new GameObject("BottomPanel");
            bottomPanel.transform.SetParent(parent, false);
            RectTransform rt = bottomPanel.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 0.4f); // Bottom 40%
            rt.pivot = new Vector2(0.5f, 0);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            Image bg = bottomPanel.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.8f);

            // Scooter Name
            GameObject nameObj = new GameObject("ScooterName");
            nameObj.transform.SetParent(bottomPanel.transform, false);
            RectTransform nameRT = nameObj.AddComponent<RectTransform>();
            nameRT.anchorMin = new Vector2(0, 1); nameRT.anchorMax = new Vector2(1, 1);
            nameRT.pivot = new Vector2(0.5f, 1);
            nameRT.anchoredPosition = new Vector2(0, -20);
            nameRT.sizeDelta = new Vector2(0, 80);

            _scooterNameText = nameObj.AddComponent<TextMeshProUGUI>();
            _scooterNameText.fontSize = 56;
            _scooterNameText.fontStyle = FontStyles.Bold;
            _scooterNameText.alignment = TextAlignmentOptions.Center;
            _scooterNameText.color = Color.white;

            // Stats Container
            GameObject statsContainer = new GameObject("StatsContainer");
            statsContainer.transform.SetParent(bottomPanel.transform, false);
            RectTransform statsRT = statsContainer.AddComponent<RectTransform>();
            statsRT.anchorMin = new Vector2(0.1f, 0.2f); statsRT.anchorMax = new Vector2(0.9f, 0.8f);
            statsRT.offsetMin = Vector2.zero; statsRT.offsetMax = Vector2.zero;

            VerticalLayoutGroup vlg = statsContainer.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 15;
            vlg.childControlHeight = true; vlg.childForceExpandHeight = false;

            CreateStatRow(statsContainer.transform, "HIZ", "Speed");
            CreateStatRow(statsContainer.transform, "İVME", "Accel");
            CreateStatRow(statsContainer.transform, "KONTROL", "Handling");
            CreateStatRow(statsContainer.transform, "NİTRO", "Nitro");

            // Action Buttons Area
            GameObject actionArea = new GameObject("ActionArea");
            actionArea.transform.SetParent(bottomPanel.transform, false);
            RectTransform actionRT = actionArea.AddComponent<RectTransform>();
            actionRT.anchorMin = new Vector2(0, 0); actionRT.anchorMax = new Vector2(1, 0.2f);
            actionRT.offsetMin = Vector2.zero; actionRT.offsetMax = Vector2.zero;

            // Buy Button
            _buyButton = CreateActionButton(actionArea.transform, "SATIN AL", Color.green, () => {
                if (garageManager.BuyCurrentScooter()) RefreshUI();
            }, out _buyButtonText);
            
            // Select Button
            _selectButton = CreateActionButton(actionArea.transform, "SEÇ", Color.cyan, () => {
                garageManager.SelectCurrentScooter();
                RefreshUI();
            }, out _selectButtonText);
        }

        private void CreateStatRow(Transform parent, string label, string statKey)
        {
            GameObject row = new GameObject("Row_" + statKey);
            row.transform.SetParent(parent, false);
            row.AddComponent<LayoutElement>().minHeight = 60;
            HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 20;
            hlg.childControlWidth = true; hlg.childForceExpandWidth = true;

            // Label
            GameObject lblObj = new GameObject("Label");
            lblObj.transform.SetParent(row.transform, false);
            TextMeshProUGUI lbl = lblObj.AddComponent<TextMeshProUGUI>();
            lbl.text = label; lbl.fontSize = 28; lbl.color = Color.white;
            lbl.alignment = TextAlignmentOptions.MidlineLeft;

            // Slider
            GameObject sliderObj = new GameObject("Slider");
            sliderObj.transform.SetParent(row.transform, false);
            Slider slider = sliderObj.AddComponent<Slider>();
            
            GameObject bg = new GameObject("Background");
            bg.transform.SetParent(sliderObj.transform, false);
            RectTransform bgRT = bg.AddComponent<RectTransform>();
            bgRT.anchorMin = new Vector2(0, 0.25f); bgRT.anchorMax = new Vector2(1, 0.75f);
            bgRT.offsetMin = Vector2.zero; bgRT.offsetMax = Vector2.zero;
            Image bgImg = bg.AddComponent<Image>();
            bgImg.color = new Color(0.3f, 0.3f, 0.3f);

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform fillAreaRT = fillArea.AddComponent<RectTransform>();
            fillAreaRT.anchorMin = new Vector2(0, 0.25f); fillAreaRT.anchorMax = new Vector2(1, 0.75f);
            fillAreaRT.offsetMin = Vector2.zero; fillAreaRT.offsetMax = Vector2.zero;

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fillRT = fill.AddComponent<RectTransform>();
            fillRT.sizeDelta = Vector2.zero;
            Image fillImg = fill.AddComponent<Image>();
            fillImg.color = Color.yellow;

            slider.fillRect = fillRT;
            slider.interactable = false; // Display only

            // Upgrade Button
            GameObject btnObj = new GameObject("UpgradeBtn");
            btnObj.transform.SetParent(row.transform, false);
            LayoutElement le = btnObj.AddComponent<LayoutElement>();
            le.minWidth = 150; le.preferredWidth = 150; le.flexibleWidth = 0;

            Image btnImg = btnObj.AddComponent<Image>();
            btnImg.color = new Color(0.2f, 0.6f, 1f);
            Button btn = btnObj.AddComponent<Button>();
            
            GameObject costObj = new GameObject("Cost");
            costObj.transform.SetParent(btnObj.transform, false);
            RectTransform costRT = costObj.AddComponent<RectTransform>();
            costRT.anchorMin = Vector2.zero; costRT.anchorMax = Vector2.one;
            TextMeshProUGUI costTxt = costObj.AddComponent<TextMeshProUGUI>();
            costTxt.fontSize = 24; costTxt.alignment = TextAlignmentOptions.Center; costTxt.color = Color.white;

            btn.onClick.AddListener(() => {
                if (garageManager.UpgradeStat(statKey)) RefreshUI();
            });

            _statUI[statKey] = (slider, btn, costTxt);
        }

        private Button CreateActionButton(Transform parent, string label, Color color, UnityEngine.Events.UnityAction onClick, out TextMeshProUGUI textComp)
        {
            GameObject btnObj = new GameObject("Btn_" + label);
            btnObj.transform.SetParent(parent, false);
            
            // Center it
            RectTransform rt = btnObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(400, 100);
            
            Image img = btnObj.AddComponent<Image>();
            img.color = color;
            
            Button btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(onClick);

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform txtRT = txtObj.AddComponent<RectTransform>();
            txtRT.anchorMin = Vector2.zero; txtRT.anchorMax = Vector2.one;
            
            textComp = txtObj.AddComponent<TextMeshProUGUI>();
            textComp.text = label; textComp.fontSize = 36; textComp.fontStyle = FontStyles.Bold;
            textComp.alignment = TextAlignmentOptions.Center; textComp.color = Color.black;

            return btn;
        }

        private void CreateNavButtons(Transform parent)
        {
            // Left Arrow
            CreateArrow(parent, true, () => {
                garageManager.PrevScooter();
                RefreshUI();
            });

            // Right Arrow
            CreateArrow(parent, false, () => {
                garageManager.NextScooter();
                RefreshUI();
            });
        }

        private void CreateArrow(Transform parent, bool isLeft, UnityEngine.Events.UnityAction onClick)
        {
            GameObject arrow = new GameObject(isLeft ? "LeftArrow" : "RightArrow");
            arrow.transform.SetParent(parent, false);
            RectTransform rt = arrow.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(isLeft ? 0 : 1, 0.5f);
            rt.anchorMax = new Vector2(isLeft ? 0 : 1, 0.5f);
            rt.pivot = new Vector2(isLeft ? 0 : 1, 0.5f);
            rt.anchoredPosition = new Vector2(isLeft ? 20 : -20, 0);
            rt.sizeDelta = new Vector2(100, 200);

            Image img = arrow.AddComponent<Image>();
            img.color = new Color(1, 1, 1, 0.5f);
            Button btn = arrow.AddComponent<Button>();
            btn.onClick.AddListener(onClick);

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(arrow.transform, false);
            RectTransform txtRT = txtObj.AddComponent<RectTransform>();
            txtRT.anchorMin = Vector2.zero; txtRT.anchorMax = Vector2.one;
            TextMeshProUGUI txt = txtObj.AddComponent<TextMeshProUGUI>();
            txt.text = isLeft ? "<" : ">";
            txt.fontSize = 80; txt.alignment = TextAlignmentOptions.Center;
        }
    }
}

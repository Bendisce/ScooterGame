using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ScooterGame.Shop
{
    /// <summary>
    /// Mağaza UI'ını runtime'da dinamik olarak oluşturur
    /// </summary>
    public class ShopUIBuilder : MonoBehaviour
    {
        [SerializeField] private ShopCatalog shopCatalog;
        
        private bool _hasBuilt;
        private GameObject _shopCanvas;
        
        // UI Sabitleri
        private static readonly Vector2 ReferenceResolution = new Vector2(1920, 1080);
        private static readonly Color PanelBgColor = new Color(0.05f, 0.05f, 0.12f, 0.97f);
        private static readonly Color TopBarColor = new Color(0.1f, 0.1f, 0.2f, 1f);
        private static readonly Color GoldTextColor = new Color(1f, 0.85f, 0.2f);
        private static readonly Color CloseButtonColor = new Color(0.85f, 0.2f, 0.2f);
        private static readonly Color TabInactiveColor = new Color(0.3f, 0.3f, 0.4f);
        private static readonly Color ItemBgColor = new Color(0.15f, 0.15f, 0.25f, 0.9f);
        private static readonly Color ActionButtonColor = new Color(0.2f, 0.65f, 0.9f);
        
        private void Start()
        {
            BuildShopUI();
        }
        
        public void BuildShopUI()
        {
            if (_hasBuilt) return;
            _hasBuilt = true;
            
            if (ShopUIManager.Instance != null) return;
            
            CreateShopCanvas();
        }
        
        private void CreateShopCanvas()
        {
            _shopCanvas = new GameObject("ShopCanvas");
            DontDestroyOnLoad(_shopCanvas);
            
            Canvas canvas = _shopCanvas.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 110;
            
            CanvasScaler scaler = _shopCanvas.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;
            
            _shopCanvas.AddComponent<GraphicRaycaster>();
            
            GameObject panel = CreatePanel(_shopCanvas.transform);
            var shopManager = panel.AddComponent<ShopUIManager>();
            
            SetPrivateField(shopManager, "shopCatalog", shopCatalog);
            SetPrivateField(shopManager, "shopPanel", panel);
            
            CreateTopBar(panel.transform, shopManager);
            CreateTabButtons(panel.transform, shopManager);
            CreateContentArea(panel.transform, shopManager);
            
            panel.SetActive(false);
        }
        
        private GameObject CreatePanel(Transform parent)
        {
            GameObject panel = new GameObject("ShopPanel");
            panel.transform.SetParent(parent, false);
            
            Image img = panel.AddComponent<Image>();
            img.color = PanelBgColor;
            
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            
            return panel;
        }
        
        private void CreateTopBar(Transform parent, ShopUIManager manager)
        {
            GameObject topBar = CreateUIElement("TopBar", parent);
            SetupRectTransform(topBar, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, 120), Vector2.zero);
            topBar.AddComponent<Image>().color = TopBarColor;
            
            CreateTitleText(topBar.transform, manager);
            CreateGoldText(topBar.transform, manager);
            CreateCloseButton(topBar.transform, manager);
        }
        
        private void CreateTitleText(Transform parent, ShopUIManager manager)
        {
            GameObject titleObj = CreateTextObject(parent, "MAGAZA", 48, TextAlignmentOptions.Left);
            SetupRectTransform(titleObj, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(400, 60), new Vector2(40, 0));
            titleObj.GetComponent<TMP_Text>().fontStyle = FontStyles.Bold;
            SetPrivateField(manager, "titleText", titleObj.GetComponent<TMP_Text>());
        }
        
        private void CreateGoldText(Transform parent, ShopUIManager manager)
        {
            GameObject goldObj = CreateTextObject(parent, "0 Altin", 36, TextAlignmentOptions.Right);
            SetupRectTransform(goldObj, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(250, 50), new Vector2(-150, 0));
            goldObj.GetComponent<TMP_Text>().color = GoldTextColor;
            SetPrivateField(manager, "goldText", goldObj.GetComponent<TMP_Text>());
        }
        
        private void CreateCloseButton(Transform parent, ShopUIManager manager)
        {
            GameObject closeBtn = CreateButtonObject(parent, "X", new Vector2(80, 80));
            SetupRectTransform(closeBtn, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(80, 80), new Vector2(-30, 0));
            closeBtn.GetComponent<Image>().color = CloseButtonColor;
            SetPrivateField(manager, "closeButton", closeBtn.GetComponent<Button>());
        }
        
        private void CreateTabButtons(Transform parent, ShopUIManager manager)
        {
            GameObject tabContainer = CreateUIElement("TabContainer", parent);
            SetupRectTransform(tabContainer, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, 70), new Vector2(0, -130));
            
            HorizontalLayoutGroup layout = tabContainer.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 20;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            
            Vector2 tabSize = new Vector2(220, 60);
            GameObject soundsBtn = CreateTabButton(tabContainer.transform, "SESLER", tabSize);
            GameObject accessoriesBtn = CreateTabButton(tabContainer.transform, "AKSESUARLAR", tabSize);
            GameObject powerUpsBtn = CreateTabButton(tabContainer.transform, "GUCLENDIRMELER", tabSize);
            GameObject memesBtn = CreateTabButton(tabContainer.transform, "MEME'LER", tabSize);
            
            SetPrivateField(manager, "soundsTabButton", soundsBtn.GetComponent<Button>());
            SetPrivateField(manager, "accessoriesTabButton", accessoriesBtn.GetComponent<Button>());
            SetPrivateField(manager, "powerUpsTabButton", powerUpsBtn.GetComponent<Button>());
            SetPrivateField(manager, "memesTabButton", memesBtn.GetComponent<Button>());
            
            // Meme alt kategori butonları
            CreateMemeSubTabs(parent, manager);
        }
        
        private void CreateMemeSubTabs(Transform parent, ShopUIManager manager)
        {
            GameObject subTabContainer = CreateUIElement("MemeSubTabContainer", parent);
            SetupRectTransform(subTabContainer, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, 50), new Vector2(0, -205));
            
            HorizontalLayoutGroup layout = subTabContainer.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 15;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            
            Vector2 subTabSize = new Vector2(180, 45);
            GameObject turkishBtn = CreateSubTabButton(subTabContainer.transform, "\ud83c\uddf9\ud83c\uddf7 TURKCE", subTabSize);
            GameObject globalBtn = CreateSubTabButton(subTabContainer.transform, "\ud83c\udf0d KURESEL", subTabSize);
            
            SetPrivateField(manager, "memeSubTabContainer", subTabContainer);
            SetPrivateField(manager, "memeTurkishButton", turkishBtn.GetComponent<Button>());
            SetPrivateField(manager, "memeGlobalButton", globalBtn.GetComponent<Button>());
            
            // Başlangıçta gizle (sadece Meme sekmesinde görünür)
            subTabContainer.SetActive(false);
        }
        
        private GameObject CreateSubTabButton(Transform parent, string text, Vector2 size)
        {
            GameObject btn = CreateUIElement(text + "SubTab", parent);
            Image img = btn.AddComponent<Image>();
            img.color = new Color(0.25f, 0.25f, 0.35f);
            
            Button button = btn.AddComponent<Button>();
            button.targetGraphic = img;
            
            LayoutElement le = btn.AddComponent<LayoutElement>();
            le.minWidth = size.x;
            le.minHeight = size.y;
            le.preferredWidth = size.x;
            le.preferredHeight = size.y;
            
            GameObject txtObj = CreateTextObject(btn.transform, text, 18, TextAlignmentOptions.Center);
            txtObj.GetComponent<TMP_Text>().fontStyle = FontStyles.Bold;
            SetupRectTransform(txtObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            
            return btn;
        }
        
        private void CreateContentArea(Transform parent, ShopUIManager manager)
        {
            GameObject scrollView = CreateUIElement("ScrollView", parent);
            SetupRectTransform(scrollView, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.78f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            ScrollRect scrollRect = scrollView.AddComponent<ScrollRect>();
            
            GameObject viewport = CreateViewport(scrollView.transform);
            GameObject content = CreateContent(viewport.transform);
            
            scrollRect.content = content.GetComponent<RectTransform>();
            scrollRect.viewport = viewport.GetComponent<RectTransform>();
            scrollRect.vertical = true;
            scrollRect.horizontal = false;
            scrollRect.scrollSensitivity = 25;
            
            SetPrivateField(manager, "contentContainer", content.transform);
            
            GameObject template = CreateItemTemplate(content.transform);
            SetPrivateField(manager, "itemTemplatePrefab", template);
        }
        
        private GameObject CreateViewport(Transform parent)
        {
            GameObject viewport = CreateUIElement("Viewport", parent);
            SetupRectTransform(viewport, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            viewport.AddComponent<Mask>();
            viewport.AddComponent<Image>().color = new Color(1, 1, 1, 0.02f);
            return viewport;
        }
        
        private GameObject CreateContent(Transform parent)
        {
            GameObject content = CreateUIElement("Content", parent);
            RectTransform contentRT = content.GetComponent<RectTransform>();
            contentRT.anchorMin = new Vector2(0, 1);
            contentRT.anchorMax = new Vector2(1, 1);
            contentRT.pivot = new Vector2(0.5f, 1);
            contentRT.sizeDelta = Vector2.zero;
            
            VerticalLayoutGroup layout = content.AddComponent<VerticalLayoutGroup>();
            layout.childControlHeight = false;
            layout.childForceExpandHeight = false;
            layout.spacing = 15;
            layout.padding = new RectOffset(15, 15, 15, 15);
            
            ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            
            return content;
        }
        
        private GameObject CreateItemTemplate(Transform parent)
        {
            GameObject item = CreateUIElement("ItemTemplate", parent);
            item.AddComponent<Image>().color = ItemBgColor;
            
            LayoutElement le = item.AddComponent<LayoutElement>();
            le.minHeight = 90;
            le.preferredHeight = 90;
            
            CreateItemIcon(item.transform);
            CreateItemNameText(item.transform);
            CreateItemDescText(item.transform);
            CreateItemPriceText(item.transform);
            CreateItemCountText(item.transform);
            CreateItemActionButton(item.transform);
            CreateItemPreviewButton(item.transform);
            
            item.SetActive(false);
            return item;
        }
        
        private void CreateItemIcon(Transform parent)
        {
            GameObject icon = CreateUIElement("Icon", parent);
            icon.AddComponent<Image>().color = new Color(0.4f, 0.4f, 0.5f);
            SetupRectTransform(icon, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(70, 70), new Vector2(15, 0));
        }
        
        private void CreateItemNameText(Transform parent)
        {
            GameObject nameObj = CreateTextObject(parent, "Item Name", 28, TextAlignmentOptions.Left);
            nameObj.name = "NameText";
            nameObj.GetComponent<TMP_Text>().fontStyle = FontStyles.Bold;
            SetupRectTransform(nameObj, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(400, 35), new Vector2(100, 10));
        }
        
        private void CreateItemDescText(Transform parent)
        {
            GameObject descObj = CreateTextObject(parent, "Description", 20, TextAlignmentOptions.Left);
            descObj.name = "DescriptionText";
            descObj.GetComponent<TMP_Text>().color = new Color(0.7f, 0.7f, 0.8f);
            SetupRectTransform(descObj, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(400, 25), new Vector2(100, -18));
        }
        
        private void CreateItemPriceText(Transform parent)
        {
            GameObject priceObj = CreateTextObject(parent, "100 Altin", 26, TextAlignmentOptions.Right);
            priceObj.name = "PriceText";
            priceObj.GetComponent<TMP_Text>().color = GoldTextColor;
            SetupRectTransform(priceObj, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(150, 35), new Vector2(-190, 0));
        }
        
        private void CreateItemCountText(Transform parent)
        {
            GameObject countObj = CreateTextObject(parent, "x0", 22, TextAlignmentOptions.Right);
            countObj.name = "CountText";
            countObj.GetComponent<TMP_Text>().color = new Color(0.6f, 0.9f, 0.6f);
            SetupRectTransform(countObj, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(80, 25), new Vector2(-190, -20));
            countObj.SetActive(false);
        }
        
        private void CreateItemActionButton(Transform parent)
        {
            GameObject actionBtn = CreateButtonObject(parent, "SATIN AL", new Vector2(150, 55));
            actionBtn.name = "ActionButton";
            actionBtn.GetComponent<Image>().color = ActionButtonColor;
            SetupRectTransform(actionBtn, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(150, 55), new Vector2(-20, 0));
        }
        
        private void CreateItemPreviewButton(Transform parent)
        {
            GameObject previewBtn = CreateButtonObject(parent, "Dinle", new Vector2(80, 40));
            previewBtn.name = "PreviewButton";
            previewBtn.GetComponent<Image>().color = new Color(0.5f, 0.5f, 0.6f);
            SetupRectTransform(previewBtn, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(80, 40), new Vector2(-180, 0));
            previewBtn.SetActive(false);
        }
        
        private GameObject CreateTabButton(Transform parent, string text, Vector2 size)
        {
            GameObject btn = CreateUIElement(text + "Tab", parent);
            btn.AddComponent<Image>().color = TabInactiveColor;
            
            Button button = btn.AddComponent<Button>();
            button.targetGraphic = btn.GetComponent<Image>();
            
            LayoutElement le = btn.AddComponent<LayoutElement>();
            le.minWidth = size.x;
            le.minHeight = size.y;
            le.preferredWidth = size.x;
            le.preferredHeight = size.y;
            
            GameObject txtObj = CreateTextObject(btn.transform, text, 22, TextAlignmentOptions.Center);
            txtObj.GetComponent<TMP_Text>().fontStyle = FontStyles.Bold;
            SetupRectTransform(txtObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            
            return btn;
        }
        
        private GameObject CreateUIElement(string name, Transform parent)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.AddComponent<RectTransform>();
            return obj;
        }
        
        private void SetupRectTransform(GameObject obj, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 sizeDelta, Vector2 anchoredPos)
        {
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.sizeDelta = sizeDelta;
            rt.anchoredPosition = anchoredPos;
        }
        
        private GameObject CreateTextObject(Transform parent, string text, int fontSize, TextAlignmentOptions alignment)
        {
            GameObject obj = new GameObject("Text");
            obj.transform.SetParent(parent, false);
            
            TMP_Text tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = Color.white;
            
            obj.GetComponent<RectTransform>().sizeDelta = new Vector2(200, 40);
            return obj;
        }
        
        private GameObject CreateButtonObject(Transform parent, string label, Vector2 size)
        {
            GameObject obj = new GameObject("Button");
            obj.transform.SetParent(parent, false);
            
            Image img = obj.AddComponent<Image>();
            img.color = Color.white;
            
            Button btn = obj.AddComponent<Button>();
            btn.targetGraphic = img;
            
            obj.GetComponent<RectTransform>().sizeDelta = size;
            
            GameObject txtObj = CreateTextObject(obj.transform, label, 20, TextAlignmentOptions.Center);
            txtObj.GetComponent<TMP_Text>().color = Color.white;
            txtObj.GetComponent<TMP_Text>().fontStyle = FontStyles.Bold;
            SetupRectTransform(txtObj, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            
            return obj;
        }
        
        private void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, 
                System.Reflection.BindingFlags.NonPublic | 
                System.Reflection.BindingFlags.Instance);
            field?.SetValue(target, value);
        }
    }
}

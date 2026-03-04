using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ScooterGame.UI;
using System.Linq;

namespace ScooterGame.UI
{
    public class StoreUiBuilder : MonoBehaviour
    {
        [SerializeField] private MainMenuController mainMenu;
        private bool _hasBuilt = false;

        private void Start()
        {
            if (mainMenu == null) mainMenu = GetComponent<MainMenuController>();
            
            CreateStoreButton();
            CreateStorePanel();
        }

        private void CreateStoreButton()
        {
            // 1. Check if any button already has the Store action (if using MainMenuButton)
            var menuButtons = FindObjectsByType<MainMenuButton>(FindObjectsSortMode.None);
            foreach (var mb in menuButtons)
            {
                // We need to check the serialized field 'action' via reflection or just assume if name is StoreButton
                if (mb.name.Contains("Store") || mb.gameObject.name.Contains("Store"))
                {
                    Debug.Log("[StoreUiBuilder] Store button seems to exist (by name), skipping creation.");
                    return;
                }
            }

            // 2. Fallback check by name in children of canvas
            if (transform.root.GetComponentsInChildren<Button>(true).Any(b => b.name == "StoreButton"))
            {
                 Debug.Log("[StoreUiBuilder] StoreButton found in hierarchy, skipping creation.");
                 return;
            }

            // Find Garage Button to place Store Button below it
            // Assuming Garage Button is named "GarageButton" or similar
            var buttons = FindObjectsByType<Button>(FindObjectsSortMode.None);
            Button garageBtn = null;
            foreach (var btn in buttons)
            {
                if (btn.name.Contains("Garage") || btn.GetComponentInChildren<TMP_Text>()?.text.Contains("Garage") == true)
                {
                    garageBtn = btn;
                    break;
                }
            }

            if (garageBtn != null)
            {
                // Check if Store button already exists
                if (garageBtn.transform.parent.Find("StoreButton") != null) return;

                GameObject storeBtnObj = Instantiate(garageBtn.gameObject, garageBtn.transform.parent);
                storeBtnObj.name = "StoreButton";
                
                // Move it down
                storeBtnObj.transform.SetSiblingIndex(garageBtn.transform.GetSiblingIndex() + 1);

                // Check if parent has a layout group
                var layoutGroup = garageBtn.transform.parent.GetComponent<UnityEngine.UI.LayoutGroup>();
                if (layoutGroup == null)
                {
                    // No layout group, manually move the button down
                    var garageRect = garageBtn.GetComponent<RectTransform>();
                    var storeRect = storeBtnObj.GetComponent<RectTransform>();
                    
                    if (garageRect != null && storeRect != null)
                    {
                        float height = garageRect.rect.height > 0 ? garageRect.rect.height : 60f;
                        float spacing = 20f;
                        
                        Vector2 newPos = garageRect.anchoredPosition;
                        newPos.y -= (height + spacing);
                        storeRect.anchoredPosition = newPos;
                    }
                }

                var text = storeBtnObj.GetComponentInChildren<TMP_Text>();
                if (text != null) text.text = "STORE";

                var btn = storeBtnObj.GetComponent<Button>();
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => mainMenu.OpenStore());
            }
        }

        public void CreateStorePanel()
        {
            if (_hasBuilt) return;

            // Check for existing panel (active or inactive)
            var existing = Resources.FindObjectsOfTypeAll<StoreUIController>();
            if (existing != null && existing.Length > 0)
            {
                foreach (var e in existing)
                {
                    if (!string.IsNullOrEmpty(e.gameObject.scene.name)) 
                    {
                        Debug.Log("[StoreUiBuilder] StorePanel already exists, skipping creation.");
                        _hasBuilt = true;
                        return;
                    }
                }
            }

            var obj = GameObject.Find("StorePanel");
            if (obj != null) 
            {
                if (obj.GetComponent<StoreUIController>() == null)
                {
                    Debug.Log("[StoreUiBuilder] Found StorePanel but missing controller. Adding it.");
                    obj.AddComponent<StoreUIController>();
                }
                _hasBuilt = true;
                return;
            }

            _hasBuilt = true;

            // Create dedicated Canvas for Store to match Garage style
            GameObject canvasGO = new GameObject("StoreCanvas");
            DontDestroyOnLoad(canvasGO);
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 105; // Slightly above Garage if needed

            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();

            GameObject panel = new GameObject("StorePanel");
            panel.transform.SetParent(canvasGO.transform, false);
            
            // Full screen background
            var img = panel.AddComponent<Image>();
            img.color = new Color(0.05f, 0.05f, 0.1f, 0.95f); // Dark blue-ish background
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            // Controller
            var controller = panel.AddComponent<StoreUIController>();

            // --- Top Bar ---
            GameObject topBar = new GameObject("TopBar");
            topBar.transform.SetParent(panel.transform, false);
            RectTransform topRT = topBar.AddComponent<RectTransform>();
            topRT.anchorMin = new Vector2(0, 1); topRT.anchorMax = new Vector2(1, 1);
            topRT.pivot = new Vector2(0.5f, 1);
            topRT.sizeDelta = new Vector2(0, 150);
            topRT.anchoredPosition = Vector2.zero;

            // Title
            var titleObj = CreateText(topBar, "AUDIO STORE", Vector2.zero, 60);
            var titleRT = titleObj.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0, 0.5f); titleRT.anchorMax = new Vector2(0, 0.5f);
            titleRT.pivot = new Vector2(0, 0.5f);
            titleRT.anchoredPosition = new Vector2(60, 0);
            titleRT.sizeDelta = new Vector2(500, 80);
            var titleText = titleObj.GetComponent<TMP_Text>();
            titleText.alignment = TextAlignmentOptions.Left;
            titleText.fontStyle = FontStyles.Bold;

            // Balance
            var balanceObj = CreateText(topBar, "0 Gold", Vector2.zero, 48);
            var balanceRT = balanceObj.GetComponent<RectTransform>();
            balanceRT.anchorMin = new Vector2(1, 0.5f); balanceRT.anchorMax = new Vector2(1, 0.5f);
            balanceRT.pivot = new Vector2(1, 0.5f);
            balanceRT.anchoredPosition = new Vector2(-180, 0); // Left of close button
            var balanceText = balanceObj.GetComponent<TMP_Text>();
            balanceText.color = new Color(0.2f, 1f, 0.2f); // Bright Green
            balanceText.alignment = TextAlignmentOptions.Right;
            balanceText.fontStyle = FontStyles.Bold;
            SetPrivateField(controller, "balanceText", balanceText);

            // Close Button
            GameObject closeBtnObj = new GameObject("CloseButton");
            closeBtnObj.transform.SetParent(topBar.transform, false);
            RectTransform closeRT = closeBtnObj.AddComponent<RectTransform>();
            closeRT.anchorMin = new Vector2(1, 0.5f); closeRT.anchorMax = new Vector2(1, 0.5f);
            closeRT.pivot = new Vector2(1, 0.5f);
            closeRT.anchoredPosition = new Vector2(-40, 0);
            closeRT.sizeDelta = new Vector2(80, 80);

            Image closeImg = closeBtnObj.AddComponent<Image>();
            closeImg.color = new Color(0.9f, 0.2f, 0.2f);
            Button closeBtn = closeBtnObj.AddComponent<Button>();
            
            // Ensure button is interactable and raycast target is on
            closeImg.raycastTarget = true;
            closeBtn.interactable = true;
            
            // Directly add listener here as backup - panel reference for closure
            var panelRef = panel;
            closeBtn.onClick.AddListener(() => {
                if (panelRef != null) panelRef.SetActive(false);
            });
            
            GameObject xTxt = CreateText(closeBtnObj, "X", Vector2.zero, 50);
            xTxt.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            xTxt.GetComponent<TMP_Text>().fontStyle = FontStyles.Bold;
            // Ensure text doesn't block raycasts
            xTxt.GetComponent<TMP_Text>().raycastTarget = false;
            
            SetPrivateField(controller, "closeButton", closeBtn);

            // --- Tabs ---
            GameObject tabsObj = new GameObject("Tabs");
            tabsObj.transform.SetParent(panel.transform, false);
            var tabsRect = tabsObj.AddComponent<RectTransform>();
            tabsRect.anchorMin = new Vector2(0, 1); tabsRect.anchorMax = new Vector2(1, 1);
            tabsRect.pivot = new Vector2(0.5f, 1);
            tabsRect.anchoredPosition = new Vector2(0, -150);
            tabsRect.sizeDelta = new Vector2(0, 80);
            
            var tabsLayout = tabsObj.AddComponent<HorizontalLayoutGroup>();
            tabsLayout.childAlignment = TextAnchor.MiddleCenter;
            tabsLayout.spacing = 40;
            tabsLayout.childControlWidth = false;
            tabsLayout.childControlHeight = false;

            var engineBtn = CreateStyledButton(tabsObj, "ENGINE", new Vector2(250, 70));
            var announcerBtn = CreateStyledButton(tabsObj, "ANNOUNCER", new Vector2(250, 70));
            var gameOverBtn = CreateStyledButton(tabsObj, "GAME OVER", new Vector2(250, 70));
            var goldBtn = CreateStyledButton(tabsObj, "💰 ALTIN", new Vector2(250, 70));
            
            // Gold button special styling
            var goldBtnImg = goldBtn.GetComponent<Image>();
            if (goldBtnImg != null) goldBtnImg.color = new Color(0.9f, 0.7f, 0.1f);

            SetPrivateField(controller, "engineTabBtn", engineBtn.GetComponent<Button>());
            SetPrivateField(controller, "announcerTabBtn", announcerBtn.GetComponent<Button>());
            SetPrivateField(controller, "gameOverTabBtn", gameOverBtn.GetComponent<Button>());
            SetPrivateField(controller, "goldTabBtn", goldBtn.GetComponent<Button>());

            // --- Content Scroll View ---
            GameObject scrollObj = new GameObject("Scroll View");
            scrollObj.transform.SetParent(panel.transform, false);
            var sRect = scrollObj.AddComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0.1f, 0.1f);
            sRect.anchorMax = new Vector2(0.9f, 0.8f); // Below tabs
            sRect.offsetMin = Vector2.zero;
            sRect.offsetMax = new Vector2(0, -20); // Extra padding from top

            var scrollRect = scrollObj.AddComponent<ScrollRect>();
            
            // Viewport
            GameObject viewport = new GameObject("Viewport");
            viewport.transform.SetParent(scrollObj.transform, false);
            var vRect = viewport.AddComponent<RectTransform>();
            vRect.anchorMin = Vector2.zero;
            vRect.anchorMax = Vector2.one;
            vRect.offsetMin = Vector2.zero;
            vRect.offsetMax = Vector2.zero;
            viewport.AddComponent<Mask>();
            viewport.AddComponent<Image>().color = new Color(1,1,1,0.02f);

            // Content
            GameObject content = new GameObject("Content");
            content.transform.SetParent(viewport.transform, false);
            var cRect = content.AddComponent<RectTransform>();
            cRect.anchorMin = new Vector2(0, 1);
            cRect.anchorMax = new Vector2(1, 1);
            cRect.pivot = new Vector2(0.5f, 1);
            
            var layout = content.AddComponent<VerticalLayoutGroup>();
            layout.childControlHeight = false;
            layout.childForceExpandHeight = false;
            layout.spacing = 20;
            layout.padding = new RectOffset(20, 20, 20, 20);
            
            var fitter = content.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.content = cRect;
            scrollRect.viewport = vRect;
            scrollRect.vertical = true;
            scrollRect.horizontal = false;
            scrollRect.scrollSensitivity = 30;

            SetPrivateField(controller, "contentContainer", content.transform);

            // Item Template
            GameObject template = CreateItemTemplate(content);
            SetPrivateField(controller, "itemTemplate", template);

            // IMPORTANT: Start inactive!
            panel.SetActive(false);
        }

        private GameObject CreateStyledButton(GameObject parent, string text, Vector2 size)
        {
            GameObject btnObj = new GameObject(text + "Btn");
            btnObj.transform.SetParent(parent.transform, false);
            
            Image img = btnObj.AddComponent<Image>();
            img.color = new Color(0.15f, 0.5f, 0.9f); // Nicer Blue
            
            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.25f, 0.6f, 1f);
            colors.pressedColor = new Color(0.1f, 0.4f, 0.8f);
            colors.selectedColor = new Color(0.1f, 0.4f, 0.8f);
            btn.colors = colors;

            LayoutElement le = btnObj.AddComponent<LayoutElement>();
            le.minWidth = size.x;
            le.minHeight = size.y;
            le.preferredWidth = size.x;
            le.preferredHeight = size.y;

            GameObject txtObj = CreateText(btnObj, text, Vector2.zero, 28);
            var txt = txtObj.GetComponent<TMP_Text>();
            txt.alignment = TextAlignmentOptions.Center;
            txt.color = Color.white;
            txt.fontStyle = FontStyles.Bold;
            
            var rt = txtObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            return btnObj;
        }

        private GameObject CreateItemTemplate(GameObject parent)
        {
            GameObject item = new GameObject("ItemTemplate");
            item.transform.SetParent(parent.transform, false);
            var img = item.AddComponent<Image>();
            img.color = new Color(1, 1, 1, 0.08f); // Subtle background
            
            var layout = item.AddComponent<LayoutElement>();
            layout.minHeight = 100;
            layout.preferredHeight = 100;

            // Name
            var nameObj = CreateText(item, "Item Name", Vector2.zero, 32);
            nameObj.name = "NameText";
            var nameRT = nameObj.GetComponent<RectTransform>();
            nameRT.anchorMin = new Vector2(0, 0.5f); nameRT.anchorMax = new Vector2(0, 0.5f);
            nameRT.pivot = new Vector2(0, 0.5f);
            nameRT.anchoredPosition = new Vector2(40, 0);
            nameObj.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.Left;
            
            // Price
            var priceObj = CreateText(item, "500 Gold", Vector2.zero, 32);
            priceObj.name = "PriceText";
            var priceRT = priceObj.GetComponent<RectTransform>();
            priceRT.anchorMin = new Vector2(1, 0.5f); priceRT.anchorMax = new Vector2(1, 0.5f);
            priceRT.pivot = new Vector2(1, 0.5f);
            priceRT.anchoredPosition = new Vector2(-220, 0); // Left of button
            var priceTxt = priceObj.GetComponent<TMP_Text>();
            priceTxt.alignment = TextAlignmentOptions.Right;
            priceTxt.color = new Color(1f, 0.8f, 0.2f); // Gold color

            // Button
            var btnObj = CreateButton(item, "Buy", Vector2.zero, new Vector2(160, 60));
            btnObj.name = "ActionButton";
            var btnRT = btnObj.GetComponent<RectTransform>();
            btnRT.anchorMin = new Vector2(1, 0.5f); btnRT.anchorMax = new Vector2(1, 0.5f);
            btnRT.pivot = new Vector2(1, 0.5f);
            btnRT.anchoredPosition = new Vector2(-30, 0);

            item.SetActive(false);
            return item;
        }

        private GameObject CreateText(GameObject parent, string text, Vector2 pos, int fontSize)
        {
            GameObject obj = new GameObject("Text");
            obj.transform.SetParent(parent.transform, false);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            
            var rect = obj.GetComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(300, 50);
            return obj;
        }

        private GameObject CreateButton(GameObject parent, string label, Vector2 pos, Vector2 size)
        {
            GameObject obj = new GameObject("Button");
            obj.transform.SetParent(parent.transform, false);
            var img = obj.AddComponent<Image>();
            img.color = Color.white;
            
            var btn = obj.AddComponent<Button>();
            
            var rect = obj.GetComponent<RectTransform>();
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            GameObject textObj = new GameObject("Text");
            textObj.transform.SetParent(obj.transform, false);
            var tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 20;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.black;
            var tRect = textObj.GetComponent<RectTransform>();
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;

            return obj;
        }

        private void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(target, value);
            }
        }
    }
}

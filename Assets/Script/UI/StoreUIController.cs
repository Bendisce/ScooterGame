using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ScooterGame.Shop;
using System.Collections.Generic;

namespace ScooterGame.UI
{
    /// <summary>
    /// Store panel controller - manages store UI visibility, tabs, and IAP
    /// </summary>
    public class StoreUIController : MonoBehaviour
    {
        [SerializeField] private TMP_Text balanceText;
        [SerializeField] private Button closeButton;
        [SerializeField] private Transform contentContainer;
        [SerializeField] private GameObject itemTemplate;
        
        // Tab buttons
        [SerializeField] private Button engineTabBtn;
        [SerializeField] private Button announcerTabBtn;
        [SerializeField] private Button gameOverTabBtn;
        [SerializeField] private Button goldTabBtn;
        
        private Transform _goldContentContainer;
        private List<GameObject> _goldPackageItems = new List<GameObject>();
        
        private void Start()
        {
            SetupTabs();
            SetupCloseButton();
            
            if (ShopInventoryManager.Instance != null)
            {
                ShopInventoryManager.Instance.OnGoldChanged += UpdateBalance;
            }
            
            if (IAPManager.Instance != null)
            {
                IAPManager.Instance.OnPurchaseSuccess += HandlePurchaseSuccess;
            }
        }
        
        private void OnDestroy()
        {
            if (ShopInventoryManager.Instance != null)
            {
                ShopInventoryManager.Instance.OnGoldChanged -= UpdateBalance;
            }
            
            if (IAPManager.Instance != null)
            {
                IAPManager.Instance.OnPurchaseSuccess -= HandlePurchaseSuccess;
            }
        }
        
        private void SetupTabs()
        {
            if (goldTabBtn != null)
            {
                goldTabBtn.onClick.AddListener(ShowGoldTab);
            }
        }
        
        private void SetupCloseButton()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }
        }
        
        public void RefreshUI()
        {
            UpdateBalance(ShopInventoryManager.Instance?.CurrentGold ?? 0);
        }
        
        private void OnEnable()
        {
            RefreshUI();
        }
        
        private void UpdateBalance(int gold)
        {
            if (balanceText != null)
            {
                balanceText.text = $"🪙 {gold:N0}";
            }
        }
        
        public void ShowGoldTab()
        {
            // Hide normal content
            if (contentContainer != null)
            {
                contentContainer.gameObject.SetActive(false);
            }
            
            // Show gold packages
            if (_goldContentContainer == null)
            {
                CreateGoldPackagesUI();
            }
            else
            {
                _goldContentContainer.gameObject.SetActive(true);
            }
        }
        
        public void HideGoldTab()
        {
            if (_goldContentContainer != null)
            {
                _goldContentContainer.gameObject.SetActive(false);
            }
            
            if (contentContainer != null)
            {
                contentContainer.gameObject.SetActive(true);
            }
        }
        
        private void CreateGoldPackagesUI()
        {
            if (contentContainer == null || contentContainer.parent == null) return;
            
            // Create container similar to contentContainer
            GameObject goldContent = new GameObject("GoldContent");
            goldContent.transform.SetParent(contentContainer.parent, false);
            
            var rect = goldContent.AddComponent<RectTransform>();
            // Copy from content container
            var srcRect = contentContainer.GetComponent<RectTransform>();
            rect.anchorMin = srcRect.anchorMin;
            rect.anchorMax = srcRect.anchorMax;
            rect.offsetMin = srcRect.offsetMin;
            rect.offsetMax = srcRect.offsetMax;
            rect.pivot = srcRect.pivot;
            
            var layout = goldContent.AddComponent<VerticalLayoutGroup>();
            layout.childControlHeight = false;
            layout.childForceExpandHeight = false;
            layout.spacing = 30;
            layout.padding = new RectOffset(40, 40, 40, 40);
            layout.childAlignment = TextAnchor.UpperCenter;
            
            _goldContentContainer = goldContent.transform;
            
            // Title
            CreateGoldTitle(goldContent.transform);
            
            // Create package items
            if (IAPManager.Instance != null)
            {
                foreach (var package in IAPManager.Instance.GoldPackages)
                {
                    CreateGoldPackageItem(goldContent.transform, package);
                }
            }
            else
            {
                // Fallback test packages
                CreateTestPackages(goldContent.transform);
            }
        }
        
        private void CreateGoldTitle(Transform parent)
        {
            GameObject titleObj = new GameObject("Title");
            titleObj.transform.SetParent(parent, false);
            
            var le = titleObj.AddComponent<LayoutElement>();
            le.minHeight = 80;
            le.preferredHeight = 80;
            
            var text = titleObj.AddComponent<TextMeshProUGUI>();
            text.text = "💰 ALTIN SATIN AL 💰";
            text.fontSize = 48;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(1f, 0.85f, 0.2f);
        }
        
        private void CreateGoldPackageItem(Transform parent, GoldPackage package)
        {
            GameObject item = new GameObject($"Package_{package.productId}");
            item.transform.SetParent(parent, false);
            
            var itemImg = item.AddComponent<Image>();
            itemImg.color = new Color(0.2f, 0.15f, 0.1f, 0.9f);
            
            var le = item.AddComponent<LayoutElement>();
            le.minHeight = 120;
            le.preferredHeight = 120;
            le.minWidth = 800;
            
            // Gold amount text
            GameObject amountObj = new GameObject("Amount");
            amountObj.transform.SetParent(item.transform, false);
            var amountRect = amountObj.AddComponent<RectTransform>();
            amountRect.anchorMin = new Vector2(0, 0.5f);
            amountRect.anchorMax = new Vector2(0, 0.5f);
            amountRect.pivot = new Vector2(0, 0.5f);
            amountRect.anchoredPosition = new Vector2(30, 0);
            amountRect.sizeDelta = new Vector2(400, 80);
            
            var amountText = amountObj.AddComponent<TextMeshProUGUI>();
            amountText.text = $"🪙 {package.goldAmount:N0}";
            if (package.bonusPercent > 0)
            {
                amountText.text += $" <color=#00FF00><size=28>(+{package.bonusPercent}% BONUS!)</size></color>";
            }
            amountText.fontSize = 40;
            amountText.fontStyle = FontStyles.Bold;
            amountText.alignment = TextAlignmentOptions.Left;
            amountText.color = new Color(1f, 0.85f, 0.2f);
            
            // Buy button
            GameObject btnObj = new GameObject("BuyButton");
            btnObj.transform.SetParent(item.transform, false);
            var btnRect = btnObj.AddComponent<RectTransform>();
            btnRect.anchorMin = new Vector2(1, 0.5f);
            btnRect.anchorMax = new Vector2(1, 0.5f);
            btnRect.pivot = new Vector2(1, 0.5f);
            btnRect.anchoredPosition = new Vector2(-30, 0);
            btnRect.sizeDelta = new Vector2(200, 70);
            
            var btnImg = btnObj.AddComponent<Image>();
            btnImg.color = new Color(0.2f, 0.8f, 0.2f);
            
            var btn = btnObj.AddComponent<Button>();
            string productId = package.productId;
            btn.onClick.AddListener(() => PurchaseGold(productId));
            
            GameObject btnTextObj = new GameObject("Text");
            btnTextObj.transform.SetParent(btnObj.transform, false);
            var btnTextRect = btnTextObj.AddComponent<RectTransform>();
            btnTextRect.anchorMin = Vector2.zero;
            btnTextRect.anchorMax = Vector2.one;
            btnTextRect.offsetMin = Vector2.zero;
            btnTextRect.offsetMax = Vector2.zero;
            
            var btnText = btnTextObj.AddComponent<TextMeshProUGUI>();
            btnText.text = IAPManager.Instance?.GetLocalizedPrice(package.productId) ?? $"${package.priceUSD:F2}";
            btnText.fontSize = 32;
            btnText.fontStyle = FontStyles.Bold;
            btnText.alignment = TextAlignmentOptions.Center;
            btnText.color = Color.white;
            
            _goldPackageItems.Add(item);
        }
        
        private void CreateTestPackages(Transform parent)
        {
            // Test packages when IAP not available
            var testPackages = new[]
            {
                new GoldPackage { productId = "gold_5000", goldAmount = 5000, priceUSD = 0.99f, bonusPercent = 0 },
                new GoldPackage { productId = "gold_25000", goldAmount = 25000, priceUSD = 4.99f, bonusPercent = 10 },
                new GoldPackage { productId = "gold_60000", goldAmount = 60000, priceUSD = 9.99f, bonusPercent = 20 },
                new GoldPackage { productId = "gold_150000", goldAmount = 150000, priceUSD = 19.99f, bonusPercent = 50 }
            };
            
            foreach (var package in testPackages)
            {
                CreateGoldPackageItem(parent, package);
            }
        }
        
        private void PurchaseGold(string productId)
        {
            Debug.Log($"[StoreUIController] Purchasing: {productId}");
            
            if (IAPManager.Instance != null)
            {
                IAPManager.Instance.PurchaseGoldPackage(productId);
            }
            else
            {
                // Test mode - simulate purchase
                var package = new GoldPackage { goldAmount = 5000 };
                if (productId.Contains("25000")) package.goldAmount = 27500;
                else if (productId.Contains("60000")) package.goldAmount = 72000;
                else if (productId.Contains("150000")) package.goldAmount = 225000;
                
                ShopInventoryManager.Instance?.AddGold(package.goldAmount);
                Debug.Log($"[StoreUIController] TEST: Added {package.goldAmount} gold!");
            }
        }
        
        private void HandlePurchaseSuccess(string productId, int goldAdded)
        {
            RefreshUI();
            Debug.Log($"[StoreUIController] Purchase success! Added {goldAdded} gold.");
        }
        
        public void Close()
        {
            HideGoldTab();
            gameObject.SetActive(false);
        }
    }
}
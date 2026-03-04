using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ScooterGame.Shop
{
    /// <summary>
    /// Ana mağaza UI yöneticisi - 3 sekmeli sistem
    /// </summary>
    public class ShopUIManager : MonoBehaviour
    {
        public static ShopUIManager Instance { get; private set; }
        
        [Header("Referanslar")]
        [SerializeField] private ShopCatalog shopCatalog;
        [SerializeField] private GameObject shopPanel;
        
        [Header("Sekme Butonları")]
        [SerializeField] private Button soundsTabButton;
        [SerializeField] private Button accessoriesTabButton;
        [SerializeField] private Button powerUpsTabButton;
        [SerializeField] private Button memesTabButton;
        
        [Header("Meme Alt Kategori")]
        [SerializeField] private GameObject memeSubTabContainer;
        [SerializeField] private Button memeTurkishButton;
        [SerializeField] private Button memeGlobalButton;
        
        [Header("İçerik")]
        [SerializeField] private Transform contentContainer;
        [SerializeField] private GameObject itemTemplatePrefab;
        
        [Header("Üst Bar")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private Button closeButton;
        
        [Header("Renk Ayarları")]
        [SerializeField] private Color activeTabColor = new Color(0.2f, 0.6f, 1f);
        [SerializeField] private Color inactiveTabColor = new Color(0.3f, 0.3f, 0.4f);
        [SerializeField] private Color purchasedColor = new Color(0.2f, 0.8f, 0.2f);
        [SerializeField] private Color equippedColor = new Color(1f, 0.8f, 0.2f);
        
        private ShopTabCategory _currentTab = ShopTabCategory.Sounds;
        private MemeCategory _currentMemeCategory = MemeCategory.Turkish;
        private List<GameObject> _spawnedItems = new List<GameObject>();
        
        public event Action<ShopItemData> OnItemPurchased;
        public event Action<ShopItemData> OnItemEquipped;
        public event Action OnShopClosed;
        
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }
        
        private void Start()
        {
            SetupButtons();
            SubscribeToEvents();
            RefreshGoldDisplay();
        }
        
        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }
        
        private void SetupButtons()
        {
            soundsTabButton?.onClick.AddListener(() => SwitchTab(ShopTabCategory.Sounds));
            accessoriesTabButton?.onClick.AddListener(() => SwitchTab(ShopTabCategory.Accessories));
            powerUpsTabButton?.onClick.AddListener(() => SwitchTab(ShopTabCategory.PowerUps));
            memesTabButton?.onClick.AddListener(() => SwitchTab(ShopTabCategory.Memes));
            closeButton?.onClick.AddListener(CloseShop);
            
            // Meme alt kategori butonları
            memeTurkishButton?.onClick.AddListener(() => SwitchMemeCategory(MemeCategory.Turkish));
            memeGlobalButton?.onClick.AddListener(() => SwitchMemeCategory(MemeCategory.Global));
        }
        
        private void SubscribeToEvents()
        {
            if (ShopInventoryManager.Instance != null)
            {
                ShopInventoryManager.Instance.OnGoldChanged += UpdateGoldDisplay;
                ShopInventoryManager.Instance.OnItemPurchased += HandleInventoryItemPurchased;
            }
        }
        
        private void UnsubscribeFromEvents()
        {
            if (ShopInventoryManager.Instance != null)
            {
                ShopInventoryManager.Instance.OnGoldChanged -= UpdateGoldDisplay;
                ShopInventoryManager.Instance.OnItemPurchased -= HandleInventoryItemPurchased;
            }
        }
        
        #region Public Methods
        
        public void OpenShop()
        {
            SetPanelActive(true);
            SwitchTab(ShopTabCategory.Sounds);
            RefreshGoldDisplay();
        }
        
        public void CloseShop()
        {
            SetPanelActive(false);
            OnShopClosed?.Invoke();
        }
        
        public void SwitchTab(ShopTabCategory category)
        {
            _currentTab = category;
            UpdateTabVisuals();
            UpdateTitle();
            UpdateMemeSubTabVisibility();
            PopulateItems();
        }
        
        public void SwitchMemeCategory(MemeCategory category)
        {
            _currentMemeCategory = category;
            UpdateMemeSubTabColors();
            PopulateItems();
        }
        
        #endregion
        
        #region UI Updates
        
        private void SetPanelActive(bool active)
        {
            if (shopPanel != null)
                shopPanel.SetActive(active);
            else
                gameObject.SetActive(active);
        }
        
        private void RefreshGoldDisplay()
        {
            int gold = ShopInventoryManager.Instance?.CurrentGold ?? 0;
            UpdateGoldDisplay(gold);
        }
        
        private void UpdateTabVisuals()
        {
            SetTabColor(soundsTabButton, _currentTab == ShopTabCategory.Sounds);
            SetTabColor(accessoriesTabButton, _currentTab == ShopTabCategory.Accessories);
            SetTabColor(powerUpsTabButton, _currentTab == ShopTabCategory.PowerUps);
            SetTabColor(memesTabButton, _currentTab == ShopTabCategory.Memes);
        }
        
        private void SetTabColor(Button button, bool isActive)
        {
            if (button == null) return;
            
            var image = button.GetComponent<Image>();
            if (image != null)
                image.color = isActive ? activeTabColor : inactiveTabColor;
        }
        
        private void UpdateTitle()
        {
            if (titleText == null) return;
            
            titleText.text = _currentTab switch
            {
                ShopTabCategory.Sounds => "SESLER",
                ShopTabCategory.Accessories => "AKSESUARLAR",
                ShopTabCategory.PowerUps => "GUCLENDIRMELER",
                ShopTabCategory.Memes => "MEME'LER",
                _ => "MAGAZA"
            };
        }
        
        private void UpdateMemeSubTabVisibility()
        {
            if (memeSubTabContainer != null)
                memeSubTabContainer.SetActive(_currentTab == ShopTabCategory.Memes);
            
            if (_currentTab == ShopTabCategory.Memes)
                UpdateMemeSubTabColors();
        }
        
        private void UpdateMemeSubTabColors()
        {
            SetTabColor(memeTurkishButton, _currentMemeCategory == MemeCategory.Turkish);
            SetTabColor(memeGlobalButton, _currentMemeCategory == MemeCategory.Global);
        }
        
        private void UpdateGoldDisplay(int gold)
        {
            if (goldText != null)
                goldText.text = gold.ToString("N0") + " Altin";
        }
        
        private void PopulateItems()
        {
            ClearItems();
            
            if (shopCatalog == null)
            {
                Debug.LogWarning("[ShopUI] ShopCatalog atanmamis!");
                return;
            }
            
            // Meme sekmesinde alt kategoriye göre filtrele
            if (_currentTab == ShopTabCategory.Memes)
            {
                var items = shopCatalog.GetMemesByCategory(_currentMemeCategory);
                foreach (var item in items)
                {
                    if (item != null)
                        CreateItemUI(item);
                }
            }
            else
            {
                var items = shopCatalog.GetItemsByCategory(_currentTab);
                foreach (var item in items)
                {
                    if (item != null)
                        CreateItemUI(item);
                }
            }
        }
        
        private void ClearItems()
        {
            foreach (var obj in _spawnedItems)
            {
                if (obj != null) Destroy(obj);
            }
            _spawnedItems.Clear();
        }
        
        private void CreateItemUI(ShopItemData item)
        {
            if (itemTemplatePrefab == null || contentContainer == null) return;
            
            var itemObj = Instantiate(itemTemplatePrefab, contentContainer);
            itemObj.SetActive(true);
            _spawnedItems.Add(itemObj);
            
            SetupItemTexts(itemObj, item);
            SetupItemIcon(itemObj, item);
            SetupItemButton(itemObj, item);
            SetupPowerUpCount(itemObj, item);
            SetupPreviewButton(itemObj, item);
        }
        
        private void SetupItemTexts(GameObject itemObj, ShopItemData item)
        {
            var nameText = itemObj.transform.Find("NameText")?.GetComponent<TMP_Text>();
            if (nameText != null)
                nameText.text = item.itemName;
            
            var descText = itemObj.transform.Find("DescriptionText")?.GetComponent<TMP_Text>();
            if (descText != null)
                descText.text = item.description;
        }
        
        private void SetupItemIcon(GameObject itemObj, ShopItemData item)
        {
            var iconImage = itemObj.transform.Find("Icon")?.GetComponent<Image>();
            if (iconImage != null && item.icon != null)
                iconImage.sprite = item.icon;
        }
        
        private void SetupItemButton(GameObject itemObj, ShopItemData item)
        {
            var priceText = itemObj.transform.Find("PriceText")?.GetComponent<TMP_Text>();
            var actionButton = itemObj.transform.Find("ActionButton")?.GetComponent<Button>();
            var buttonText = actionButton?.GetComponentInChildren<TMP_Text>();
            
            if (actionButton != null)
                ConfigureActionButton(item, actionButton, buttonText, priceText);
        }
        
        private void SetupPowerUpCount(GameObject itemObj, ShopItemData item)
        {
            if (item.GetTabCategory() != ShopTabCategory.PowerUps) return;
            
            var countText = itemObj.transform.Find("CountText")?.GetComponent<TMP_Text>();
            if (countText != null)
            {
                int count = ShopInventoryManager.Instance?.GetPowerUpCount(item.itemId) ?? 0;
                countText.text = "x" + count;
                countText.gameObject.SetActive(true);
            }
        }
        
        private void SetupPreviewButton(GameObject itemObj, ShopItemData item)
        {
            if (item.GetTabCategory() != ShopTabCategory.Sounds || item.GetAudioClip() == null) return;
            
            var previewButton = itemObj.transform.Find("PreviewButton")?.GetComponent<Button>();
            if (previewButton != null)
                previewButton.onClick.AddListener(() => PreviewSound(item));
        }
        
        private void ConfigureActionButton(ShopItemData item, Button button, TMP_Text buttonText, TMP_Text priceText)
        {
            var inventory = ShopInventoryManager.Instance;
            if (inventory == null) return;
            
            bool isPurchased = inventory.IsItemPurchased(item.itemId) || item.isDefaultUnlocked;
            bool isEquipped = inventory.IsItemEquipped(item);
            bool isPowerUp = item.GetTabCategory() == ShopTabCategory.PowerUps;
            bool isAccessory = item.IsAccessory();
            
            button.onClick.RemoveAllListeners();
            button.interactable = true;
            
            if (isPowerUp)
            {
                ConfigurePowerUpButton(item, button, buttonText, priceText);
            }
            else if (isEquipped)
            {
                ConfigureEquippedButton(button, buttonText, priceText, isAccessory);
            }
            else if (isPurchased)
            {
                ConfigurePurchasedButton(item, button, buttonText, priceText);
            }
            else
            {
                ConfigureBuyButton(item, button, buttonText, priceText);
            }
        }
        
        private void ConfigurePowerUpButton(ShopItemData item, Button button, TMP_Text buttonText, TMP_Text priceText)
        {
            if (priceText != null) priceText.text = item.price + " Altin";
            if (buttonText != null) buttonText.text = "SATIN AL";
            
            var buttonImage = button.GetComponent<Image>();
            if (buttonImage != null) buttonImage.color = Color.white;
            
            button.onClick.AddListener(() => PurchasePowerUp(item));
        }
        
        private void ConfigureEquippedButton(Button button, TMP_Text buttonText, TMP_Text priceText, bool isAccessory = false)
        {
            if (priceText != null) priceText.text = "KUSANILDI";
            if (buttonText != null) buttonText.text = "OK";
            
            var buttonImage = button.GetComponent<Image>();
            if (buttonImage != null) buttonImage.color = equippedColor;
            
            button.interactable = false;
        }
        
        private void ConfigurePurchasedButton(ShopItemData item, Button button, TMP_Text buttonText, TMP_Text priceText)
        {
            if (priceText != null) priceText.text = "SATIN ALINDI";
            if (buttonText != null) buttonText.text = "KUSAN";
            
            var buttonImage = button.GetComponent<Image>();
            if (buttonImage != null) buttonImage.color = purchasedColor;
            
            button.onClick.AddListener(() => EquipItem(item));
        }
        
        private void ConfigureBuyButton(ShopItemData item, Button button, TMP_Text buttonText, TMP_Text priceText)
        {
            if (priceText != null) priceText.text = item.price + " Altin";
            if (buttonText != null) buttonText.text = "SATIN AL";
            
            bool canAfford = ShopInventoryManager.Instance?.CanAfford(item.price) ?? false;
            button.interactable = canAfford;
            
            button.onClick.AddListener(() => PurchaseItem(item));
        }
        
        #endregion
        
        #region Actions
        
        private void PurchaseItem(ShopItemData item)
        {
            if (ShopInventoryManager.Instance == null) return;
            
            if (ShopInventoryManager.Instance.PurchaseItem(item))
            {
                OnItemPurchased?.Invoke(item);
                
                // Sesler ve aksesuarlar satın alındığında otomatik kuşan
                if (item.GetTabCategory() == ShopTabCategory.Sounds || item.IsAccessory())
                    EquipItem(item);
                
                PopulateItems();
            }
        }
        
        private void PurchasePowerUp(ShopItemData item)
        {
            if (ShopInventoryManager.Instance == null) return;
            
            if (ShopInventoryManager.Instance.PurchasePowerUp(item))
            {
                OnItemPurchased?.Invoke(item);
                PopulateItems();
            }
        }
        
        private void EquipItem(ShopItemData item)
        {
            if (ShopInventoryManager.Instance == null) return;
            
            ShopInventoryManager.Instance.EquipItem(item);
            OnItemEquipped?.Invoke(item);
            PopulateItems();
        }
        
        private void PreviewSound(ShopItemData item)
        {
            if (GameSoundManager.Instance != null)
            {
                GameSoundManager.Instance.PreviewSound(item);
            }
            else if (item.GetAudioClip() != null)
            {
                var camPos = Camera.main?.transform.position ?? Vector3.zero;
                AudioSource.PlayClipAtPoint(item.GetAudioClip(), camPos);
            }
        }
        
        private void HandleInventoryItemPurchased(string itemId)
        {
            PopulateItems();
        }
        
        #endregion
    }
}

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ScooterGame.Systems;

namespace ScooterGame.UI
{
    /// <summary>
    /// Nitro HUD - Mevcut Controls panelinin içine entegre olur.
    /// NITRO butonu WHEELIE'nin yanına (ikisi ortalanmış), nitro bar SAG'ın üstüne.
    /// Initialize(controls) ile dışarıdan Controls paneli verilir.
    /// </summary>
    public class NitroHUD : MonoBehaviour
    {
        private NitroSystem _nitroSystem;
        private Transform _controlsPanel;
        private bool _uiCreated;
        
        // UI Elements
        private Image _barFill;
        private Image _barBackground;
        private Button _nitroButton;
        private TMP_Text _nitroLabel;
        private Image _buttonImage;
        private TMP_Text _percentText;
        
        // Colors
        private Color _normalBarColor = new Color(0.2f, 0.8f, 1f);     // Cyan
        private Color _activeBarColor = new Color(1f, 0.5f, 0f);        // Orange
        private Color _lowBarColor = new Color(0.4f, 0.4f, 0.4f);       // Gray
        private Color _buttonActiveColor = new Color(1f, 0.4f, 0f);     // Orange
        private Color _buttonReadyColor = new Color(0.2f, 0.8f, 1f);    // Cyan
        private Color _buttonNormalColor = new Color(0.654902f, 0.654902f, 0.654902f, 0.5f);
        
        // Pulse animation
        private float _pulseTimer;
        
        /// <summary>
        /// Dışarıdan Controls paneli referansıyla başlat.
        /// </summary>
        public void Initialize(Transform controlsPanel)
        {
            _controlsPanel = controlsPanel;
            CreateUI();
            ConnectNitroSystem();
        }
        
        private void Start()
        {
            // Eğer Initialize çağrılmadıysa, kendimiz bulmaya çalış
            if (!_uiCreated)
            {
                _controlsPanel = FindControlsPanel();
                if (_controlsPanel != null)
                {
                    CreateUI();
                }
                else
                {
                    Debug.LogWarning("[NitroHUD] Controls paneli bulunamadı, tekrar deneniyor...");
                    InvokeRepeating(nameof(RetryCreateUI), 0.5f, 0.5f);
                }
            }
            
            if (_nitroSystem == null)
            {
                Invoke(nameof(ConnectNitroSystem), 0.5f);
            }
        }
        
        private void RetryCreateUI()
        {
            if (_uiCreated)
            {
                CancelInvoke(nameof(RetryCreateUI));
                return;
            }
            _controlsPanel = FindControlsPanel();
            if (_controlsPanel != null)
            {
                CancelInvoke(nameof(RetryCreateUI));
                CreateUI();
                
                if (_nitroSystem == null)
                    ConnectNitroSystem();
            }
            // Devam et, bir sonraki denemede bulabilir
        }
        
        private void ConnectNitroSystem()
        {
            _nitroSystem = NitroSystem.Instance;
            
            if (_nitroSystem == null)
            {
                GameObject go = new GameObject("NitroSystem");
                _nitroSystem = go.AddComponent<NitroSystem>();
                Debug.Log("[NitroHUD] NitroSystem otomatik oluşturuldu");
            }
            
            _nitroSystem.OnNitroChanged += UpdateBar;
            _nitroSystem.OnNitroActiveChanged += HandleNitroActiveChanged;
            
            UpdateBar(_nitroSystem.NitroPercent);
        }
        
        private void OnDestroy()
        {
            if (_nitroSystem != null)
            {
                _nitroSystem.OnNitroChanged -= UpdateBar;
                _nitroSystem.OnNitroActiveChanged -= HandleNitroActiveChanged;
            }
        }
        
        private void Update()
        {
            if (_nitroSystem == null || _nitroButton == null) return;
            
            // Pulse animation when nitro is ready but not active
            if (_nitroSystem.NitroPercent >= 0.3f && !_nitroSystem.IsNitroActive)
            {
                _pulseTimer += Time.deltaTime * 3f;
                float pulse = 1f + Mathf.Sin(_pulseTimer) * 0.08f;
                _nitroButton.transform.localScale = Vector3.one * pulse;
            }
            else
            {
                _pulseTimer = 0f;
                _nitroButton.transform.localScale = Vector3.one;
            }
        }
        
        private void CreateUI()
        {
            if (_uiCreated || _controlsPanel == null) return;
            
            Transform wheelieBtn = _controlsPanel.Find("WheelieButton");
            Transform rightBtn = _controlsPanel.Find("RightButton");
            
            if (wheelieBtn == null || rightBtn == null)
            {
                Debug.LogWarning($"[NitroHUD] WheelieButton={wheelieBtn != null}, RightButton={rightBtn != null}");
                return;
            }
            
            // ── 1) WheelieButton'u sola kaydır (NITRO ile yan yana, ortalı) ──
            RectTransform wheelieRT = wheelieBtn.GetComponent<RectTransform>();
            wheelieRT.anchorMin = new Vector2(0.5f, 0);
            wheelieRT.anchorMax = new Vector2(0.5f, 0);
            wheelieRT.pivot = new Vector2(0.5f, 0);
            wheelieRT.anchoredPosition = new Vector2(-148f, 40f);
            wheelieRT.sizeDelta = new Vector2(280f, 260f);
            
            // ── 2) NITRO butonunu oluştur (WHEELIE'nin sağında) ──
            CreateNitroButton(_controlsPanel, 148f);
            
            // ── 3) Nitro bar SAG butonunun üstüne ──
            CreateNitroBar(_controlsPanel);
            
            _uiCreated = true;
            Debug.Log("[NitroHUD] UI oluşturuldu - NITRO butonu WHEELIE yanında, bar SAG üstünde");
        }
        
        private Transform FindControlsPanel()
        {
            // 1) Doğrudan isimle ara
            GameObject controlsGO = GameObject.Find("Controls");
            if (controlsGO != null)
            {
                Debug.Log($"[NitroHUD] Controls bulundu: {controlsGO.transform.parent?.name}/{controlsGO.name}");
                return controlsGO.transform;
            }
            
            // 2) HUDCanvas altında ara
            GameObject hudCanvas = GameObject.Find("HUDCanvas");
            if (hudCanvas != null)
            {
                Transform controls = hudCanvas.transform.Find("Controls");
                if (controls != null) return controls;
                
                // HUDCanvas var ama Controls yok, tüm child'ları tara
                for (int i = 0; i < hudCanvas.transform.childCount; i++)
                {
                    Transform child = hudCanvas.transform.GetChild(i);
                    Debug.Log($"[NitroHUD] HUDCanvas child[{i}]: {child.name}");
                }
            }
            
            // 3) Tüm Canvas'larda ara
            var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (var canvas in canvases)
            {
                Transform controls = canvas.transform.Find("Controls");
                if (controls != null) return controls;
            }
            
            Debug.LogWarning("[NitroHUD] Controls paneli hiçbir yerde bulunamadı!");
            return null;
        }
        
        private void CreateNitroButton(Transform controls, float xOffset)
        {
            // Buton objesi
            GameObject buttonObj = new GameObject("NitroButton");
            buttonObj.transform.SetParent(controls, false);
            
            RectTransform btnRT = buttonObj.AddComponent<RectTransform>();
            btnRT.anchorMin = new Vector2(0.5f, 0);
            btnRT.anchorMax = new Vector2(0.5f, 0);
            btnRT.pivot = new Vector2(0.5f, 0);
            btnRT.anchoredPosition = new Vector2(xOffset, 40f);
            btnRT.sizeDelta = new Vector2(280f, 260f);
            
            // Image (arka plan, mevcut butonlarla aynı stil)
            _buttonImage = buttonObj.AddComponent<Image>();
            _buttonImage.sprite = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
            _buttonImage.type = Image.Type.Sliced;
            _buttonImage.color = _buttonNormalColor;
            _buttonImage.raycastTarget = true;
            
            // CanvasRenderer
            // (Image zaten ekler)
            
            // HoldButton yerine normal Button (toggle mekanik)
            _nitroButton = buttonObj.AddComponent<Button>();
            _nitroButton.targetGraphic = _buttonImage;
            _nitroButton.onClick.AddListener(OnNitroButtonPressed);
            
            // Buton renk geçişleri (mevcut butonlarla aynı)
            var colors = _nitroButton.colors;
            colors.normalColor = _buttonNormalColor;
            colors.highlightedColor = new Color(0.8f, 0.8f, 0.8f, 0.6f);
            colors.pressedColor = new Color(0.9f, 0.9f, 0.9f, 0.7f);
            colors.selectedColor = new Color(0.8f, 0.8f, 0.8f, 0.6f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.3f);
            colors.fadeDuration = 0.1f;
            _nitroButton.colors = colors;
            
            // Label (TextMeshPro, mevcut butonlarla aynı stil)
            GameObject labelObj = new GameObject("Label");
            labelObj.transform.SetParent(buttonObj.transform, false);
            
            RectTransform labelRT = labelObj.AddComponent<RectTransform>();
            labelRT.anchorMin = Vector2.zero;
            labelRT.anchorMax = Vector2.one;
            labelRT.offsetMin = Vector2.zero;
            labelRT.offsetMax = Vector2.zero;
            
            labelObj.AddComponent<CanvasRenderer>();
            
            _nitroLabel = labelObj.AddComponent<TextMeshProUGUI>();
            _nitroLabel.text = "NİTRO";
            _nitroLabel.fontSize = 54;
            _nitroLabel.fontStyle = FontStyles.Bold;
            _nitroLabel.alignment = TextAlignmentOptions.Center;
            _nitroLabel.color = new Color(0.8f, 0.8f, 0.8f, 0.85f);
            _nitroLabel.raycastTarget = false;
        }
        
        private void CreateNitroBar(Transform controls)
        {
            // SAG butonunun üstünde bar
            // SAG: anchor (1,0), pivot (1,0), pos (-40, 40), size 280x260
            // SAG üst kenar: y = 40 + 260 = 300
            // Bar: y = 310 (10px boşluk)
            
            // Bar arkaplan
            GameObject barBgObj = new GameObject("NitroBar");
            barBgObj.transform.SetParent(controls, false);
            
            RectTransform barBgRT = barBgObj.AddComponent<RectTransform>();
            barBgRT.anchorMin = new Vector2(1, 0);
            barBgRT.anchorMax = new Vector2(1, 0);
            barBgRT.pivot = new Vector2(1, 0);
            barBgRT.anchoredPosition = new Vector2(-40f, 310f);
            barBgRT.sizeDelta = new Vector2(280f, 24f);
            
            _barBackground = barBgObj.AddComponent<Image>();
            _barBackground.color = new Color(0.15f, 0.15f, 0.15f, 0.8f);
            _barBackground.raycastTarget = false;
            
            // Bar fill
            GameObject barFillObj = new GameObject("BarFill");
            barFillObj.transform.SetParent(barBgObj.transform, false);
            
            RectTransform barFillRT = barFillObj.AddComponent<RectTransform>();
            barFillRT.anchorMin = Vector2.zero;
            barFillRT.anchorMax = new Vector2(0, 1);
            barFillRT.offsetMin = new Vector2(2, 2);
            barFillRT.offsetMax = new Vector2(0, -2);
            
            _barFill = barFillObj.AddComponent<Image>();
            _barFill.color = _lowBarColor;
            _barFill.raycastTarget = false;
            
            // Yüzde text
            GameObject percentObj = new GameObject("Percent");
            percentObj.transform.SetParent(barBgObj.transform, false);
            
            RectTransform percentRT = percentObj.AddComponent<RectTransform>();
            percentRT.anchorMin = Vector2.zero;
            percentRT.anchorMax = Vector2.one;
            percentRT.offsetMin = Vector2.zero;
            percentRT.offsetMax = Vector2.zero;
            
            _percentText = percentObj.AddComponent<TextMeshProUGUI>();
            _percentText.text = "0%";
            _percentText.fontSize = 16;
            _percentText.fontStyle = FontStyles.Bold;
            _percentText.alignment = TextAlignmentOptions.Center;
            _percentText.color = Color.white;
            _percentText.raycastTarget = false;
            
            // "NİTRO" etiket (barın üstünde)
            GameObject nitroLabelObj = new GameObject("NitroBarLabel");
            nitroLabelObj.transform.SetParent(controls, false);
            
            RectTransform nitroLabelRT = nitroLabelObj.AddComponent<RectTransform>();
            nitroLabelRT.anchorMin = new Vector2(1, 0);
            nitroLabelRT.anchorMax = new Vector2(1, 0);
            nitroLabelRT.pivot = new Vector2(1, 0);
            nitroLabelRT.anchoredPosition = new Vector2(-40f, 334f);
            nitroLabelRT.sizeDelta = new Vector2(280f, 22f);
            
            var barLabel = nitroLabelObj.AddComponent<TextMeshProUGUI>();
            barLabel.text = "🔥 NİTRO";
            barLabel.fontSize = 18;
            barLabel.fontStyle = FontStyles.Bold;
            barLabel.alignment = TextAlignmentOptions.Center;
            barLabel.color = new Color(0.7f, 0.7f, 0.7f, 0.9f);
            barLabel.raycastTarget = false;
        }
        
        private void OnNitroButtonPressed()
        {
            if (_nitroSystem != null)
            {
                _nitroSystem.ToggleNitro();
            }
        }
        
        private void UpdateBar(float percent)
        {
            if (_barFill == null) return;
            
            // Bar genişliğini güncelle
            var barFillRT = _barFill.GetComponent<RectTransform>();
            barFillRT.anchorMax = new Vector2(Mathf.Clamp01(percent), 1);
            
            // Bar renk
            bool isActive = _nitroSystem != null && _nitroSystem.IsNitroActive;
            if (isActive)
                _barFill.color = _activeBarColor;
            else if (percent >= 0.3f)
                _barFill.color = _normalBarColor;
            else
                _barFill.color = _lowBarColor;
            
            // Buton renk ve text
            UpdateButtonVisual(percent, isActive);
            
            // Yüzde text
            if (_percentText != null)
            {
                _percentText.text = $"{percent * 100:F0}%";
            }
        }
        
        private void UpdateButtonVisual(float percent, bool isActive)
        {
            if (_buttonImage == null || _nitroLabel == null) return;
            
            if (isActive)
            {
                _buttonImage.color = _buttonActiveColor;
                _nitroLabel.text = "AKTİF!";
                _nitroLabel.color = Color.white;
            }
            else if (percent >= 0.3f)
            {
                _buttonImage.color = _buttonReadyColor;
                _nitroLabel.text = "NİTRO";
                _nitroLabel.color = Color.white;
            }
            else
            {
                _buttonImage.color = _buttonNormalColor;
                _nitroLabel.text = "NİTRO";
                _nitroLabel.color = new Color(0.8f, 0.8f, 0.8f, 0.85f);
            }
        }
        
        private void HandleNitroActiveChanged(bool isActive)
        {
            if (_nitroSystem != null)
            {
                UpdateBar(_nitroSystem.NitroPercent);
            }
        }
    }
}

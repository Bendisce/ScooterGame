using UnityEngine;
using UnityEditor;
using ScooterGame.Shop;
using System.Collections.Generic;

namespace ScooterGame.Editor
{
    /// <summary>
    /// Play Mode veya Edit Mode'da aksesuar pozisyonlarını canlı olarak ayarlamak için editor aracı.
    /// Her motor için aksesuar offset'lerini görsel olarak ayarlayıp ScriptableObject'e kaydeder.
    /// Play Mode'da bile kalıcı kayıt yapabilir!
    /// </summary>
    public class AccessoryLiveAdjuster : EditorWindow
    {
        // Seçili hedefler
        private CharacterAccessoryPoints targetCharacter;
        private AccessorySlot selectedSlot = AccessorySlot.Head;
        private ShopItemData selectedItem;
        
        // Motor bilgisi
        private string currentScooterName = "";
        
        // ScriptableObject referansı
        private ScooterAccessoryOffsets offsetsAsset;
        
        // Canlı ayar değerleri
        private Vector3 livePosition = Vector3.zero;
        private Vector3 liveRotation = Vector3.zero;
        private Vector3 liveScale = Vector3.one;
        
        // Orijinal scale (aksesuar ilk görüldüğündeki scale)
        private Dictionary<AccessorySlot, Vector3> originalScales = new Dictionary<AccessorySlot, Vector3>();
        private AccessorySlot lastCapturedSlot = AccessorySlot.None;
        
        // UI state
        private Vector2 scrollPos;
        private bool autoRefresh = true;
        private bool showGizmos = true;
        private bool showAllScooters = false;
        
        // Geçici preview objesi
        private GameObject previewInstance;
        private ShopCatalog shopCatalog;
        
        [MenuItem("ScooterGame/Accessories/Canlı Aksesuar Ayarlayıcı")]
        public static void ShowWindow()
        {
            var window = GetWindow<AccessoryLiveAdjuster>("Aksesuar Ayarlayıcı");
            window.minSize = new Vector2(420, 600);
        }
        
        private void OnEnable()
        {
            SceneView.duringSceneGui += OnSceneGUI;
            EditorApplication.update += OnEditorUpdate;
            
            shopCatalog = Resources.Load<ShopCatalog>("ShopCatalog");
            LoadOrCreateOffsetsAsset();
            
            FindTargets();
        }
        
        private void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            EditorApplication.update -= OnEditorUpdate;
            
            CleanupPreview();
        }
        
        private void LoadOrCreateOffsetsAsset()
        {
            offsetsAsset = Resources.Load<ScooterAccessoryOffsets>("ScooterAccessoryOffsets");
            
            if (offsetsAsset == null)
            {
                // Yoksa oluştur
                offsetsAsset = ScriptableObject.CreateInstance<ScooterAccessoryOffsets>();
                
                // Resources klasörü var mı kontrol et
                if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                {
                    AssetDatabase.CreateFolder("Assets", "Resources");
                }
                
                AssetDatabase.CreateAsset(offsetsAsset, "Assets/Resources/ScooterAccessoryOffsets.asset");
                AssetDatabase.SaveAssets();
                
                Debug.Log("[AccessoryLiveAdjuster] ScooterAccessoryOffsets.asset oluşturuldu.");
            }
        }
        
        private void OnEditorUpdate()
        {
            if (autoRefresh && targetCharacter == null)
            {
                FindTargets();
            }
        }
        
        private void FindTargets()
        {
            if (targetCharacter == null)
            {
                targetCharacter = FindFirstObjectByType<CharacterAccessoryPoints>();
            }
            
            if (targetCharacter != null)
            {
                // Motor adını bul
                UpdateScooterName();
            }
        }
        
        private void UpdateScooterName()
        {
            if (targetCharacter == null)
            {
                currentScooterName = "";
                return;
            }
            
            // Root objenin adını al
            Transform root = targetCharacter.transform.root;
            currentScooterName = root.name.Replace("(Clone)", "").Trim();
        }
        
        private void OnGUI()
        {
            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
            
            DrawHeader();
            EditorGUILayout.Space(10);
            
            DrawTargetSelection();
            EditorGUILayout.Space(10);
            
            if (targetCharacter == null)
            {
                EditorGUILayout.HelpBox(
                    "Sahnede CharacterAccessoryPoints bulunamadı!\n\n" +
                    "1. Play Mode'a girin veya\n" +
                    "2. Sahneye bir karakter prefab'ı ekleyin",
                    MessageType.Warning);
            }
            else
            {
                DrawSlotSelection();
                EditorGUILayout.Space(10);
                
                DrawLiveAdjustment();
                EditorGUILayout.Space(10);
                
                DrawPreviewControls();
                EditorGUILayout.Space(10);
                
                DrawSaveControls();
                EditorGUILayout.Space(10);
                
                if (showAllScooters)
                {
                    DrawAllScootersOverview();
                }
            }
            
            EditorGUILayout.EndScrollView();
        }
        
        private void DrawHeader()
        {
            GUILayout.Label("🎮 Aksesuar Canlı Ayarlayıcı", EditorStyles.boldLabel);
            
            EditorGUILayout.HelpBox(
                "Bu araç ile her motor için aksesuar pozisyonlarını canlı olarak ayarlayabilirsiniz.\n\n" +
                "✅ Play Mode'da bile kalıcı kayıt yapar!\n" +
                "✅ Her motor için ayrı ayar saklar\n\n" +
                "1. Motoru sahneye ekleyin veya Play Mode'a girin\n" +
                "2. Slot seçin ve değerleri ayarlayın\n" +
                "3. 'Kalıcı Kaydet' butonuna tıklayın",
                MessageType.Info);
        }
        
        private void DrawTargetSelection()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUILayout.Label("🎯 Hedef Seçimi", EditorStyles.boldLabel);
            
            EditorGUI.BeginChangeCheck();
            targetCharacter = (CharacterAccessoryPoints)EditorGUILayout.ObjectField(
                "Karakter", targetCharacter, typeof(CharacterAccessoryPoints), true);
            
            if (EditorGUI.EndChangeCheck() && targetCharacter != null)
            {
                UpdateScooterName();
                LoadCurrentSlotValues();
            }
            
            // Motor adını göster
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Motor Adı:", GUILayout.Width(80));
            
            GUI.backgroundColor = string.IsNullOrEmpty(currentScooterName) ? Color.red : Color.green;
            EditorGUILayout.LabelField(string.IsNullOrEmpty(currentScooterName) ? "(Bulunamadı)" : currentScooterName, EditorStyles.boldLabel);
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();
            
            // Offset asset referansı
            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.ObjectField("Offset Veritabanı", offsetsAsset, typeof(ScooterAccessoryOffsets), false);
            EditorGUI.EndDisabledGroup();
            
            autoRefresh = EditorGUILayout.Toggle("Otomatik Bul", autoRefresh);
            
            if (GUILayout.Button("Hedefi Yenile"))
            {
                targetCharacter = null;
                originalScales.Clear(); // Orijinal scale'leri temizle
                FindTargets();
                LoadCurrentSlotValues();
            }
            
            EditorGUILayout.EndVertical();
        }
        
        private void DrawSlotSelection()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUILayout.Label("📍 Slot Seçimi", EditorStyles.boldLabel);
            
            AccessorySlot previousSlot = selectedSlot;
            EditorGUI.BeginChangeCheck();
            selectedSlot = (AccessorySlot)EditorGUILayout.EnumPopup("Slot", selectedSlot);
            
            if (EditorGUI.EndChangeCheck())
            {
                // Slot değişti, bu slot için orijinal scale'i temizle ki yeniden yakalansın
                if (previousSlot != selectedSlot)
                {
                    originalScales.Remove(selectedSlot);
                }
                LoadCurrentSlotValues();
            }
            
            // Slot için kayıtlı değer var mı göster
            if (offsetsAsset != null && !string.IsNullOrEmpty(currentScooterName))
            {
                if (offsetsAsset.TryGetOffsets(currentScooterName, selectedSlot, out _, out _, out _))
                {
                    EditorGUILayout.HelpBox("✓ Bu slot için kayıtlı değer var", MessageType.None);
                }
                else
                {
                    EditorGUILayout.HelpBox("○ Bu slot için henüz değer kaydedilmemiş", MessageType.None);
                }
            }
            
            // Item seçimi (opsiyonel)
            if (shopCatalog != null)
            {
                var accessories = GetAccessoriesForSlot(selectedSlot);
                if (accessories.Count > 0)
                {
                    string[] names = new string[accessories.Count + 1];
                    names[0] = "(Slot Genel)";
                    for (int i = 0; i < accessories.Count; i++)
                    {
                        names[i + 1] = accessories[i].itemName;
                    }
                    
                    int currentIndex = 0;
                    if (selectedItem != null)
                    {
                        currentIndex = accessories.IndexOf(selectedItem) + 1;
                    }
                    
                    EditorGUI.BeginChangeCheck();
                    int newIndex = EditorGUILayout.Popup("Aksesuar", currentIndex, names);
                    if (EditorGUI.EndChangeCheck())
                    {
                        selectedItem = newIndex == 0 ? null : accessories[newIndex - 1];
                    }
                }
            }
            
            EditorGUILayout.EndVertical();
        }
        
        private void DrawLiveAdjustment()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUILayout.Label("📐 Pozisyon & Rotasyon", EditorStyles.boldLabel);
            
            EditorGUI.BeginChangeCheck();
            
            livePosition = EditorGUILayout.Vector3Field("Pozisyon Offset", livePosition);
            liveRotation = EditorGUILayout.Vector3Field("Rotasyon Offset", liveRotation);
            
            if (EditorGUI.EndChangeCheck())
            {
                ApplyLiveValues();
            }
            
            EditorGUILayout.BeginHorizontal();
            
            if (GUILayout.Button("Tümünü Sıfırla"))
            {
                livePosition = Vector3.zero;
                liveRotation = Vector3.zero;
                liveScale = Vector3.one;
                originalScales.Remove(selectedSlot); // Orijinal scale'i temizle ki aksesuar orijinal haline dönsün
                
                // Aksesuar varsa orijinal scale'ine geri dön
                if (targetCharacter != null)
                {
                    var equippedAccessory = targetCharacter.GetEquippedAccessoryInstance(selectedSlot);
                    if (equippedAccessory != null)
                    {
                        // Orijinal scale'i yeniden yakala
                        originalScales[selectedSlot] = equippedAccessory.transform.localScale;
                    }
                }
                
                ApplyLiveValues();
            }
            
            if (GUILayout.Button("Kayıtlı Değerleri Yükle"))
            {
                originalScales.Remove(selectedSlot); // Orijinal scale'i temizle
                LoadCurrentSlotValues();
            }
            
            EditorGUILayout.EndHorizontal();
            
            // Hızlı pozisyon ayar butonları
            EditorGUILayout.Space(5);
            GUILayout.Label("Hızlı Pozisyon Ayarları:", EditorStyles.miniLabel);
            
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+Y 0.01")) { livePosition.y += 0.01f; ApplyLiveValues(); }
            if (GUILayout.Button("-Y 0.01")) { livePosition.y -= 0.01f; ApplyLiveValues(); }
            if (GUILayout.Button("+Y 0.05")) { livePosition.y += 0.05f; ApplyLiveValues(); }
            if (GUILayout.Button("-Y 0.05")) { livePosition.y -= 0.05f; ApplyLiveValues(); }
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+X 0.01")) { livePosition.x += 0.01f; ApplyLiveValues(); }
            if (GUILayout.Button("-X 0.01")) { livePosition.x -= 0.01f; ApplyLiveValues(); }
            if (GUILayout.Button("+Z 0.01")) { livePosition.z += 0.01f; ApplyLiveValues(); }
            if (GUILayout.Button("-Z 0.01")) { livePosition.z -= 0.01f; ApplyLiveValues(); }
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.EndVertical();
            
            // Döndürme (Rotation) Ayarları - Ayrı bölüm
            DrawRotationAdjustment();
            
            // Boyut (Scale) Ayarları - Ayrı bölüm
            DrawScaleAdjustment();
        }
        
        private void DrawRotationAdjustment()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUILayout.Label("🔄 Döndürme (Rotation) Ayarları", EditorStyles.boldLabel);
            
            EditorGUI.BeginChangeCheck();
            
            // Detaylı X/Y/Z Rotation
            liveRotation = EditorGUILayout.Vector3Field("Rotasyon (Derece)", liveRotation);
            
            if (EditorGUI.EndChangeCheck())
            {
                ApplyLiveValues();
            }
            
            // Hızlı rotasyon butonları - Y ekseni (yatay döndürme)
            EditorGUILayout.Space(5);
            GUILayout.Label("Y Ekseni (Yatay Döndürme):", EditorStyles.miniLabel);
            
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("-90°")) { liveRotation.y -= 90f; ApplyLiveValues(); }
            if (GUILayout.Button("-45°")) { liveRotation.y -= 45f; ApplyLiveValues(); }
            if (GUILayout.Button("-15°")) { liveRotation.y -= 15f; ApplyLiveValues(); }
            if (GUILayout.Button("+15°")) { liveRotation.y += 15f; ApplyLiveValues(); }
            if (GUILayout.Button("+45°")) { liveRotation.y += 45f; ApplyLiveValues(); }
            if (GUILayout.Button("+90°")) { liveRotation.y += 90f; ApplyLiveValues(); }
            EditorGUILayout.EndHorizontal();
            
            // Hızlı rotasyon butonları - X ekseni (öne/arkaya eğilme)
            GUILayout.Label("X Ekseni (Öne/Arkaya Eğilme):", EditorStyles.miniLabel);
            
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("-45°")) { liveRotation.x -= 45f; ApplyLiveValues(); }
            if (GUILayout.Button("-15°")) { liveRotation.x -= 15f; ApplyLiveValues(); }
            if (GUILayout.Button("-5°")) { liveRotation.x -= 5f; ApplyLiveValues(); }
            if (GUILayout.Button("+5°")) { liveRotation.x += 5f; ApplyLiveValues(); }
            if (GUILayout.Button("+15°")) { liveRotation.x += 15f; ApplyLiveValues(); }
            if (GUILayout.Button("+45°")) { liveRotation.x += 45f; ApplyLiveValues(); }
            EditorGUILayout.EndHorizontal();
            
            // Hızlı rotasyon butonları - Z ekseni (yana yatma)
            GUILayout.Label("Z Ekseni (Yana Yatma):", EditorStyles.miniLabel);
            
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("-45°")) { liveRotation.z -= 45f; ApplyLiveValues(); }
            if (GUILayout.Button("-15°")) { liveRotation.z -= 15f; ApplyLiveValues(); }
            if (GUILayout.Button("-5°")) { liveRotation.z -= 5f; ApplyLiveValues(); }
            if (GUILayout.Button("+5°")) { liveRotation.z += 5f; ApplyLiveValues(); }
            if (GUILayout.Button("+15°")) { liveRotation.z += 15f; ApplyLiveValues(); }
            if (GUILayout.Button("+45°")) { liveRotation.z += 45f; ApplyLiveValues(); }
            EditorGUILayout.EndHorizontal();
            
            // Rotasyonu sıfırla butonu
            EditorGUILayout.Space(3);
            if (GUILayout.Button("🔄 Rotasyonu Sıfırla"))
            {
                liveRotation = Vector3.zero;
                ApplyLiveValues();
            }
            
            // Mevcut rotasyon gösterimi
            EditorGUILayout.Space(3);
            EditorGUILayout.HelpBox($"Mevcut Rotasyon: X:{liveRotation.x:F1}° Y:{liveRotation.y:F1}° Z:{liveRotation.z:F1}°", MessageType.None);
            
            EditorGUILayout.EndVertical();
        }
        
        private void DrawScaleAdjustment()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUILayout.Label("📏 Boyut (Scale) Ayarları", EditorStyles.boldLabel);
            
            EditorGUI.BeginChangeCheck();
            
            // Uniform Scale Slider
            float uniformScale = (liveScale.x + liveScale.y + liveScale.z) / 3f;
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Genel Boyut", GUILayout.Width(100));
            float newUniformScale = EditorGUILayout.Slider(uniformScale, 0.1f, 5f);
            EditorGUILayout.EndHorizontal();
            
            if (Mathf.Abs(newUniformScale - uniformScale) > 0.001f)
            {
                liveScale = Vector3.one * newUniformScale;
                ApplyLiveValues();
            }
            
            EditorGUILayout.Space(5);
            
            // Detaylı X/Y/Z Scale
            liveScale = EditorGUILayout.Vector3Field("Detaylı Scale (X/Y/Z)", liveScale);
            
            if (EditorGUI.EndChangeCheck())
            {
                ApplyLiveValues();
            }
            
            // Hızlı boyut butonları
            EditorGUILayout.Space(5);
            GUILayout.Label("Hızlı Boyut Ayarları:", EditorStyles.miniLabel);
            
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("0.5x")) { liveScale = Vector3.one * 0.5f; ApplyLiveValues(); }
            if (GUILayout.Button("0.75x")) { liveScale = Vector3.one * 0.75f; ApplyLiveValues(); }
            if (GUILayout.Button("1x")) { liveScale = Vector3.one; ApplyLiveValues(); }
            if (GUILayout.Button("1.25x")) { liveScale = Vector3.one * 1.25f; ApplyLiveValues(); }
            if (GUILayout.Button("1.5x")) { liveScale = Vector3.one * 1.5f; ApplyLiveValues(); }
            if (GUILayout.Button("2x")) { liveScale = Vector3.one * 2f; ApplyLiveValues(); }
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("-10%")) { liveScale *= 0.9f; ApplyLiveValues(); }
            if (GUILayout.Button("-5%")) { liveScale *= 0.95f; ApplyLiveValues(); }
            if (GUILayout.Button("+5%")) { liveScale *= 1.05f; ApplyLiveValues(); }
            if (GUILayout.Button("+10%")) { liveScale *= 1.1f; ApplyLiveValues(); }
            if (GUILayout.Button("+25%")) { liveScale *= 1.25f; ApplyLiveValues(); }
            EditorGUILayout.EndHorizontal();
            
            // Mevcut boyut gösterimi
            EditorGUILayout.Space(3);
            EditorGUILayout.HelpBox($"Mevcut Boyut: {liveScale.x:F2} x {liveScale.y:F2} x {liveScale.z:F2}", MessageType.None);
            
            EditorGUILayout.EndVertical();
        }
        
        private void DrawPreviewControls()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUILayout.Label("👁 Önizleme", EditorStyles.boldLabel);
            
            showGizmos = EditorGUILayout.Toggle("Gizmo Göster", showGizmos);
            
            EditorGUILayout.BeginHorizontal();
            
            if (GUILayout.Button("Önizleme Oluştur"))
            {
                CreatePreview();
            }
            
            if (GUILayout.Button("Önizlemeyi Kaldır"))
            {
                CleanupPreview();
            }
            
            EditorGUILayout.EndHorizontal();
            
            if (previewInstance != null)
            {
                EditorGUILayout.HelpBox($"Önizleme aktif: {previewInstance.name}", MessageType.None);
            }
            
            EditorGUILayout.EndVertical();
        }
        
        private void DrawSaveControls()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUILayout.Label("💾 Kaydet", EditorStyles.boldLabel);
            
            if (string.IsNullOrEmpty(currentScooterName))
            {
                EditorGUILayout.HelpBox("Motor adı bulunamadı! Hedefi yenileyin.", MessageType.Warning);
            }
            else if (offsetsAsset == null)
            {
                EditorGUILayout.HelpBox("Offset veritabanı bulunamadı!", MessageType.Error);
                
                if (GUILayout.Button("Veritabanı Oluştur"))
                {
                    LoadOrCreateOffsetsAsset();
                }
            }
            else
            {
                EditorGUILayout.HelpBox(
                    $"Motor: {currentScooterName}\n" +
                    $"Slot: {selectedSlot}\n" +
                    $"Pozisyon: {livePosition}\n" +
                    $"Rotasyon: {liveRotation}\n" +
                    $"Scale: {liveScale}",
                    MessageType.None);
                
                GUI.backgroundColor = Color.green;
                if (GUILayout.Button("💾 KALICI KAYDET", GUILayout.Height(40)))
                {
                    SaveToScriptableObject();
                }
                GUI.backgroundColor = Color.white;
                
                EditorGUILayout.Space(5);
                
                if (GUILayout.Button("Tüm Motorları ScooterLibrary'den Yükle"))
                {
                    offsetsAsset.LoadAllScootersFromLibrary();
                }
            }
            
            EditorGUILayout.EndVertical();
            
            // Tüm motorları göster toggle
            showAllScooters = EditorGUILayout.Foldout(showAllScooters, "Tüm Kayıtlı Motorlar", true);
        }
        
        private void DrawAllScootersOverview()
        {
            if (offsetsAsset == null) return;
            
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            var allNames = offsetsAsset.GetAllScooterNames();
            
            if (allNames.Count == 0)
            {
                EditorGUILayout.HelpBox("Henüz kayıtlı motor yok.", MessageType.Info);
            }
            else
            {
                foreach (var name in allNames)
                {
                    EditorGUILayout.BeginHorizontal();
                    
                    bool isCurrent = name == currentScooterName;
                    if (isCurrent) GUI.backgroundColor = Color.yellow;
                    
                    EditorGUILayout.LabelField(name, isCurrent ? EditorStyles.boldLabel : EditorStyles.label);
                    
                    GUI.backgroundColor = Color.white;
                    
                    EditorGUILayout.EndHorizontal();
                }
            }
            
            EditorGUILayout.EndVertical();
        }
        
        #region Helper Methods
        
        private void LoadCurrentSlotValues()
        {
            if (offsetsAsset == null || string.IsNullOrEmpty(currentScooterName))
            {
                livePosition = Vector3.zero;
                liveRotation = Vector3.zero;
                liveScale = Vector3.one;
                return;
            }
            
            if (offsetsAsset.TryGetOffsets(currentScooterName, selectedSlot, out var pos, out var rot, out var scale))
            {
                livePosition = pos;
                liveRotation = rot;
                liveScale = scale;
                
                ApplyLiveValues();
                
                Debug.Log($"[AccessoryLiveAdjuster] Değerler yüklendi: {currentScooterName}/{selectedSlot}");
            }
            else
            {
                // Kayıtlı değer yoksa varsayılan
                livePosition = Vector3.zero;
                liveRotation = Vector3.zero;
                liveScale = Vector3.one;
            }
        }
        
        private void ApplyLiveValues()
        {
            Transform slotTransform = targetCharacter?.GetSlotTransform(selectedSlot);
            
            if (previewInstance != null && slotTransform != null)
            {
                previewInstance.transform.localPosition = livePosition;
                previewInstance.transform.localRotation = Quaternion.Euler(liveRotation);
                
                // Preview için scale hesaplaması
                Vector3 parentLossyScale = slotTransform.lossyScale;
                Vector3 prefabOriginalScale = Vector3.one * 0.1f; // Preview küp için
                
                if (selectedItem != null && selectedItem.accessoryPrefab != null)
                {
                    prefabOriginalScale = selectedItem.accessoryPrefab.transform.localScale;
                }
                
                // Base scale hesapla
                Vector3 baseScale = new Vector3(
                    prefabOriginalScale.x / parentLossyScale.x,
                    prefabOriginalScale.y / parentLossyScale.y,
                    prefabOriginalScale.z / parentLossyScale.z
                );
                
                // Final scale = base * multiplier
                Vector3 finalScale = Vector3.Scale(baseScale, liveScale);
                previewInstance.transform.localScale = finalScale;
            }
            
            // Eğer sahnede gerçek aksesuar varsa onu da güncelle
            if (targetCharacter != null)
            {
                var equippedAccessory = targetCharacter.GetEquippedAccessoryInstance(selectedSlot);
                if (equippedAccessory != null)
                {
                    // Pozisyon ve rotasyon
                    equippedAccessory.transform.localPosition = livePosition;
                    equippedAccessory.transform.localRotation = Quaternion.Euler(liveRotation);
                    
                    // Scale için CharacterAccessoryPoints'in SetAccessoryScale metodunu kullan
                    // Bu metod base scale hesaplamasını doğru yapar
                    targetCharacter.SetAccessoryScale(selectedSlot, liveScale);
                    
                    Debug.Log($"[AccessoryLiveAdjuster] Değerler uygulandı: {selectedSlot} -> Pos:{livePosition}, Rot:{liveRotation}, ScaleMult:{liveScale}");
                }
            }
            
            SceneView.RepaintAll();
        }
        
        private void CreatePreview()
        {
            CleanupPreview();
            
            if (targetCharacter == null) return;
            
            Transform slotTransform = targetCharacter.GetSlotTransform(selectedSlot);
            if (slotTransform == null)
            {
                Debug.LogWarning($"Slot transform bulunamadı: {selectedSlot}");
                return;
            }
            
            // Önizleme için prefab veya basit küp
            GameObject prefabToUse = null;
            
            if (selectedItem != null && selectedItem.accessoryPrefab != null)
            {
                prefabToUse = selectedItem.accessoryPrefab;
            }
            
            if (prefabToUse != null)
            {
                previewInstance = (GameObject)PrefabUtility.InstantiatePrefab(prefabToUse);
            }
            else
            {
                previewInstance = GameObject.CreatePrimitive(PrimitiveType.Cube);
                previewInstance.transform.localScale = Vector3.one * 0.1f;
            }
            
            previewInstance.name = $"[PREVIEW] {selectedSlot}";
            previewInstance.transform.SetParent(slotTransform);
            previewInstance.transform.localPosition = livePosition;
            previewInstance.transform.localRotation = Quaternion.Euler(liveRotation);
            previewInstance.transform.localScale = liveScale;
            
            previewInstance.hideFlags = HideFlags.DontSave;
            
            Selection.activeGameObject = previewInstance;
            SceneView.FrameLastActiveSceneView();
        }
        
        private void CleanupPreview()
        {
            if (previewInstance != null)
            {
                DestroyImmediate(previewInstance);
                previewInstance = null;
            }
        }
        
        private List<ShopItemData> GetAccessoriesForSlot(AccessorySlot slot)
        {
            List<ShopItemData> result = new List<ShopItemData>();
            
            if (shopCatalog == null) return result;
            
            foreach (var item in shopCatalog.GetAllItems())
            {
                if (item.GetAccessorySlot() == slot && item.GetAccessorySlot() != AccessorySlot.None)
                {
                    result.Add(item);
                }
            }
            
            return result;
        }
        
        private void SaveToScriptableObject()
        {
            if (offsetsAsset == null || string.IsNullOrEmpty(currentScooterName))
            {
                Debug.LogError("[AccessoryLiveAdjuster] Kayıt yapılamadı - gerekli bilgiler eksik!");
                return;
            }
            
            offsetsAsset.SaveOffsets(currentScooterName, selectedSlot, livePosition, liveRotation, liveScale);
            
            EditorUtility.DisplayDialog(
                "Başarılı!",
                $"Offset kaydedildi:\n\n" +
                $"Motor: {currentScooterName}\n" +
                $"Slot: {selectedSlot}\n" +
                $"Pozisyon: {livePosition}\n" +
                $"Rotasyon: {liveRotation}\n" +
                $"Scale: {liveScale}\n\n" +
                $"Bu ayar artık kalıcıdır ve Play Mode'dan çıkınca da korunur.",
                "Tamam");
        }
        
        #endregion
        
        #region Scene GUI
        
        private void OnSceneGUI(SceneView sceneView)
        {
            if (!showGizmos || targetCharacter == null) return;
            
            DrawSlotGizmos();
            DrawSlotHandles();
        }
        
        private void DrawSlotGizmos()
        {
            foreach (AccessorySlot slot in System.Enum.GetValues(typeof(AccessorySlot)))
            {
                if (slot == AccessorySlot.None) continue;
                
                Transform slotTransform = targetCharacter.GetSlotTransform(slot);
                if (slotTransform == null) continue;
                
                bool isSelected = slot == selectedSlot;
                
                Handles.color = isSelected ? Color.green : Color.yellow;
                float size = isSelected ? 0.08f : 0.05f;
                
                if (Handles.Button(slotTransform.position, slotTransform.rotation, size, size, Handles.SphereHandleCap))
                {
                    selectedSlot = slot;
                    LoadCurrentSlotValues();
                    Repaint();
                }
                
                Handles.Label(slotTransform.position + Vector3.up * 0.1f, slot.ToString());
            }
        }
        
        private void DrawSlotHandles()
        {
            Transform slotTransform = targetCharacter.GetSlotTransform(selectedSlot);
            if (slotTransform == null) return;
            
            EditorGUI.BeginChangeCheck();
            Vector3 worldPos = slotTransform.TransformPoint(livePosition);
            Vector3 newWorldPos = Handles.PositionHandle(worldPos, slotTransform.rotation);
            
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(this, "Aksesuar Pozisyon Değiştir");
                livePosition = slotTransform.InverseTransformPoint(newWorldPos);
                ApplyLiveValues();
                Repaint();
            }
        }
        
        #endregion
    }
}

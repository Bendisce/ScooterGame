using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScooterGame.Shop
{
    /// <summary>
    /// Karakterin aksesuar bağlama noktalarını tanımlar.
    /// Bu scripti karakter/rider GameObject'ine ekleyin ve
    /// Inspector'da her slot için uygun Transform'u atayın.
    /// </summary>
    public class CharacterAccessoryPoints : MonoBehaviour
    {
        [Header("Bağlama Noktaları")]
        [Tooltip("Baş - Kask için (genellikle Head bone)")]
        [SerializeField] private Transform headPoint;
        
        [Tooltip("Sırt - Pelerin/Çanta için (genellikle Spine veya Chest bone)")]
        [SerializeField] private Transform backPoint;
        
        [Tooltip("Sol El - Kalkan için")]
        [SerializeField] private Transform leftHandPoint;
        
        [Tooltip("Sağ El - Kılıç/Balta için")]
        [SerializeField] private Transform rightHandPoint;
        
        [Header("Otomatik Arama Ayarları")]
        [Tooltip("Eğer noktalar atanmamışsa, bu isimleri içeren bone'ları otomatik ara")]
        [SerializeField] private bool autoFindPoints = true;
        
        [SerializeField] private string[] headBoneNames = { "Head", "head", "Bip01_Head", "mixamorig:Head" };
        [SerializeField] private string[] backBoneNames = { "Spine2", "Spine1", "Chest", "spine_02", "mixamorig:Spine2" };
        [SerializeField] private string[] leftHandBoneNames = { "LeftHand", "Hand_L", "L_Hand", "mixamorig:LeftHand", "Bip01_L_Hand" };
        [SerializeField] private string[] rightHandBoneNames = { "RightHand", "Hand_R", "R_Hand", "mixamorig:RightHand", "Bip01_R_Hand" };
        
        // Mevcut kuşanılmış aksesuarların instance'ları
        private Dictionary<AccessorySlot, GameObject> _equippedInstances = new Dictionary<AccessorySlot, GameObject>();
        
        // Her slot için temel scale değerleri (parent kompanzasyonu uygulanmış hali)
        private Dictionary<AccessorySlot, Vector3> _baseScales = new Dictionary<AccessorySlot, Vector3>();
        
        // Motor bazlı offset override component'i
        private AccessoryOffsetOverride _offsetOverride;
        
        public static CharacterAccessoryPoints Instance { get; private set; }
        
        private void Awake()
        {
            // Singleton - birden fazla karakter olabilir, bu yüzden sadece aktif olanı kullan
            Instance = this;
            
            // Motor bazlı offset override'ı ara
            FindOffsetOverride();
            
            if (autoFindPoints)
            {
                AutoFindMissingPoints();
            }
        }
        
        /// <summary>
        /// Motor/araç üzerindeki AccessoryOffsetOverride component'ini bulur
        /// </summary>
        private void FindOffsetOverride()
        {
            // Önce kendi üzerimizde ara
            _offsetOverride = GetComponent<AccessoryOffsetOverride>();
            
            if (_offsetOverride == null)
            {
                // Parent'larda ara (motor prefab'ında olabilir)
                _offsetOverride = GetComponentInParent<AccessoryOffsetOverride>();
            }
            
            if (_offsetOverride == null)
            {
                // Root'ta ara
                Transform root = transform.root;
                if (root != transform)
                {
                    _offsetOverride = root.GetComponent<AccessoryOffsetOverride>();
                }
            }
            
            if (_offsetOverride != null)
            {
                Debug.Log($"[CharacterAccessoryPoints] Offset override bulundu: {_offsetOverride.gameObject.name}");
            }
        }
        
        private void Start()
        {
            Debug.Log($"[CharacterAccessoryPoints] Start() çağrıldı - {gameObject.name}");
            
            // ShopInventoryManager event'lerine abone ol
            if (ShopInventoryManager.Instance != null)
            {
                ShopInventoryManager.Instance.OnAccessoryEquipped += HandleAccessoryEquipped;
                Debug.Log("[CharacterAccessoryPoints] ShopInventoryManager event'ine abone olundu.");
            }
            else
            {
                Debug.LogWarning("[CharacterAccessoryPoints] ShopInventoryManager.Instance null!");
            }
            
            // Bağlama noktalarını logla
            Debug.Log($"[CharacterAccessoryPoints] Bağlama noktaları - Head: {(headPoint != null ? headPoint.name : "YOK")}, Back: {(backPoint != null ? backPoint.name : "YOK")}, LeftHand: {(leftHandPoint != null ? leftHandPoint.name : "YOK")}, RightHand: {(rightHandPoint != null ? rightHandPoint.name : "YOK")}");
            
            // Spawn olduğunda mevcut kuşanılmış aksesuarları yükle
            LoadEquippedAccessoriesOnSpawn();
        }
        
        private void OnDestroy()
        {
            if (ShopInventoryManager.Instance != null)
            {
                ShopInventoryManager.Instance.OnAccessoryEquipped -= HandleAccessoryEquipped;
            }
            
            if (Instance == this)
                Instance = null;
        }
        
        #region Public Methods
        
        /// <summary>
        /// Belirtilen slot için bağlama noktasını döndürür
        /// </summary>
        public Transform GetAttachPoint(AccessorySlot slot)
        {
            return slot switch
            {
                AccessorySlot.Head => headPoint,
                AccessorySlot.Back => backPoint,
                AccessorySlot.LeftHand => leftHandPoint,
                AccessorySlot.RightHand => rightHandPoint,
                _ => null
            };
        }
        
        /// <summary>
        /// Belirtilen slot için bağlama noktası Transform'unu döndürür (Editor için alias)
        /// </summary>
        public Transform GetSlotTransform(AccessorySlot slot)
        {
            return GetAttachPoint(slot);
        }
        
        /// <summary>
        /// Belirtilen slotta kuşanılmış aksesuar instance'ını döndürür
        /// </summary>
        public GameObject GetEquippedAccessoryInstance(AccessorySlot slot)
        {
            if (_equippedInstances.TryGetValue(slot, out GameObject instance))
            {
                return instance;
            }
            return null;
        }
        
        /// <summary>
        /// Bir aksesuar prefab'ını ilgili slota bağlar
        /// </summary>
        public GameObject AttachAccessory(AccessorySlot slot, GameObject prefab, Vector3 posOffset, Vector3 rotOffset, Vector3 scale)
        {
            if (prefab == null) return null;
            
            Transform attachPoint = GetAttachPoint(slot);
            if (attachPoint == null)
            {
                Debug.LogWarning($"[CharacterAccessoryPoints] Slot için bağlama noktası bulunamadı: {slot}");
                return null;
            }
            
            // Önceki aksesuar varsa kaldır
            RemoveAccessory(slot);
            
            // Yeni aksesuar oluştur
            GameObject instance = Instantiate(prefab, attachPoint);
            instance.transform.localPosition = posOffset;
            instance.transform.localRotation = Quaternion.Euler(rotOffset);
            
            // Scale hesaplaması:
            // 1. Prefab'ın orijinal scale'ini al
            Vector3 prefabOriginalScale = prefab.transform.localScale;
            
            // 2. Parent'ın world scale'ini hesaba kat (karakter çok küçük olabilir)
            Vector3 parentLossyScale = attachPoint.lossyScale;
            
            // 3. Base scale = prefab scale / parent scale (1x için temel değer)
            Vector3 baseScale = new Vector3(
                prefabOriginalScale.x / parentLossyScale.x,
                prefabOriginalScale.y / parentLossyScale.y,
                prefabOriginalScale.z / parentLossyScale.z
            );
            
            // 4. Base scale'i sakla (sonradan scale değiştirmek için)
            _baseScales[slot] = baseScale;
            
            // 5. Final scale = base scale * kullanıcı scale çarpanı
            Vector3 finalScale = Vector3.Scale(baseScale, scale);
            
            instance.transform.localScale = finalScale;
            
            // Curved World shader uygula (karakter ile aynı curve'u takip etmesi için)
            ApplyCurvedWorldShader(instance);
            
            // Pelerin için rüzgar efekti ekle
            if (slot == AccessorySlot.Back)
            {
                AddCapeWindEffect(instance);
            }
            
            Debug.Log($"[CharacterAccessoryPoints] Aksesuar bağlandı: {prefab.name} -> {slot}\n" +
                      $"  PrefabScale: {prefabOriginalScale}, UserScale: {scale}, ParentScale: {parentLossyScale}\n" +
                      $"  BaseScale: {baseScale}, FinalLocalScale: {finalScale}");
            
            _equippedInstances[slot] = instance;
            
            return instance;
        }
        
        /// <summary>
        /// Pelerin için rüzgar efekti ekler
        /// </summary>
        private void AddCapeWindEffect(GameObject capeInstance)
        {
            if (capeInstance == null) return;
            
            var windEffect = capeInstance.GetComponent<ScooterGame.Systems.CapeWindEffect>();
            if (windEffect == null)
            {
                windEffect = capeInstance.AddComponent<ScooterGame.Systems.CapeWindEffect>();
                Debug.Log($"[CharacterAccessoryPoints] Pelerin rüzgar efekti eklendi: {capeInstance.name}");
            }
        }
        
        /// <summary>
        /// Belirli bir slottaki aksesuarın scale'ini runtime'da değiştirir.
        /// scaleMultiplier = (1,1,1) orijinal boyut, (2,2,2) 2 kat büyük demek.
        /// Cape gibi Armature içeren prefablar için özel işlem yapar.
        /// </summary>
        public void SetAccessoryScale(AccessorySlot slot, Vector3 scaleMultiplier)
        {
            if (!_equippedInstances.TryGetValue(slot, out GameObject instance) || instance == null)
            {
                Debug.LogWarning($"[CharacterAccessoryPoints] SetAccessoryScale: Slot'ta aksesuar yok: {slot}");
                return;
            }
            
            if (!_baseScales.TryGetValue(slot, out Vector3 baseScale))
            {
                Debug.LogWarning($"[CharacterAccessoryPoints] SetAccessoryScale: Base scale bulunamadı: {slot}");
                return;
            }
            
            // Armature içeren prefablar için özel işlem (Cape gibi)
            Transform armature = instance.transform.Find("Armature");
            if (armature != null)
            {
                // SkinnedMeshRenderer'lı prefablar için:
                // Root'un scale'ini değiştiriyoruz, ama Armature'ın local position'ını
                // scale ile ters orantılı ayarlıyoruz ki kayma olmasın
                
                // Orijinal değerleri kaydet
                if (!_armatureBaseScales.TryGetValue(slot, out Vector3 armatureOrigPos))
                {
                    // İlk seferde armature'ın orijinal pozisyonunu kaydet
                    armatureOrigPos = armature.localPosition;
                    _armatureBaseScales[slot] = armatureOrigPos;
                }
                
                // Root scale = base scale * multiplier
                Vector3 finalRootScale = Vector3.Scale(baseScale, scaleMultiplier);
                instance.transform.localScale = finalRootScale;
                
                // Armature pozisyonunu kompanse et
                // Scale büyüdükçe pozisyon da büyüyor, bunu engellemek için
                // pozisyonu scale ile bölüyoruz (uniform scale varsayımı)
                float avgMultiplier = (scaleMultiplier.x + scaleMultiplier.y + scaleMultiplier.z) / 3f;
                if (avgMultiplier > 0.001f)
                {
                    // Pozisyonu orijinale yakın tut - sadece scale değişsin
                    // Armature'ın pozisyonunu scale ile ters orantılı ayarla
                    Vector3 compensatedPos = new Vector3(
                        armatureOrigPos.x / scaleMultiplier.x,
                        armatureOrigPos.y / scaleMultiplier.y,
                        armatureOrigPos.z / scaleMultiplier.z
                    );
                    armature.localPosition = compensatedPos;
                }
                
                Debug.Log($"[CharacterAccessoryPoints] CAPE Scale güncellendi: {slot}\n" +
                    $"  BaseScale: {baseScale}, Multiplier: {scaleMultiplier}\n" +
                    $"  FinalRootScale: {finalRootScale}\n" +
                    $"  ArmatureOrigPos: {armatureOrigPos}, CompensatedPos: {armature.localPosition}");
            }
            else
            {
                // Normal prefab - root scale'ini değiştir
                Vector3 finalScale = Vector3.Scale(baseScale, scaleMultiplier);
                instance.transform.localScale = finalScale;
                
                Debug.Log($"[CharacterAccessoryPoints] ROOT Scale güncellendi: {slot}\n" +
                    $"  BaseScale: {baseScale}\n" +
                    $"  Multiplier: {scaleMultiplier}\n" +
                    $"  FinalLocalScale: {finalScale}");
            }
        }
        
        // Armature orijinal pozisyonları için dictionary (scale kompansasyonu için)
        private Dictionary<AccessorySlot, Vector3> _armatureBaseScales = new Dictionary<AccessorySlot, Vector3>();
        
        /// <summary>
        /// Belirli bir slottaki aksesuarın base scale'ini döndürür
        /// </summary>
        public Vector3 GetAccessoryBaseScale(AccessorySlot slot)
        {
            if (_baseScales.TryGetValue(slot, out Vector3 baseScale))
            {
                return baseScale;
            }
            return Vector3.one;
        }
        
        /// <summary>
        /// Aksesuar'a Curved World shader uygular
        /// </summary>
        private void ApplyCurvedWorldShader(GameObject accessoryInstance)
        {
            Shader curvedShader = Shader.Find("Custom/CurvedSimpleLit");
            if (curvedShader == null) return;
            
            // SkinnedMeshRenderer'lar
            foreach (var renderer in accessoryInstance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                ConvertRendererMaterials(renderer, curvedShader);
            }
            
            // MeshRenderer'lar
            foreach (var renderer in accessoryInstance.GetComponentsInChildren<MeshRenderer>(true))
            {
                ConvertRendererMaterials(renderer, curvedShader);
            }
        }
        
        private void ConvertRendererMaterials(Renderer renderer, Shader curvedShader)
        {
            Material[] newMaterials = new Material[renderer.sharedMaterials.Length];
            for (int i = 0; i < renderer.sharedMaterials.Length; i++)
            {
                Material oldMat = renderer.sharedMaterials[i];
                if (oldMat == null)
                {
                    newMaterials[i] = null;
                    continue;
                }
                
                if (oldMat.shader == curvedShader)
                {
                    newMaterials[i] = oldMat;
                    continue;
                }
                
                // TAMAMEN YENİ material oluştur (keyword state almamak için)
                Material newMat = new Material(curvedShader);
                newMat.name = oldMat.name + "_Curved";
                
                // Görsel property'leri kopyala
                if (oldMat.HasProperty("_MainTex") && oldMat.GetTexture("_MainTex") != null)
                    newMat.SetTexture("_BaseMap", oldMat.GetTexture("_MainTex"));
                else if (oldMat.HasProperty("_BaseMap") && oldMat.GetTexture("_BaseMap") != null)
                    newMat.SetTexture("_BaseMap", oldMat.GetTexture("_BaseMap"));
                
                if (oldMat.HasProperty("_Color"))
                    newMat.SetColor("_BaseColor", oldMat.GetColor("_Color"));
                else if (oldMat.HasProperty("_BaseColor"))
                    newMat.SetColor("_BaseColor", oldMat.GetColor("_BaseColor"));
                
                newMaterials[i] = newMat;
            }
            renderer.materials = newMaterials;
        }
        
        /// <summary>
        /// ShopItemData kullanarak aksesuar bağlar.
        /// Önce ScooterAccessoryOffsets'ten motor bazlı offset'leri kontrol eder,
        /// sonra AccessoryOffsetOverride'ı kontrol eder, en son varsayılanları kullanır.
        /// </summary>
        public GameObject AttachAccessory(ShopItemData itemData)
        {
            if (itemData == null || !itemData.IsAccessory() || itemData.accessoryPrefab == null)
                return null;
            
            Vector3 posOffset;
            Vector3 rotOffset;
            Vector3 scaleMultiplier;
            
            AccessorySlot slot = itemData.GetAccessorySlot();
            
            // Önce ScooterAccessoryOffsets'ten kontrol et (ScriptableObject tabanlı, kalıcı)
            string scooterName = transform.root.name.Replace("(Clone)", "").Trim();
            var offsetsAsset = ScooterAccessoryOffsets.Instance;
            
            if (offsetsAsset != null && offsetsAsset.TryGetOffsets(scooterName, slot, out var soPos, out var soRot, out var soScale))
            {
                // ScriptableObject'ten gelen değerler - varsayılanlara ekle
                posOffset = itemData.positionOffset + soPos;
                rotOffset = itemData.rotationOffset + soRot;
                scaleMultiplier = Vector3.Scale(itemData.scaleMultiplier, soScale);
                Debug.Log($"[CharacterAccessoryPoints] ScooterAccessoryOffsets uygulandı: {scooterName}/{slot} -> pos:{soPos}, rot:{soRot}, scale:{soScale}");
            }
            // Sonra AccessoryOffsetOverride kontrol et (component tabanlı)
            else if (_offsetOverride != null)
            {
                _offsetOverride.GetFinalOffsets(itemData, out posOffset, out rotOffset, out scaleMultiplier);
                Debug.Log($"[CharacterAccessoryPoints] AccessoryOffsetOverride uygulandı: {itemData.itemId} -> pos:{posOffset}, rot:{rotOffset}, scale:{scaleMultiplier}");
            }
            else
            {
                posOffset = itemData.positionOffset;
                rotOffset = itemData.rotationOffset;
                scaleMultiplier = itemData.scaleMultiplier;
            }
            
            return AttachAccessory(
                slot,
                itemData.accessoryPrefab,
                posOffset,
                rotOffset,
                scaleMultiplier
            );
        }
        
        /// <summary>
        /// Belirtilen slottaki aksesuarı kaldırır
        /// </summary>
        public void RemoveAccessory(AccessorySlot slot)
        {
            if (_equippedInstances.TryGetValue(slot, out GameObject instance))
            {
                if (instance != null)
                {
                    Destroy(instance);
                }
                _equippedInstances.Remove(slot);
                
                Debug.Log($"[CharacterAccessoryPoints] Aksesuar kaldırıldı: {slot}");
            }
        }
        
        /// <summary>
        /// Tüm aksesuarları kaldırır
        /// </summary>
        public void RemoveAllAccessories()
        {
            foreach (var slot in new List<AccessorySlot>(_equippedInstances.Keys))
            {
                RemoveAccessory(slot);
            }
        }
        
        /// <summary>
        /// Belirtilen slotta aksesuar var mı?
        /// </summary>
        public bool HasAccessory(AccessorySlot slot)
        {
            return _equippedInstances.TryGetValue(slot, out GameObject instance) && instance != null;
        }
        
        /// <summary>
        /// Belirtilen slottaki aksesuar instance'ını döndürür
        /// </summary>
        public GameObject GetAccessoryInstance(AccessorySlot slot)
        {
            return _equippedInstances.TryGetValue(slot, out GameObject instance) ? instance : null;
        }
        
        #endregion
        
        #region Auto Find
        
        private void AutoFindMissingPoints()
        {
            if (headPoint == null)
                headPoint = FindBoneByNames(headBoneNames);
            
            if (backPoint == null)
                backPoint = FindBoneByNames(backBoneNames);
            
            if (leftHandPoint == null)
                leftHandPoint = FindBoneByNames(leftHandBoneNames);
            
            if (rightHandPoint == null)
                rightHandPoint = FindBoneByNames(rightHandBoneNames);
            
            LogMissingPoints();
        }
        
        private Transform FindBoneByNames(string[] names)
        {
            foreach (var boneName in names)
            {
                Transform found = FindChildRecursive(transform, boneName);
                if (found != null)
                    return found;
            }
            return null;
        }
        
        private Transform FindChildRecursive(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name.Contains(name) || child.name.Equals(name, StringComparison.OrdinalIgnoreCase))
                    return child;
                
                Transform found = FindChildRecursive(child, name);
                if (found != null)
                    return found;
            }
            return null;
        }
        
        private void LogMissingPoints()
        {
            if (headPoint == null)
                Debug.LogWarning("[CharacterAccessoryPoints] Head bağlama noktası bulunamadı!");
            
            if (backPoint == null)
                Debug.LogWarning("[CharacterAccessoryPoints] Back bağlama noktası bulunamadı!");
            
            if (leftHandPoint == null)
                Debug.LogWarning("[CharacterAccessoryPoints] LeftHand bağlama noktası bulunamadı!");
            
            if (rightHandPoint == null)
                Debug.LogWarning("[CharacterAccessoryPoints] RightHand bağlama noktası bulunamadı!");
        }
        
        #endregion
        
        #region Accessory Loading
        
        /// <summary>
        /// Karakter spawn olduğunda mevcut kuşanılmış aksesuarları yükler
        /// </summary>
        private void LoadEquippedAccessoriesOnSpawn()
        {
            if (ShopInventoryManager.Instance == null)
            {
                Debug.LogWarning("[CharacterAccessoryPoints] ShopInventoryManager bulunamadı, aksesuarlar yüklenemedi.");
                return;
            }
            
            var equippedAccessories = ShopInventoryManager.Instance.GetAllEquippedAccessories();
            
            Debug.Log($"[CharacterAccessoryPoints] Spawn - {equippedAccessories.Count} kuşanılmış aksesuar yükleniyor...");
            
            foreach (var kvp in equippedAccessories)
            {
                AccessorySlot slot = kvp.Key;
                string itemId = kvp.Value;
                
                var itemData = FindItemDataById(itemId);
                if (itemData != null && itemData.accessoryPrefab != null)
                {
                    AttachAccessory(itemData);
                    Debug.Log($"[CharacterAccessoryPoints] Aksesuar yüklendi: {itemId} -> {slot}");
                }
                else
                {
                    Debug.LogWarning($"[CharacterAccessoryPoints] Aksesuar yüklenemedi: {itemId} (prefab yok veya item bulunamadı)");
                }
            }
        }
        
        #endregion
        
        #region Event Handlers
        
        private void HandleAccessoryEquipped(AccessorySlot slot, string itemId)
        {
            // Boş ID ise aksesuar çıkarıldı demektir
            if (string.IsNullOrEmpty(itemId))
            {
                RemoveAccessory(slot);
                return;
            }
            
            // Item data'yı bul ve bağla
            var itemData = FindItemDataById(itemId);
            if (itemData != null)
            {
                AttachAccessory(itemData);
            }
        }
        
        private ShopItemData FindItemDataById(string itemId)
        {
            // Önce Resources'dan ShopCatalog'u yükle
            var catalog = Resources.Load<ShopCatalog>("Shop/ShopCatalog");
            
            if (catalog == null)
            {
                // Alternatif yollar dene
                catalog = Resources.Load<ShopCatalog>("ShopCatalog");
            }
            
            if (catalog == null)
            {
                // Sahnede ara
                catalog = FindFirstObjectByType<ShopCatalog>();
            }
            
            if (catalog == null)
            {
                // Tüm Resources'ı ara
                var catalogs = Resources.LoadAll<ShopCatalog>("");
                catalog = catalogs.Length > 0 ? catalogs[0] : null;
            }
            
            if (catalog != null)
            {
                return catalog.GetItemById(itemId);
            }
            
            Debug.LogError("[CharacterAccessoryPoints] ShopCatalog bulunamadı!");
            return null;
        }
        
        #endregion
        
        #region Editor Helpers
        
#if UNITY_EDITOR
        [ContextMenu("Auto Find All Points")]
        private void EditorAutoFindPoints()
        {
            autoFindPoints = true;
            AutoFindMissingPoints();
            
            Debug.Log($"[CharacterAccessoryPoints] Otomatik arama tamamlandı:\n" +
                $"  Head: {(headPoint != null ? headPoint.name : "Bulunamadı")}\n" +
                $"  Back: {(backPoint != null ? backPoint.name : "Bulunamadı")}\n" +
                $"  LeftHand: {(leftHandPoint != null ? leftHandPoint.name : "Bulunamadı")}\n" +
                $"  RightHand: {(rightHandPoint != null ? rightHandPoint.name : "Bulunamadı")}");
        }
        
        private void OnDrawGizmosSelected()
        {
            DrawPointGizmo(headPoint, Color.cyan, "Head");
            DrawPointGizmo(backPoint, Color.magenta, "Back");
            DrawPointGizmo(leftHandPoint, Color.blue, "L-Hand");
            DrawPointGizmo(rightHandPoint, Color.red, "R-Hand");
        }
        
        private void DrawPointGizmo(Transform point, Color color, string label)
        {
            if (point == null) return;
            
            Gizmos.color = color;
            Gizmos.DrawWireSphere(point.position, 0.05f);
            Gizmos.DrawRay(point.position, point.forward * 0.1f);
            
            #if UNITY_EDITOR
            UnityEditor.Handles.Label(point.position + Vector3.up * 0.1f, label);
            #endif
        }
#endif
        
        #endregion
    }
}

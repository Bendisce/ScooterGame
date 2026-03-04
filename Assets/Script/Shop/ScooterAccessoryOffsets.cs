using UnityEngine;
using System;
using System.Collections.Generic;

namespace ScooterGame.Shop
{
    /// <summary>
    /// Tek bir slot için offset verileri
    /// </summary>
    [Serializable]
    public class AccessorySlotOffset
    {
        public AccessorySlot slot;
        public Vector3 positionOffset;
        public Vector3 rotationOffset;
        public Vector3 scaleMultiplier = Vector3.one;
        
        public AccessorySlotOffset(AccessorySlot slot)
        {
            this.slot = slot;
            this.positionOffset = Vector3.zero;
            this.rotationOffset = Vector3.zero;
            this.scaleMultiplier = Vector3.one;
        }
    }
    
    /// <summary>
    /// Tek bir motor için tüm aksesuar offset'leri
    /// </summary>
    [Serializable]
    public class ScooterOffsetData
    {
        [Tooltip("Motor prefab adı (benzersiz tanımlayıcı)")]
        public string scooterName;
        
        [Tooltip("Bu motor için slot offset'leri")]
        public List<AccessorySlotOffset> slotOffsets = new List<AccessorySlotOffset>();
        
        public ScooterOffsetData(string name)
        {
            scooterName = name;
            
            // Tüm slotlar için varsayılan değerler oluştur
            foreach (AccessorySlot slot in Enum.GetValues(typeof(AccessorySlot)))
            {
                if (slot == AccessorySlot.None) continue;
                slotOffsets.Add(new AccessorySlotOffset(slot));
            }
        }
        
        public AccessorySlotOffset GetSlotOffset(AccessorySlot slot)
        {
            return slotOffsets.Find(s => s.slot == slot);
        }
        
        public void SetSlotOffset(AccessorySlot slot, Vector3 position, Vector3 rotation, Vector3 scale)
        {
            var slotOffset = GetSlotOffset(slot);
            if (slotOffset == null)
            {
                slotOffset = new AccessorySlotOffset(slot);
                slotOffsets.Add(slotOffset);
            }
            
            slotOffset.positionOffset = position;
            slotOffset.rotationOffset = rotation;
            slotOffset.scaleMultiplier = scale;
        }
    }
    
    /// <summary>
    /// Tüm motorlar için aksesuar offset verilerini saklayan ScriptableObject.
    /// Bu dosya Play Mode'da bile düzenlenebilir ve kalıcıdır.
    /// </summary>
    [CreateAssetMenu(fileName = "ScooterAccessoryOffsets", menuName = "ScooterGame/Scooter Accessory Offsets")]
    public class ScooterAccessoryOffsets : ScriptableObject
    {
        [SerializeField]
        private List<ScooterOffsetData> scooterOffsets = new List<ScooterOffsetData>();
        
        private static ScooterAccessoryOffsets _instance;
        public static ScooterAccessoryOffsets Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Resources.Load<ScooterAccessoryOffsets>("ScooterAccessoryOffsets");
                    
                    if (_instance == null)
                    {
                        Debug.LogWarning("[ScooterAccessoryOffsets] Resources/ScooterAccessoryOffsets bulunamadı!");
                    }
                }
                return _instance;
            }
        }
        
        /// <summary>
        /// Belirli bir motor için offset verilerini al
        /// </summary>
        public ScooterOffsetData GetScooterData(string scooterName)
        {
            // Tam eşleşme ara
            var data = scooterOffsets.Find(s => s.scooterName == scooterName);
            
            // Clone suffix'i kaldırarak ara
            if (data == null && scooterName.Contains("(Clone)"))
            {
                string cleanName = scooterName.Replace("(Clone)", "").Trim();
                data = scooterOffsets.Find(s => s.scooterName == cleanName);
            }
            
            // Prefix eşleşmesi dene (örn: "SuperMotors_2" ile "SuperMotors_2_Variant")
            if (data == null)
            {
                data = scooterOffsets.Find(s => scooterName.StartsWith(s.scooterName) || s.scooterName.StartsWith(scooterName.Replace("(Clone)", "").Trim()));
            }
            
            return data;
        }
        
        /// <summary>
        /// Motor için offset verisi al, yoksa oluştur
        /// </summary>
        public ScooterOffsetData GetOrCreateScooterData(string scooterName)
        {
            // Clone suffix'ini temizle
            string cleanName = scooterName.Replace("(Clone)", "").Trim();
            
            var data = GetScooterData(cleanName);
            if (data == null)
            {
                data = new ScooterOffsetData(cleanName);
                scooterOffsets.Add(data);
                
                Debug.Log($"[ScooterAccessoryOffsets] Yeni motor verisi oluşturuldu: {cleanName}");
                
                #if UNITY_EDITOR
                UnityEditor.EditorUtility.SetDirty(this);
                #endif
            }
            
            return data;
        }
        
        /// <summary>
        /// Belirli bir motor ve slot için offset'leri al
        /// </summary>
        public bool TryGetOffsets(string scooterName, AccessorySlot slot, out Vector3 position, out Vector3 rotation, out Vector3 scale)
        {
            position = Vector3.zero;
            rotation = Vector3.zero;
            scale = Vector3.one;
            
            var scooterData = GetScooterData(scooterName);
            if (scooterData == null) return false;
            
            var slotOffset = scooterData.GetSlotOffset(slot);
            if (slotOffset == null) return false;
            
            position = slotOffset.positionOffset;
            rotation = slotOffset.rotationOffset;
            scale = slotOffset.scaleMultiplier;
            
            return true;
        }
        
        /// <summary>
        /// Belirli bir motor ve slot için offset'leri kaydet
        /// </summary>
        public void SaveOffsets(string scooterName, AccessorySlot slot, Vector3 position, Vector3 rotation, Vector3 scale)
        {
            var scooterData = GetOrCreateScooterData(scooterName);
            scooterData.SetSlotOffset(slot, position, rotation, scale);
            
            Debug.Log($"[ScooterAccessoryOffsets] Kaydedildi: {scooterName} / {slot} - Pos:{position}, Rot:{rotation}, Scale:{scale}");
            
            #if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssets();
            #endif
        }
        
        /// <summary>
        /// Tüm motor isimlerini listele
        /// </summary>
        public List<string> GetAllScooterNames()
        {
            List<string> names = new List<string>();
            foreach (var data in scooterOffsets)
            {
                names.Add(data.scooterName);
            }
            return names;
        }
        
        #if UNITY_EDITOR
        [ContextMenu("Tüm Motorları ScooterLibrary'den Yükle")]
        public void LoadAllScootersFromLibrary()
        {
            var library = Resources.Load<ScooterGame.Data.ScooterLibrary>("ScooterLibrary");
            if (library == null)
            {
                Debug.LogError("ScooterLibrary bulunamadı!");
                return;
            }
            
            foreach (var scooter in library.scooters)
            {
                if (scooter == null || scooter.scooterPrefab == null) continue;
                
                string name = scooter.scooterPrefab.name;
                GetOrCreateScooterData(name);
            }
            
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssets();
            
            Debug.Log($"[ScooterAccessoryOffsets] {scooterOffsets.Count} motor yüklendi.");
        }
        #endif
    }
}

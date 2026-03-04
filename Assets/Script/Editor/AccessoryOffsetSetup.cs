using UnityEngine;
using UnityEditor;
using ScooterGame.Shop;

namespace ScooterGame.Editor
{
    /// <summary>
    /// Motor prefab'larına AccessoryOffsetOverride component'i eklemek için editor araçları
    /// </summary>
    public class AccessoryOffsetSetup : EditorWindow
    {
        private GameObject selectedPrefab;
        private Vector2 scrollPos;
        
        [MenuItem("ScooterGame/Accessories/Aksesuar Offset Ayarları")]
        public static void ShowWindow()
        {
            GetWindow<AccessoryOffsetSetup>("Aksesuar Offset Ayarları");
        }
        
        private void OnGUI()
        {
            GUILayout.Label("Motor Bazlı Aksesuar Offset Ayarları", EditorStyles.boldLabel);
            EditorGUILayout.Space();
            
            EditorGUILayout.HelpBox(
                "Her motor farklı karakter pozisyonu kullandığı için aksesuarlar düzgün yerleşmiyor mu?\n\n" +
                "Bu araç ile her motor prefab'ına AccessoryOffsetOverride component'i ekleyebilir ve " +
                "motor özel aksesuar pozisyonlarını ayarlayabilirsiniz.",
                MessageType.Info);
            
            EditorGUILayout.Space();
            
            if (GUILayout.Button("Tüm Motor Prefab'larına Override Ekle", GUILayout.Height(30)))
            {
                AddOverrideToAllScooterPrefabs();
            }
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
            
            GUILayout.Label("Tek Prefab İşlemleri", EditorStyles.boldLabel);
            
            selectedPrefab = (GameObject)EditorGUILayout.ObjectField(
                "Prefab", selectedPrefab, typeof(GameObject), false);
            
            EditorGUI.BeginDisabledGroup(selectedPrefab == null);
            
            if (GUILayout.Button("Seçili Prefab'a Override Ekle"))
            {
                AddOverrideToPrefab(selectedPrefab);
            }
            
            EditorGUI.EndDisabledGroup();
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
            
            GUILayout.Label("Mevcut Override'lar", EditorStyles.boldLabel);
            
            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
            ListExistingOverrides();
            EditorGUILayout.EndScrollView();
        }
        
        private void AddOverrideToAllScooterPrefabs()
        {
            // ScooterLibrary'den tüm scooter'ları al
            var library = Resources.Load<ScooterGame.Data.ScooterLibrary>("ScooterLibrary");
            
            if (library == null)
            {
                EditorUtility.DisplayDialog("Hata", "ScooterLibrary bulunamadı!", "Tamam");
                return;
            }
            
            int addedCount = 0;
            int skippedCount = 0;
            
            foreach (var scooterData in library.scooters)
            {
                if (scooterData == null || scooterData.scooterPrefab == null) continue;
                
                string prefabPath = AssetDatabase.GetAssetPath(scooterData.scooterPrefab);
                if (string.IsNullOrEmpty(prefabPath)) continue;
                
                // Prefab'ı aç
                using (var editingScope = new PrefabUtility.EditPrefabContentsScope(prefabPath))
                {
                    GameObject prefabRoot = editingScope.prefabContentsRoot;
                    
                    // ScooterRider component'ini bul
                    var scooterRider = prefabRoot.GetComponentInChildren<ScooterRider>(true);
                    if (scooterRider == null)
                    {
                        Debug.LogWarning($"[AccessoryOffsetSetup] {scooterData.scooterName}: ScooterRider bulunamadı!");
                        continue;
                    }
                    
                    // Override zaten var mı?
                    var existingOverride = scooterRider.GetComponent<AccessoryOffsetOverride>();
                    if (existingOverride != null)
                    {
                        skippedCount++;
                        continue;
                    }
                    
                    // Override ekle
                    var newOverride = scooterRider.gameObject.AddComponent<AccessoryOffsetOverride>();
                    newOverride.CreateDefaultSlotOverrides();
                    addedCount++;
                    
                    Debug.Log($"[AccessoryOffsetSetup] {scooterData.scooterName}: AccessoryOffsetOverride eklendi.");
                }
            }
            
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            
            EditorUtility.DisplayDialog(
                "Tamamlandı",
                $"{addedCount} prefab'a override eklendi.\n{skippedCount} prefab zaten override içeriyordu.",
                "Tamam");
        }
        
        private void AddOverrideToPrefab(GameObject prefab)
        {
            if (prefab == null) return;
            
            string prefabPath = AssetDatabase.GetAssetPath(prefab);
            if (string.IsNullOrEmpty(prefabPath))
            {
                EditorUtility.DisplayDialog("Hata", "Bu bir prefab değil!", "Tamam");
                return;
            }
            
            using (var editingScope = new PrefabUtility.EditPrefabContentsScope(prefabPath))
            {
                GameObject prefabRoot = editingScope.prefabContentsRoot;
                
                // ScooterRider veya CharacterAccessoryPoints bul
                var scooterRider = prefabRoot.GetComponentInChildren<ScooterRider>(true);
                var accessoryPoints = prefabRoot.GetComponentInChildren<CharacterAccessoryPoints>(true);
                
                GameObject targetObject = null;
                if (scooterRider != null)
                    targetObject = scooterRider.gameObject;
                else if (accessoryPoints != null)
                    targetObject = accessoryPoints.gameObject;
                else
                    targetObject = prefabRoot;
                
                // Override zaten var mı?
                var existingOverride = targetObject.GetComponent<AccessoryOffsetOverride>();
                if (existingOverride != null)
                {
                    EditorUtility.DisplayDialog("Bilgi", "Bu prefab zaten AccessoryOffsetOverride içeriyor.", "Tamam");
                    return;
                }
                
                var newOverride = targetObject.AddComponent<AccessoryOffsetOverride>();
                newOverride.CreateDefaultSlotOverrides();
            }
            
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Başarılı", "AccessoryOffsetOverride eklendi!", "Tamam");
        }
        
        private void ListExistingOverrides()
        {
            // Tüm AccessoryOffsetOverride component'lerini içeren prefab'ları bul
            string[] guids = AssetDatabase.FindAssets("t:Prefab");
            
            int foundCount = 0;
            
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                
                if (prefab == null) continue;
                
                var overrides = prefab.GetComponentsInChildren<AccessoryOffsetOverride>(true);
                if (overrides.Length == 0) continue;
                
                foundCount++;
                
                EditorGUILayout.BeginHorizontal();
                
                EditorGUILayout.ObjectField(prefab, typeof(GameObject), false);
                
                if (GUILayout.Button("Seç", GUILayout.Width(50)))
                {
                    Selection.activeObject = prefab;
                    EditorGUIUtility.PingObject(prefab);
                }
                
                EditorGUILayout.EndHorizontal();
                
                // Sadece ilk 20 tanesini göster performans için
                if (foundCount >= 20)
                {
                    EditorGUILayout.LabelField("... ve daha fazlası");
                    break;
                }
            }
            
            if (foundCount == 0)
            {
                EditorGUILayout.LabelField("Henüz override eklenmiş prefab yok.");
            }
        }
    }
}

using UnityEngine;
using UnityEditor;
using System.IO;

namespace ScooterGame.Editor
{
    /// <summary>
    /// ShopPrefab klasöründeki prefab'ların transform'larını düzeltir.
    /// Prefab'ların root transform'u sıfır pozisyon ve rotasyona sahip olmalı.
    /// </summary>
    public class ShopPrefabFixer : EditorWindow
    {
        private Vector2 scrollPos;
        private string prefabFolder = "Assets/Resources/ShopPrefab";
        
        [MenuItem("ScooterGame/Accessories/Prefab Transform Düzeltici")]
        public static void ShowWindow()
        {
            GetWindow<ShopPrefabFixer>("Prefab Düzeltici");
        }
        
        private void OnGUI()
        {
            GUILayout.Label("ShopPrefab Transform Düzeltici", EditorStyles.boldLabel);
            
            EditorGUILayout.HelpBox(
                "Bu araç ShopPrefab klasöründeki prefab'ların root transform'larını kontrol eder.\n\n" +
                "Aksesuar prefab'larının root transform'u:\n" +
                "• Position: (0, 0, 0)\n" +
                "• Rotation: (0, 0, 0)\n" +
                "olmalıdır. Aksi halde karaktere bağlandığında yanlış konumda görünür.",
                MessageType.Info);
            
            EditorGUILayout.Space();
            
            prefabFolder = EditorGUILayout.TextField("Prefab Klasörü", prefabFolder);
            
            EditorGUILayout.Space();
            
            if (GUILayout.Button("Prefab'ları Analiz Et", GUILayout.Height(30)))
            {
                AnalyzePrefabs();
            }
            
            EditorGUILayout.Space();
            
            GUI.backgroundColor = Color.yellow;
            if (GUILayout.Button("⚠️ TÜM PREFAB'LARI DÜZELT ⚠️", GUILayout.Height(40)))
            {
                if (EditorUtility.DisplayDialog(
                    "Emin misiniz?",
                    "Bu işlem tüm prefab'ların root transform'unu sıfırlayacak.\n\n" +
                    "Position ve Rotation (0,0,0) olacak.\n" +
                    "Scale korunacak.\n\n" +
                    "Devam etmek istiyor musunuz?",
                    "Evet, Düzelt",
                    "İptal"))
                {
                    FixAllPrefabs();
                }
            }
            GUI.backgroundColor = Color.white;
            
            EditorGUILayout.Space();
            
            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
            DrawPrefabList();
            EditorGUILayout.EndScrollView();
        }
        
        private void AnalyzePrefabs()
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { prefabFolder });
            
            Debug.Log($"=== PREFAB ANALİZİ ({guids.Length} prefab) ===");
            
            int problemCount = 0;
            
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                
                if (prefab == null) continue;
                
                Transform t = prefab.transform;
                bool hasPositionProblem = t.localPosition != Vector3.zero;
                bool hasRotationProblem = t.localRotation != Quaternion.identity;
                
                if (hasPositionProblem || hasRotationProblem)
                {
                    problemCount++;
                    Debug.LogWarning($"[SORUN] {prefab.name}:\n" +
                        $"  Position: {t.localPosition} (olması gereken: 0,0,0)\n" +
                        $"  Rotation: {t.localEulerAngles} (olması gereken: 0,0,0)\n" +
                        $"  Scale: {t.localScale}");
                }
                else
                {
                    Debug.Log($"[OK] {prefab.name}: Transform doğru");
                }
            }
            
            Debug.Log($"=== SONUÇ: {problemCount} prefab'da sorun var ===");
        }
        
        private void FixAllPrefabs()
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { prefabFolder });
            
            int fixedCount = 0;
            
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                
                // Prefab'ı düzenlemek için aç
                using (var editScope = new PrefabUtility.EditPrefabContentsScope(path))
                {
                    GameObject prefabRoot = editScope.prefabContentsRoot;
                    Transform t = prefabRoot.transform;
                    
                    bool hasPositionProblem = t.localPosition != Vector3.zero;
                    bool hasRotationProblem = t.localRotation != Quaternion.identity;
                    
                    if (hasPositionProblem || hasRotationProblem)
                    {
                        Vector3 oldPos = t.localPosition;
                        Vector3 oldRot = t.localEulerAngles;
                        
                        t.localPosition = Vector3.zero;
                        t.localRotation = Quaternion.identity;
                        
                        fixedCount++;
                        Debug.Log($"[DÜZELTİLDİ] {prefabRoot.name}:\n" +
                            $"  Position: {oldPos} -> (0,0,0)\n" +
                            $"  Rotation: {oldRot} -> (0,0,0)");
                    }
                }
            }
            
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            
            EditorUtility.DisplayDialog(
                "Tamamlandı",
                $"{fixedCount} prefab düzeltildi.",
                "Tamam");
        }
        
        private void DrawPrefabList()
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { prefabFolder });
            
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                
                if (prefab == null) continue;
                
                Transform t = prefab.transform;
                bool hasPositionProblem = t.localPosition.magnitude > 0.001f;
                bool hasRotationProblem = Quaternion.Angle(t.localRotation, Quaternion.identity) > 0.1f;
                
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                
                // Status icon
                if (hasPositionProblem || hasRotationProblem)
                {
                    GUI.backgroundColor = Color.red;
                    GUILayout.Label("⚠️", GUILayout.Width(25));
                }
                else
                {
                    GUI.backgroundColor = Color.green;
                    GUILayout.Label("✓", GUILayout.Width(25));
                }
                GUI.backgroundColor = Color.white;
                
                // Prefab name
                EditorGUILayout.ObjectField(prefab, typeof(GameObject), false, GUILayout.Width(150));
                
                // Position
                EditorGUILayout.LabelField($"Pos: {t.localPosition:F2}", GUILayout.Width(180));
                
                // Fix button for individual prefab
                if (hasPositionProblem || hasRotationProblem)
                {
                    if (GUILayout.Button("Düzelt", GUILayout.Width(60)))
                    {
                        FixSinglePrefab(path);
                    }
                }
                
                EditorGUILayout.EndHorizontal();
            }
        }
        
        private void FixSinglePrefab(string path)
        {
            using (var editScope = new PrefabUtility.EditPrefabContentsScope(path))
            {
                GameObject prefabRoot = editScope.prefabContentsRoot;
                prefabRoot.transform.localPosition = Vector3.zero;
                prefabRoot.transform.localRotation = Quaternion.identity;
                
                Debug.Log($"[DÜZELTİLDİ] {prefabRoot.name}");
            }
            
            AssetDatabase.SaveAssets();
        }
    }
}

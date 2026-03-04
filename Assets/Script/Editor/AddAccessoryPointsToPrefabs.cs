using UnityEditor;
using UnityEngine;
using ScooterGame.Shop;

/// <summary>
/// Scooter prefab'larına CharacterAccessoryPoints component'ini ekleyen editor scripti
/// </summary>
public class AddAccessoryPointsToPrefabs : Editor
{
    [MenuItem("ScooterGame/Accessories/Add CharacterAccessoryPoints to All Scooter Prefabs")]
    public static void AddToAllPrefabs()
    {
        string[] prefabPaths = new string[]
        {
            "Assets/Resources/Net/SuperMotors_2_.prefab",
            "Assets/Resources/Net/SuperMotors_8_.prefab",
            "Assets/Resources/Net/SuperMotors_9_.prefab"
        };
        
        int addedCount = 0;
        
        foreach (string path in prefabPaths)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogWarning($"Prefab bulunamadı: {path}");
                continue;
            }
            
            // Prefab'ı düzenlemek için aç
            string prefabPath = AssetDatabase.GetAssetPath(prefab);
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
            
            bool modified = false;
            
            // ScooterSurucu veya benzeri rider objesini bul
            Transform riderTransform = FindRiderTransform(prefabRoot.transform);
            
            if (riderTransform != null)
            {
                // CharacterAccessoryPoints zaten var mı kontrol et
                if (riderTransform.GetComponent<CharacterAccessoryPoints>() == null)
                {
                    CharacterAccessoryPoints accessoryPoints = riderTransform.gameObject.AddComponent<CharacterAccessoryPoints>();
                    modified = true;
                    Debug.Log($"[AddAccessoryPoints] CharacterAccessoryPoints eklendi: {path} -> {riderTransform.name}");
                }
                else
                {
                    Debug.Log($"[AddAccessoryPoints] Zaten mevcut: {path} -> {riderTransform.name}");
                }
            }
            else
            {
                Debug.LogWarning($"[AddAccessoryPoints] Rider objesi bulunamadı: {path}");
            }
            
            // Değişiklik yapıldıysa kaydet
            if (modified)
            {
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
                addedCount++;
            }
            
            // Prefab içeriğini kapat
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
        
        AssetDatabase.Refresh();
        Debug.Log($"[AddAccessoryPoints] Tamamlandı! {addedCount} prefab'a eklendi.");
    }
    
    private static Transform FindRiderTransform(Transform root)
    {
        // Önce "ScooterSurucu" veya "Surucu" veya "Rider" ara
        string[] riderNames = { "ScooterSurucu", "Surucu", "Rider", "Driver", "Character" };
        
        foreach (string name in riderNames)
        {
            Transform found = FindChildRecursive(root, name);
            if (found != null)
                return found;
        }
        
        // Animator component'i olan çocuk obje ara (genellikle rider'da animator olur)
        foreach (Transform child in root)
        {
            Animator animator = child.GetComponentInChildren<Animator>();
            if (animator != null && animator.transform != root)
            {
                // Animator'ın olduğu objede veya parent'ında skeletal mesh varsa rider'dır
                SkinnedMeshRenderer smr = animator.GetComponentInChildren<SkinnedMeshRenderer>();
                if (smr != null)
                {
                    return animator.transform;
                }
            }
        }
        
        return null;
    }
    
    private static Transform FindChildRecursive(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name.Contains(name) || child.name.Equals(name, System.StringComparison.OrdinalIgnoreCase))
                return child;
            
            Transform found = FindChildRecursive(child, name);
            if (found != null)
                return found;
        }
        return null;
    }
    
    [MenuItem("ScooterGame/Accessories/List Scooter Prefab Contents")]
    public static void ListPrefabContents()
    {
        string path = "Assets/Resources/Net/SuperMotors_2_.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        
        if (prefab == null)
        {
            Debug.LogError($"Prefab bulunamadı: {path}");
            return;
        }
        
        Debug.Log($"=== {prefab.name} PREFAB YAPISI ===");
        PrintHierarchy(prefab.transform, 0);
    }
    
    private static void PrintHierarchy(Transform t, int depth)
    {
        string indent = new string(' ', depth * 2);
        string components = "";
        
        var comps = t.GetComponents<Component>();
        foreach (var c in comps)
        {
            if (c != null && !(c is Transform))
            {
                components += c.GetType().Name + ", ";
            }
        }
        
        if (!string.IsNullOrEmpty(components))
            components = $" [{components.TrimEnd(',', ' ')}]";
        
        Debug.Log($"{indent}{t.name}{components}");
        
        // Sadece ilk 3 seviye
        if (depth < 3)
        {
            foreach (Transform child in t)
            {
                PrintHierarchy(child, depth + 1);
            }
        }
        else if (t.childCount > 0)
        {
            Debug.Log($"{indent}  ... ({t.childCount} children)");
        }
    }
}

using UnityEngine;
using UnityEditor;
using ScooterGame.Data;

/// <summary>
/// Tüm ScooterData asset'larının base stat'larını güncelleyen editor aracı.
/// Düşük başlangıç hızı sorununu toplu düzeltir.
/// </summary>
public class ScooterBalanceFixer : Editor
{
    [MenuItem("Tools/ScooterGame/Fix Scooter Base Stats (Speed Balance)")]
    public static void FixScooterBaseStats()
    {
        string[] guids = AssetDatabase.FindAssets("t:ScooterData");
        
        if (guids.Length == 0)
        {
            EditorUtility.DisplayDialog("Hata", "Hiç ScooterData asset'ı bulunamadı!", "Tamam");
            return;
        }
        
        int updated = 0;
        
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ScooterData data = AssetDatabase.LoadAssetAtPath<ScooterData>(path);
            
            if (data == null) continue;
            
            bool changed = false;
            
            // Base Speed: 10 → 18 (engel araçlara yetişebilsin)
            if (data.baseSpeed < 18f)
            {
                data.baseSpeed = 18f;
                changed = true;
            }
            
            // Base Acceleration: 5 → 8 (daha hızlı ivmelenme)
            if (data.baseAcceleration < 8f)
            {
                data.baseAcceleration = 8f;
                changed = true;
            }
            
            // Base Handling: 5 → 6 (biraz daha iyi manevra)
            if (data.baseHandling < 6f)
            {
                data.baseHandling = 6f;
                changed = true;
            }
            
            // Speed per level: 2 → 1.5 (toplam max hız yaklaşık aynı kalır)
            if (data.speedPerLevel > 1.5f)
            {
                data.speedPerLevel = 1.5f;
                changed = true;
            }
            
            if (changed)
            {
                EditorUtility.SetDirty(data);
                updated++;
                
                float maxSpeed = data.baseSpeed + (data.maxLevel * data.speedPerLevel);
                Debug.Log($"[ScooterBalanceFixer] {data.scooterName}: " +
                          $"Speed={data.baseSpeed}(+{data.speedPerLevel}/lvl, max={maxSpeed:F0}), " +
                          $"Accel={data.baseAcceleration}, Handling={data.baseHandling}");
            }
        }
        
        AssetDatabase.SaveAssets();
        
        EditorUtility.DisplayDialog(
            "Scooter Denge Düzeltmesi",
            $"Tamamlandı!\n\n{updated}/{guids.Length} ScooterData güncellendi.\n\n" +
            $"Yeni değerler:\n" +
            $"• Base Speed: 18 (eski: 10)\n" +
            $"• Base Accel: 8 (eski: 5)\n" +
            $"• Base Handling: 6 (eski: 5)\n" +
            $"• Speed/Level: 1.5 (eski: 2)\n" +
            $"• Max Speed (lvl 5): ~25.5 (eski: 20)",
            "Tamam"
        );
    }
}

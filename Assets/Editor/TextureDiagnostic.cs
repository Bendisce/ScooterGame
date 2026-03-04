using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Sprite sheet texture boyutlarını ve grid uyumunu kontrol eder.
/// Tools → ScooterGame → Diagnose Sprite Sheets
/// </summary>
public class TextureDiagnostic
{
    [MenuItem("Tools/ScooterGame/Diagnose Sprite Sheets")]
    public static void DiagnoseAll()
    {
        string spriteFolder = "Assets/Resources/sprite";
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { spriteFolder });
        
        // Also load MemeData and check grid fit
        var memes = Resources.LoadAll<ScooterGame.Memes.MemeData>("Memes");
        Debug.Log($"\n=== MEME GRID CHECK === ({memes.Length} memes)");
        
        foreach (var meme in memes)
        {
            if (meme.spriteSheet == null) continue;
            
            var sheet = meme.spriteSheet;
            int cols = meme.sheetColumns;
            int rows = meme.sheetRows;
            
            bool colsOk = cols > 0 && sheet.width % cols == 0;
            bool rowsOk = rows > 0 && sheet.height % rows == 0;
            
            int fw = colsOk ? sheet.width / cols : -1;
            int fh = rowsOk ? sheet.height / rows : -1;
            
            string gridStatus = (colsOk && rowsOk && cols * rows > 1) ? "OK" : "BAD";
            
            Debug.Log($"[{gridStatus}] {meme.memeName}: sheet={sheet.width}×{sheet.height}, grid={cols}×{rows}, frame={fw}×{fh}");
        }
        
        Debug.Log($"\n=== DONE ===");
    }
}

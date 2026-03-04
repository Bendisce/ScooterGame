using UnityEditor;
using UnityEngine;
using ScooterGame.Memes;

/// <summary>
/// Tüm MemeData asset'lerinin popup ayarlarını tek seferde normalize eder.
/// Telefonda aynı boyut, aynı görünüm — ne çok büyük, ne çok küçük.
/// </summary>
public static class MemePopupNormalizer
{
    // ═══ Sabit Popup Ayarları (Mobil Uyumlu) ═══
    private const float UNIFORM_MIN_SCALE = 0.95f;
    private const float UNIFORM_MAX_SCALE = 1.05f;
    private const float UNIFORM_DISPLAY_DURATION = 0f; // 0 = ses uzunluğu kadar
    private const int UNIFORM_WEIGHT = 5;

    [MenuItem("Tools/ScooterGame/Tüm Meme Popup Ayarlarını Normalize Et")]
    public static void NormalizeAllMemePopupSettings()
    {
        string[] guids = AssetDatabase.FindAssets("t:MemeData", new[] { "Assets/Resources/Memes" });

        if (guids.Length == 0)
        {
            Debug.LogWarning("[MemePopupNormalizer] Assets/Resources/Memes içinde MemeData bulunamadı!");
            return;
        }

        int count = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            MemeData meme = AssetDatabase.LoadAssetAtPath<MemeData>(path);

            if (meme == null) continue;

            Undo.RecordObject(meme, "Normalize Meme Popup Settings");

            meme.minScale = UNIFORM_MIN_SCALE;
            meme.maxScale = UNIFORM_MAX_SCALE;
            meme.displayDuration = UNIFORM_DISPLAY_DURATION;
            meme.weight = UNIFORM_WEIGHT;

            EditorUtility.SetDirty(meme);
            count++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[MemePopupNormalizer] {count} meme asset'inin popup ayarları normalize edildi! " +
                  $"(minScale={UNIFORM_MIN_SCALE}, maxScale={UNIFORM_MAX_SCALE})");
    }
}

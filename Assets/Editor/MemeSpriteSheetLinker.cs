using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using ScooterGame.Memes;

/// <summary>
/// Resources/sprite/ klasöründeki sprite sheet PNG'lerini MemeData asset'lerine otomatik bağlar.
/// Grid boyutlarını (satır/sütun) akıllı tahminle belirler.
/// 
/// Kullanım:  Tools → ScooterGame → Link Sprite Sheets to Memes
/// </summary>
public class MemeSpriteSheetLinker : EditorWindow
{
    private Vector2 _scrollPos;
    private List<LinkEntry> _entries = new List<LinkEntry>();
    private bool _scanned;
    private int _defaultFps = 10;
    
    // ──────────────────────────────────────────────
    //  Veri Yapıları
    // ──────────────────────────────────────────────
    
    private class LinkEntry
    {
        public Texture2D texture;
        public string texturePath;   // Assets/... path
        public string textureName;   // Clean name (without ezgif suffix)
        public MemeData matchedMeme; // Auto-matched MemeData
        public int columns;
        public int rows;
        public int totalFrames;
        public float frameRate;
        public bool linked;          // Already linked?
        public float matchScore;     // Fuzzy match score
    }
    
    // ──────────────────────────────────────────────
    //  Menü
    // ──────────────────────────────────────────────
    
    [MenuItem("Tools/ScooterGame/Link Sprite Sheets to Memes")]
    public static void ShowWindow()
    {
        var win = GetWindow<MemeSpriteSheetLinker>("Sprite Sheet Linker");
        win.minSize = new Vector2(700, 500);
        win.Scan();
    }
    
    // ──────────────────────────────────────────────
    //  Tarama
    // ──────────────────────────────────────────────
    
    private void Scan()
    {
        _entries.Clear();
        
        // Tüm sprite sheet texture'larını bul
        string spriteFolder = "Assets/Resources/sprite";
        if (!AssetDatabase.IsValidFolder(spriteFolder))
        {
            Debug.LogWarning("[MemeSpriteSheetLinker] Assets/Resources/sprite klasörü bulunamadı!");
            return;
        }
        
        string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { spriteFolder });
        
        // Tüm MemeData'ları yükle
        MemeData[] allMemes = Resources.LoadAll<MemeData>("Memes");
        
        foreach (string guid in texGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null) continue;
            
            string cleanName = CleanSpriteSheetName(Path.GetFileNameWithoutExtension(path));
            
            var entry = new LinkEntry
            {
                texture = tex,
                texturePath = path,
                textureName = cleanName,
                frameRate = _defaultFps
            };
            
            // En iyi MemeData eşleşmesini bul
            FindBestMemeMatch(entry, allMemes);
            
            // Grid boyutlarını tahmin et (eşleşen meme'in audio süresiyle)
            DetectGrid(entry);
            
            // Zaten bağlı mı kontrol et
            if (entry.matchedMeme != null)
            {
                entry.linked = entry.matchedMeme.spriteSheet == tex;
            }
            
            _entries.Add(entry);
        }
        
        // Eşleşme skoruna göre sırala (en iyi eşleşme üstte)
        _entries.Sort((a, b) => b.matchScore.CompareTo(a.matchScore));
        _scanned = true;
    }
    
    // ──────────────────────────────────────────────
    //  Grid Tahmin (Çoklu sütun denemesi)
    // ──────────────────────────────────────────────
    
    private void DetectGrid(LinkEntry entry)
    {
        Texture2D tex = entry.texture;
        int w = tex.width;
        int h = tex.height;
        
        // Audio süresinden beklenen frame sayısı
        float audioDuration = 2f;
        if (entry.matchedMeme != null && entry.matchedMeme.audioClip != null)
            audioDuration = entry.matchedMeme.audioClip.length;
        int expectedFrames = Mathf.RoundToInt(audioDuration * entry.frameRate);
        
        float[] standardAspects = { 1.778f, 1.333f, 1.0f, 0.75f, 0.5625f };
        bool canRead = tex.isReadable;
        
        float globalBestScore = float.MinValue;
        int bestCols = 5;
        int bestRows = 1;
        
        // Birden fazla sütun sayısı dene (1-15)
        for (int c = 1; c <= 15; c++)
        {
            if (w % c != 0) continue;
            
            int frameW = w / c;
            if (frameW < 50 || frameW > 1200) continue;
            
            List<int> rowCandidates = GetDivisorsInRange(h, 1, h);
            
            foreach (int r in rowCandidates)
            {
                int fh = h / r;
                if (fh < 50 || fh > 1200) continue;
                
                float aspect = (float)frameW / fh;
                if (aspect < 0.3f || aspect > 3.0f) continue;
                
                int totalFrames = c * r;
                if (totalFrames < 2) continue;
                
                // (1) Piksel sınır doğrulaması
                float pixelScore = 0f;
                if (canRead)
                {
                    pixelScore = CalculatePixelBoundaryScore(tex, w, h, frameW, fh, c, r);
                }
                
                // (2) Aspect ratio
                float minAspectDist = float.MaxValue;
                foreach (float sa in standardAspects)
                {
                    float d = Mathf.Abs(aspect - sa);
                    if (d < minAspectDist) minAspectDist = d;
                }
                float aspectScore = -minAspectDist * 20f;
                
                // (3) Frame sayısı yakınlığı
                float dist = Mathf.Abs(totalFrames - expectedFrames);
                float frameScore = -dist * 0.5f;
                
                // (4) Minimum frame sayısı
                if (totalFrames < 5) frameScore -= 15f;
                
                // (5) ezgif default bonus
                float colBonus = (c == 5) ? 3f : 0f;
                
                // (6) Kare/video frame bonus
                float shapeBonus = 0f;
                if (aspect >= 0.7f && aspect <= 1.5f) shapeBonus = 2f;
                else if (aspect >= 1.5f && aspect <= 1.85f) shapeBonus = 1.5f;
                
                float score = pixelScore * 5f + aspectScore + frameScore + colBonus + shapeBonus;
                
                if (score > globalBestScore)
                {
                    globalBestScore = score;
                    bestCols = c;
                    bestRows = r;
                }
            }
        }
        
        entry.columns = Mathf.Max(1, bestCols);
        entry.rows = Mathf.Max(1, bestRows);
        entry.totalFrames = entry.columns * entry.rows;
    }
    
    private float CalculatePixelBoundaryScore(
        Texture2D tex, int w, int h, int frameW, int frameH, int cols, int rows)
    {
        const int SAMPLES = 8;
        float boundaryDiff = 0f;
        float internalDiff = 0f;
        int boundarySamples = 0;
        int internalSamples = 0;
        
        // Satır sınırları
        for (int b = 1; b < Mathf.Min(rows, 5); b++)
        {
            int by = b * frameH;
            if (by >= h) break;
            for (int s = 0; s < SAMPLES; s++)
            {
                int x = (int)((s + 0.5f) / SAMPLES * w);
                x = Mathf.Clamp(x, 0, w - 1);
                Color below = tex.GetPixel(x, Mathf.Clamp(by - 1, 0, h - 1));
                Color above = tex.GetPixel(x, Mathf.Clamp(by, 0, h - 1));
                boundaryDiff += ColorDist(below, above);
                boundarySamples++;
            }
        }
        
        // Sütun sınırları
        for (int b = 1; b < Mathf.Min(cols, 5); b++)
        {
            int bx = b * frameW;
            if (bx >= w) break;
            for (int s = 0; s < SAMPLES; s++)
            {
                int y = (int)((s + 0.5f) / SAMPLES * h);
                y = Mathf.Clamp(y, 0, h - 1);
                Color left = tex.GetPixel(Mathf.Clamp(bx - 1, 0, w - 1), y);
                Color right = tex.GetPixel(Mathf.Clamp(bx, 0, w - 1), y);
                boundaryDiff += ColorDist(left, right);
                boundarySamples++;
            }
        }
        
        // İç referans
        int midY = frameH / 2;
        if (midY > 0 && midY < h)
        {
            for (int s = 0; s < SAMPLES; s++)
            {
                int x = (int)((s + 0.5f) / SAMPLES * w);
                x = Mathf.Clamp(x, 0, w - 1);
                Color below = tex.GetPixel(x, Mathf.Clamp(midY - 1, 0, h - 1));
                Color above = tex.GetPixel(x, Mathf.Clamp(midY, 0, h - 1));
                internalDiff += ColorDist(below, above);
                internalSamples++;
            }
        }
        
        float avgBoundary = boundarySamples > 0 ? boundaryDiff / boundarySamples : 0f;
        float avgInternal = internalSamples > 0 ? internalDiff / internalSamples : 0.001f;
        float raw = avgInternal > 0.001f ? avgBoundary / avgInternal : avgBoundary * 5f;
        return Mathf.Min(raw, 3.0f);
    }
    
    private float ColorDist(Color a, Color b)
    {
        float dr = a.r - b.r;
        float dg = a.g - b.g;
        float db = a.b - b.b;
        return Mathf.Sqrt(dr * dr + dg * dg + db * db);
    }
    
    private List<int> GetDivisorsInRange(int n, int min, int max)
    {
        var divisors = new List<int>();
        for (int d = 1; d * d <= n; d++)
        {
            if (n % d != 0) continue;
            if (d >= min && d <= max) divisors.Add(d);
            int pair = n / d;
            if (pair != d && pair >= min && pair <= max) divisors.Add(pair);
        }
        return divisors;
    }
    
    // ──────────────────────────────────────────────
    //  Fuzzy Eşleştirme
    // ──────────────────────────────────────────────
    
    private void FindBestMemeMatch(LinkEntry entry, MemeData[] memes)
    {
        float bestScore = 0f;
        MemeData bestMeme = null;
        
        string spriteLower = entry.textureName.ToLower().Replace(" ", "").Replace("-", "").Replace("_", "");
        
        foreach (MemeData meme in memes)
        {
            // Meme adı ve audio clip adı ile karşılaştır
            float nameScore = FuzzyScore(spriteLower, meme.memeName);
            
            if (meme.audioClip != null)
            {
                float audioScore = FuzzyScore(spriteLower, meme.audioClip.name);
                nameScore = Mathf.Max(nameScore, audioScore);
            }
            
            if (nameScore > bestScore)
            {
                bestScore = nameScore;
                bestMeme = meme;
            }
        }
        
        // Minimum eşik: %25 eşleşme
        if (bestScore >= 0.25f)
        {
            entry.matchedMeme = bestMeme;
            entry.matchScore = bestScore;
        }
    }
    
    /// <summary>
    /// İki string arasında basit fuzzy eşleşme skoru (0-1).
    /// Ortak alt-dizi uzunluğu / uzun string uzunluğu.
    /// </summary>
    private float FuzzyScore(string a, string b)
    {
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return 0f;
        
        string bLower = b.ToLower().Replace(" ", "").Replace("-", "").Replace("_", "");
        
        // Ortak karakter sayısı (sıralı eşleşme)
        int matches = 0;
        int bIdx = 0;
        for (int i = 0; i < a.Length && bIdx < bLower.Length; i++)
        {
            if (a[i] == bLower[bIdx])
            {
                matches++;
                bIdx++;
            }
        }
        
        int maxLen = Mathf.Max(a.Length, bLower.Length);
        return maxLen > 0 ? (float)matches / maxLen : 0f;
    }
    
    // ──────────────────────────────────────────────
    //  İsim Temizleme
    // ──────────────────────────────────────────────
    
    private string CleanSpriteSheetName(string name)
    {
        // ezgif.com-gif-to-sprite-converter son ekini kaldır
        int idx = name.IndexOf("ezgif", System.StringComparison.OrdinalIgnoreCase);
        if (idx > 0) name = name.Substring(0, idx).TrimEnd('-', '_', ' ');
        
        // online-video-cutter.com ekini kaldır
        idx = name.IndexOf("online-video-cutter", System.StringComparison.OrdinalIgnoreCase);
        if (idx > 0) name = name.Substring(0, idx).TrimEnd('-', '_', ' ', '(');
        
        return name.Trim();
    }
    
    // ──────────────────────────────────────────────
    //  UI
    // ──────────────────────────────────────────────
    
    private void OnGUI()
    {
        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("Sprite Sheet → MemeData Bağlayıcı", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Resources/sprite/ klasöründeki sprite sheet PNG'lerini MemeData asset'lerine otomatik bağlar.\n" +
            "Grid boyutlarını kontrol edip 'Tümünü Bağla' butonuna basın.",
            MessageType.Info);
        
        EditorGUILayout.Space(5);
        
        EditorGUILayout.BeginHorizontal();
        _defaultFps = EditorGUILayout.IntField("Varsayılan FPS", _defaultFps);
        
        if (GUILayout.Button("Yeniden Tara", GUILayout.Width(120)))
            Scan();
        
        GUI.backgroundColor = new Color(0.3f, 0.9f, 0.3f);
        if (GUILayout.Button("✓ Tümünü Bağla", GUILayout.Width(130)))
            LinkAll();
        GUI.backgroundColor = Color.white;
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space(10);
        
        if (!_scanned || _entries.Count == 0)
        {
            EditorGUILayout.HelpBox("Taranacak sprite sheet bulunamadı.", MessageType.Warning);
            return;
        }
        
        // Başlık
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        EditorGUILayout.LabelField("Sprite Sheet", EditorStyles.miniLabel, GUILayout.Width(200));
        EditorGUILayout.LabelField("Eşleşen Meme", EditorStyles.miniLabel, GUILayout.Width(180));
        EditorGUILayout.LabelField("Sütun", EditorStyles.miniLabel, GUILayout.Width(50));
        EditorGUILayout.LabelField("Satır", EditorStyles.miniLabel, GUILayout.Width(50));
        EditorGUILayout.LabelField("Frame", EditorStyles.miniLabel, GUILayout.Width(50));
        EditorGUILayout.LabelField("FPS", EditorStyles.miniLabel, GUILayout.Width(50));
        EditorGUILayout.LabelField("Durum", EditorStyles.miniLabel, GUILayout.Width(80));
        EditorGUILayout.EndHorizontal();
        
        _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);
        
        foreach (var entry in _entries)
        {
            EditorGUILayout.BeginHorizontal();
            
            // Sprite sheet adı
            string shortName = entry.textureName.Length > 28 
                ? entry.textureName.Substring(0, 28) + "…" 
                : entry.textureName;
            EditorGUILayout.LabelField(shortName, GUILayout.Width(200));
            
            // Eşleşen meme
            entry.matchedMeme = (MemeData)EditorGUILayout.ObjectField(
                entry.matchedMeme, typeof(MemeData), false, GUILayout.Width(180));
            
            // Grid ayarları
            entry.columns = EditorGUILayout.IntField(entry.columns, GUILayout.Width(50));
            entry.rows = EditorGUILayout.IntField(entry.rows, GUILayout.Width(50));
            entry.totalFrames = EditorGUILayout.IntField(entry.totalFrames, GUILayout.Width(50));
            entry.frameRate = EditorGUILayout.FloatField(entry.frameRate, GUILayout.Width(50));
            
            // Durum
            if (entry.linked)
            {
                GUI.contentColor = Color.green;
                EditorGUILayout.LabelField("✓ Bağlı", GUILayout.Width(80));
                GUI.contentColor = Color.white;
            }
            else if (entry.matchedMeme != null)
            {
                GUI.contentColor = new Color(1f, 0.8f, 0.2f);
                EditorGUILayout.LabelField($"~{entry.matchScore:P0}", GUILayout.Width(80));
                GUI.contentColor = Color.white;
            }
            else
            {
                GUI.contentColor = Color.red;
                EditorGUILayout.LabelField("✗ Eşleşme yok", GUILayout.Width(80));
                GUI.contentColor = Color.white;
            }
            
            EditorGUILayout.EndHorizontal();
        }
        
        EditorGUILayout.EndScrollView();
        
        // İstatistik
        EditorGUILayout.Space(5);
        int linked = _entries.Count(e => e.linked);
        int matched = _entries.Count(e => e.matchedMeme != null);
        EditorGUILayout.LabelField(
            $"Toplam: {_entries.Count} | Eşleşen: {matched} | Bağlı: {linked}",
            EditorStyles.centeredGreyMiniLabel);
    }
    
    // ──────────────────────────────────────────────
    //  Bağlama
    // ──────────────────────────────────────────────
    
    private void LinkAll()
    {
        int linked = 0;
        int skipped = 0;
        
        foreach (var entry in _entries)
        {
            if (entry.matchedMeme == null)
            {
                skipped++;
                continue;
            }
            
            // Texture import ayarını güncelle (Multiple sprite mode)
            EnsureTextureImportSettings(entry.texturePath);
            
            // MemeData'ya ata
            Undo.RecordObject(entry.matchedMeme, "Link Sprite Sheet");
            entry.matchedMeme.spriteSheet = entry.texture;
            entry.matchedMeme.sheetColumns = Mathf.Max(1, entry.columns);
            entry.matchedMeme.sheetRows = Mathf.Max(1, entry.rows);
            entry.matchedMeme.totalFrames = Mathf.Max(1, entry.totalFrames);
            entry.matchedMeme.frameRate = Mathf.Max(1f, entry.frameRate);
            entry.matchedMeme.loopAnimation = true;
            
            // displayDuration = 0 → ses uzunluğu kullanılsın
            if (entry.matchedMeme.displayDuration < 0.01f && entry.matchedMeme.audioClip != null)
            {
                entry.matchedMeme.displayDuration = 0f; // EffectiveDisplayDuration otomatik hesaplar
            }
            
            EditorUtility.SetDirty(entry.matchedMeme);
            entry.linked = true;
            linked++;
        }
        
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        
        EditorUtility.DisplayDialog(
            "Sprite Sheet Linker",
            $"Bağlama tamamlandı!\n\nBağlanan: {linked}\nAtlanan (eşleşme yok): {skipped}",
            "Tamam");
    }
    
    private void EnsureTextureImportSettings(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        
        bool changed = false;
        
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            changed = true;
        }
        
        // Sprite mode: Single for runtime slicing via Sprite.Create
        
        // isReadable: Sprite.Create() bazı platformlarda bunu gerektirir
        if (!importer.isReadable)
        {
            importer.isReadable = true;
            changed = true;
        }
        
        if (importer.mipmapEnabled)
        {
            importer.mipmapEnabled = false;
            changed = true;
        }
        
        // Max texture size — sprite sheets 4266px'e kadar çıkabiliyor
        if (importer.maxTextureSize < 8192)
        {
            importer.maxTextureSize = 8192;
            changed = true;
        }
        
        // Android/Standalone override varsa onu da düzelt
        foreach (string platform in new[] { "Android", "Standalone" })
        {
            var ps = importer.GetPlatformTextureSettings(platform);
            if (ps.overridden && ps.maxTextureSize < 8192)
            {
                ps.maxTextureSize = 8192;
                importer.SetPlatformTextureSettings(ps);
                changed = true;
            }
        }
        
        // sRGB
        if (!importer.sRGBTexture)
        {
            importer.sRGBTexture = true;
            changed = true;
        }
        
        if (changed)
        {
            importer.SaveAndReimport();
        }
    }
    
    // ──────────────────────────────────────────────
    //  Quick-Link (Tarama Olmadan)
    // ──────────────────────────────────────────────
    
    [MenuItem("Tools/ScooterGame/Auto-Link All Sprite Sheets (Quick)")]
    public static void QuickLinkAll()
    {
        var win = CreateInstance<MemeSpriteSheetLinker>();
        win._defaultFps = 10;
        win.Scan();
        
        if (win._entries.Count == 0)
        {
            Debug.LogWarning("[SpriteSheetLinker] Resources/sprite/ klasöründe texture bulunamadı.");
            DestroyImmediate(win);
            return;
        }
        
        win.LinkAll();
        DestroyImmediate(win);
    }
    
    /// <summary>Dialog olmadan sessiz bağlama (MCP uyumlu)</summary>
    [MenuItem("Tools/ScooterGame/Silent Link Sprite Sheets")]
    public static void SilentLinkAll()
    {
        var win = CreateInstance<MemeSpriteSheetLinker>();
        win._defaultFps = 10;
        win.Scan();
        
        if (win._entries.Count == 0)
        {
            Debug.LogWarning("[SpriteSheetLinker] Resources/sprite/ klasöründe texture bulunamadı.");
            DestroyImmediate(win);
            return;
        }
        
        win.SilentLink();
        DestroyImmediate(win);
    }
    
    private void SilentLink()
    {
        int linked = 0;
        int skipped = 0;
        
        foreach (var entry in _entries)
        {
            if (entry.matchedMeme == null)
            {
                skipped++;
                continue;
            }
            
            EnsureTextureImportSettings(entry.texturePath);
            
            Undo.RecordObject(entry.matchedMeme, "Link Sprite Sheet");
            entry.matchedMeme.spriteSheet = entry.texture;
            entry.matchedMeme.sheetColumns = Mathf.Max(1, entry.columns);
            entry.matchedMeme.sheetRows = Mathf.Max(1, entry.rows);
            entry.matchedMeme.totalFrames = Mathf.Max(1, entry.totalFrames);
            entry.matchedMeme.frameRate = Mathf.Max(1f, entry.frameRate);
            entry.matchedMeme.loopAnimation = true;
            
            if (entry.matchedMeme.displayDuration < 0.01f && entry.matchedMeme.audioClip != null)
                entry.matchedMeme.displayDuration = 0f;
            
            EditorUtility.SetDirty(entry.matchedMeme);
            entry.linked = true;
            linked++;
            
            Debug.Log($"[SilentLink] {entry.matchedMeme.memeName}: {entry.columns}×{entry.rows}={entry.totalFrames}f " +
                      $"(sheet: {entry.texture.width}×{entry.texture.height})");
        }
        
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        
        Debug.Log($"[SilentLink] Tamamlandı! Bağlanan: {linked}, Atlanan: {skipped}");
    }
}

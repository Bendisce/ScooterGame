using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using ScooterGame.Memes;

/// <summary>
/// Tüm MemeData asset'lerinin sprite sheet grid ayarlarını analiz eder,
/// sorunlu olanları tespit edip düzeltir.
/// "Yan yana giden resimler" sorununu otomatik çözer.
/// 
/// Kullanım: Tools → ScooterGame → Meme Sprite Sheet Doktor
/// </summary>
public class MemeSpriteSheetDoctor : EditorWindow
{
    private Vector2 _scrollPos;
    private List<DiagEntry> _entries = new List<DiagEntry>();
    private bool _scanned;
    
    private class DiagEntry
    {
        public MemeData meme;
        public Texture2D spriteSheet;
        public string sheetName;
        public int sheetWidth, sheetHeight;
        public int currentCols, currentRows, currentFrames;
        public int suggestedCols, suggestedRows, suggestedFrames;
        public float suggestedAspect;
        public float audioDuration;
        public bool hasIssue;
        public string issueDescription;
        public bool isFixed;
    }
    
    [MenuItem("Tools/ScooterGame/Meme Sprite Sheet Doktor")]
    public static void ShowWindow()
    {
        var win = GetWindow<MemeSpriteSheetDoctor>("Sprite Sheet Doktor");
        win.minSize = new Vector2(850, 500);
        win.RunDiagnostics();
    }
    
    /// <summary>
    /// Sessiz mod: tüm sorunları otomatik düzelt (MCP/script uyumlu)
    /// </summary>
    [MenuItem("Tools/ScooterGame/Auto-Fix Sprite Sheet Grids")]
    public static void AutoFixAll()
    {
        var win = CreateInstance<MemeSpriteSheetDoctor>();
        win.RunDiagnostics();
        
        int fixed_count = 0;
        foreach (var entry in win._entries)
        {
            if (entry.hasIssue && entry.spriteSheet != null)
            {
                win.ApplyFix(entry);
                fixed_count++;
            }
        }
        
        if (fixed_count > 0)
        {
            // Tüm MemeData cache'lerini sıfırla
            MemeData[] allMemes = Resources.LoadAll<MemeData>("Memes");
            foreach (var m in allMemes) m.ClearCache();
            MemeData.ClearGlobalCache();
            
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        
        Debug.Log($"[MemeSpriteSheetDoctor] Auto-fix tamamlandı! {fixed_count} meme düzeltildi.");
        DestroyImmediate(win);
    }
    
    private void RunDiagnostics()
    {
        _entries.Clear();
        
        MemeData[] allMemes = Resources.LoadAll<MemeData>("Memes");
        Texture2D[] allSprites = Resources.LoadAll<Texture2D>("sprite");
        
        foreach (MemeData meme in allMemes)
        {
            var entry = new DiagEntry { meme = meme };
            
            // Sprite sheet'i bul
            entry.spriteSheet = meme.spriteSheet;
            if (entry.spriteSheet == null)
            {
                // Auto-discovery ile bulmayı dene
                entry.spriteSheet = FindSpriteSheetForMeme(meme, allSprites);
            }
            
            if (entry.spriteSheet == null)
            {
                entry.issueDescription = "Sprite sheet bulunamadı";
                entry.hasIssue = false; // Sprite sheet'siz meme → metin modu, sorun değil
                _entries.Add(entry);
                continue;
            }
            
            entry.sheetName = entry.spriteSheet.name;
            entry.sheetWidth = entry.spriteSheet.width;
            entry.sheetHeight = entry.spriteSheet.height;
            entry.audioDuration = (meme.audioClip != null) ? meme.audioClip.length : 2f;
            
            // Mevcut grid
            entry.currentCols = Mathf.Max(1, meme.sheetColumns);
            entry.currentRows = Mathf.Max(1, meme.sheetRows);
            entry.currentFrames = entry.currentCols * entry.currentRows;
            
            // Önerilen grid (çoklu sütun denemesi)
            DetectBestGrid(entry);
            
            // Sorun tespiti
            AnalyzeIssues(entry);
            
            _entries.Add(entry);
        }
        
        // Sorunlular üste
        _entries.Sort((a, b) => {
            if (a.hasIssue != b.hasIssue) return b.hasIssue.CompareTo(a.hasIssue);
            return string.Compare(a.meme.memeName, b.meme.memeName);
        });
        
        _scanned = true;
    }
    
    private void DetectBestGrid(DiagEntry entry)
    {
        Texture2D tex = entry.spriteSheet;
        int w = tex.width;
        int h = tex.height;
        float fps = Mathf.Max(1f, entry.meme.frameRate);
        int expectedFrames = Mathf.RoundToInt(entry.audioDuration * fps);
        bool canRead = tex.isReadable;
        
        float[] standardAspects = { 1.778f, 1.333f, 1.0f, 0.75f, 0.5625f };
        
        float globalBestScore = float.MinValue;
        int bestCols = 5;
        int bestRows = 1;
        
        for (int c = 1; c <= 15; c++)
        {
            if (w % c != 0) continue;
            int frameW = w / c;
            if (frameW < 50 || frameW > 1200) continue;
            
            // Satır bölenleri
            for (int d = 1; (long)d * d <= h; d++)
            {
                if (h % d != 0) continue;
                
                int[] rowOptions = (d == h / d) ? new[] { d } : new[] { d, h / d };
                
                foreach (int r in rowOptions)
                {
                    int fh = h / r;
                    if (fh < 50 || fh > 1200) continue;
                    
                    float aspect = (float)frameW / fh;
                    if (aspect < 0.3f || aspect > 3.0f) continue;
                    
                    int totalFrames = c * r;
                    if (totalFrames < 2) continue;
                    
                    // Pixel boundary analizi
                    float pixelScore = 0f;
                    if (canRead)
                    {
                        pixelScore = CalcPixelScore(tex, w, h, frameW, fh, c, r);
                    }
                    
                    // Aspect ratio skoru
                    float minAspectDist = float.MaxValue;
                    foreach (float sa in standardAspects)
                    {
                        float dd = Mathf.Abs(aspect - sa);
                        if (dd < minAspectDist) minAspectDist = dd;
                    }
                    float aspectScore = -minAspectDist * 20f;
                    
                    // Frame sayısı yakınlığı
                    float frameDist = Mathf.Abs(totalFrames - expectedFrames);
                    float frameScore = -frameDist * 0.5f;
                    if (totalFrames < 5) frameScore -= 15f;
                    
                    // ezgif bonus
                    float colBonus = (c == 5) ? 3f : 0f;
                    
                    // Kare frame bonus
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
        }
        
        entry.suggestedCols = Mathf.Max(1, bestCols);
        entry.suggestedRows = Mathf.Max(1, bestRows);
        entry.suggestedFrames = entry.suggestedCols * entry.suggestedRows;
        entry.suggestedAspect = (float)(w / entry.suggestedCols) / (h / entry.suggestedRows);
    }
    
    private float CalcPixelScore(Texture2D tex, int w, int h, int fw, int fh, int cols, int rows)
    {
        const int S = 6;
        float boundary = 0f, intern = 0f;
        int bSamp = 0, iSamp = 0;
        
        for (int b = 1; b < Mathf.Min(rows, 4); b++)
        {
            int by = b * fh;
            if (by >= h) break;
            for (int s = 0; s < S; s++)
            {
                int x = Mathf.Clamp((int)((s + 0.5f) / S * w), 0, w - 1);
                boundary += ColorDist(tex.GetPixel(x, by - 1), tex.GetPixel(x, by));
                bSamp++;
            }
        }
        for (int b = 1; b < Mathf.Min(cols, 4); b++)
        {
            int bx = b * fw;
            if (bx >= w) break;
            for (int s = 0; s < S; s++)
            {
                int y = Mathf.Clamp((int)((s + 0.5f) / S * h), 0, h - 1);
                boundary += ColorDist(tex.GetPixel(bx - 1, y), tex.GetPixel(bx, y));
                bSamp++;
            }
        }
        int midY = fh / 2;
        if (midY > 0 && midY < h)
        {
            for (int s = 0; s < S; s++)
            {
                int x = Mathf.Clamp((int)((s + 0.5f) / S * w), 0, w - 1);
                intern += ColorDist(tex.GetPixel(x, midY - 1), tex.GetPixel(x, midY));
                iSamp++;
            }
        }
        
        float avgB = bSamp > 0 ? boundary / bSamp : 0f;
        float avgI = iSamp > 0 ? intern / iSamp : 0.001f;
        return Mathf.Min(avgI > 0.001f ? avgB / avgI : avgB * 5f, 3f);
    }
    
    private static float ColorDist(Color a, Color b)
    {
        float dr = a.r - b.r, dg = a.g - b.g, db = a.b - b.b;
        return Mathf.Sqrt(dr * dr + dg * dg + db * db);
    }
    
    private void AnalyzeIssues(DiagEntry entry)
    {
        var issues = new List<string>();
        
        int curCols = entry.currentCols;
        int curRows = entry.currentRows;
        int sugCols = entry.suggestedCols;
        int sugRows = entry.suggestedRows;
        
        // 1) Grid hiç ayarlanmamış (varsayılan 1x1)
        if (curCols == 1 && curRows == 1)
        {
            issues.Add($"Grid ayarlanmamış (1×1). Önerilen: {sugCols}×{sugRows}");
        }
        // 2) Grid farklı
        else if (curCols != sugCols || curRows != sugRows)
        {
            float curAspect = (float)(entry.sheetWidth / curCols) / (entry.sheetHeight / curRows);
            if (curAspect > 2.0f || curAspect < 0.4f)
            {
                issues.Add($"Frame aspect oranı kötü ({curAspect:F2}). " +
                           $"Mevcut: {curCols}×{curRows}, Önerilen: {sugCols}×{sugRows}");
            }
            else if (Mathf.Abs(entry.currentFrames - entry.suggestedFrames) > 5)
            {
                issues.Add($"Frame sayısı farkı büyük. " +
                           $"Mevcut: {entry.currentFrames}f, Önerilen: {entry.suggestedFrames}f");
            }
        }
        
        // 3) Texture readable değilse
        if (!entry.spriteSheet.isReadable)
        {
            issues.Add("Texture readable değil — piksel analizi yapılamıyor");
        }
        
        // 4) Frame aspect ratio çok kötü (yan yana gözükme sorunu)
        if (curCols > 0 && curRows > 0)
        {
            int fw = entry.sheetWidth / curCols;
            int fh = entry.sheetHeight / curRows;
            float aspect = (float)fw / fh;
            if (aspect > 2.5f)
            {
                issues.Add($"SORUN: Frame çok geniş ({fw}×{fh}, aspect:{aspect:F1}) — resimler yan yana gözüküyor!");
            }
            else if (aspect < 0.35f)
            {
                issues.Add($"SORUN: Frame çok dar ({fw}×{fh}, aspect:{aspect:F1}) — resimler üst üste gözüküyor!");
            }
        }
        
        entry.hasIssue = issues.Count > 0;
        entry.issueDescription = issues.Count > 0 ? string.Join("\n", issues) : "OK";
    }
    
    private Texture2D FindSpriteSheetForMeme(MemeData meme, Texture2D[] allSprites)
    {
        string memeKey = NormKey(meme.memeName);
        string audioKey = (meme.audioClip != null) ? NormKey(meme.audioClip.name) : "";
        
        float bestScore = 0f;
        Texture2D best = null;
        
        foreach (var tex in allSprites)
        {
            string texKey = NormKey(CleanName(tex.name));
            float score = 0f;
            if (!string.IsNullOrEmpty(memeKey))
                score = Mathf.Max(score, FuzzyScore(memeKey, texKey));
            if (!string.IsNullOrEmpty(audioKey))
                score = Mathf.Max(score, FuzzyScore(audioKey, texKey));
            if (score > bestScore) { bestScore = score; best = tex; }
        }
        
        return bestScore >= 0.2f ? best : null;
    }
    
    private static string NormKey(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new System.Text.StringBuilder();
        foreach (char c in s)
            if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
        return sb.ToString();
    }
    
    private static string CleanName(string name)
    {
        int idx = name.IndexOf("ezgif", System.StringComparison.OrdinalIgnoreCase);
        if (idx > 0) name = name.Substring(0, idx);
        idx = name.IndexOf("online-video-cutter", System.StringComparison.OrdinalIgnoreCase);
        if (idx > 0) name = name.Substring(0, idx);
        return name.Trim(' ', '-', '_', '(', ')');
    }
    
    private static float FuzzyScore(string a, string b)
    {
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return 0f;
        int m = 0, bIdx = 0;
        for (int i = 0; i < a.Length && bIdx < b.Length; i++)
            if (a[i] == b[bIdx]) { m++; bIdx++; }
        int max = Mathf.Max(a.Length, b.Length);
        return max > 0 ? (float)m / max : 0f;
    }
    
    private void ApplyFix(DiagEntry entry)
    {
        Undo.RecordObject(entry.meme, "Fix Sprite Sheet Grid");
        
        // Sprite sheet bağla (eğer bağlı değilse)
        if (entry.meme.spriteSheet == null)
        {
            entry.meme.spriteSheet = entry.spriteSheet;
        }
        
        // Grid ayarla
        entry.meme.sheetColumns = entry.suggestedCols;
        entry.meme.sheetRows = entry.suggestedRows;
        entry.meme.totalFrames = entry.suggestedFrames;
        
        // Cache temizle → yeni grid ile frame'ler yeniden oluşturulacak
        entry.meme.ClearCache();
        
        EditorUtility.SetDirty(entry.meme);
        entry.isFixed = true;
        
        // Texture import ayarlarını da kontrol et
        string texPath = AssetDatabase.GetAssetPath(entry.spriteSheet);
        if (!string.IsNullOrEmpty(texPath))
        {
            var importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (importer != null)
            {
                bool needsReimport = false;
                if (!importer.isReadable) { importer.isReadable = true; needsReimport = true; }
                if (importer.maxTextureSize < 8192) { importer.maxTextureSize = 8192; needsReimport = true; }
                if (needsReimport) importer.SaveAndReimport();
            }
        }
    }
    
    // ═══ UI ═══
    
    private void OnGUI()
    {
        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField("Meme Sprite Sheet Doktor", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Sprite sheet grid ayarlarını analiz eder.\n" +
            "Kırmızı satırlar = sorunlu (resimler yan yana gözükme sorunu).\n" +
            "'Tümünü Düzelt' ile otomatik düzeltir.",
            MessageType.Info);
        
        EditorGUILayout.Space(5);
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("Yeniden Tara", GUILayout.Width(120)))
            RunDiagnostics();
        
        GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
        if (GUILayout.Button("🔧 Tümünü Düzelt", GUILayout.Width(140)))
            FixAll();
        GUI.backgroundColor = Color.white;
        
        int issueCount = 0;
        foreach (var e in _entries) if (e.hasIssue) issueCount++;
        EditorGUILayout.LabelField($"  Sorunlu: {issueCount} / {_entries.Count}", EditorStyles.boldLabel);
        
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space(10);
        
        if (!_scanned) return;
        
        // Başlık
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        EditorGUILayout.LabelField("Meme", EditorStyles.miniLabel, GUILayout.Width(180));
        EditorGUILayout.LabelField("Sheet", EditorStyles.miniLabel, GUILayout.Width(100));
        EditorGUILayout.LabelField("Mevcut Grid", EditorStyles.miniLabel, GUILayout.Width(80));
        EditorGUILayout.LabelField("Önerilen", EditorStyles.miniLabel, GUILayout.Width(80));
        EditorGUILayout.LabelField("Aspect", EditorStyles.miniLabel, GUILayout.Width(50));
        EditorGUILayout.LabelField("Audio", EditorStyles.miniLabel, GUILayout.Width(50));
        EditorGUILayout.LabelField("Durum", EditorStyles.miniLabel, GUILayout.Width(250));
        EditorGUILayout.EndHorizontal();
        
        _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);
        
        foreach (var entry in _entries)
        {
            if (entry.hasIssue && !entry.isFixed)
                GUI.backgroundColor = new Color(1f, 0.7f, 0.7f);
            else if (entry.isFixed)
                GUI.backgroundColor = new Color(0.7f, 1f, 0.7f);
            else
                GUI.backgroundColor = Color.white;
            
            EditorGUILayout.BeginHorizontal("box");
            
            string memeName = entry.meme.memeName;
            if (memeName.Length > 25) memeName = memeName.Substring(0, 25) + "…";
            EditorGUILayout.LabelField(memeName, GUILayout.Width(180));
            
            string sheetInfo = entry.spriteSheet != null 
                ? $"{entry.sheetWidth}×{entry.sheetHeight}" 
                : "Yok";
            EditorGUILayout.LabelField(sheetInfo, GUILayout.Width(100));
            
            EditorGUILayout.LabelField($"{entry.currentCols}×{entry.currentRows}={entry.currentFrames}f", 
                GUILayout.Width(80));
            EditorGUILayout.LabelField($"{entry.suggestedCols}×{entry.suggestedRows}={entry.suggestedFrames}f", 
                GUILayout.Width(80));
            EditorGUILayout.LabelField($"{entry.suggestedAspect:F2}", GUILayout.Width(50));
            EditorGUILayout.LabelField($"{entry.audioDuration:F1}s", GUILayout.Width(50));
            
            if (entry.isFixed)
            {
                GUI.contentColor = Color.green;
                EditorGUILayout.LabelField("✓ Düzeltildi", GUILayout.Width(250));
                GUI.contentColor = Color.white;
            }
            else
            {
                GUI.contentColor = entry.hasIssue ? Color.red : Color.white;
                EditorGUILayout.LabelField(entry.issueDescription, GUILayout.Width(250));
                GUI.contentColor = Color.white;
            }
            
            EditorGUILayout.EndHorizontal();
        }
        
        GUI.backgroundColor = Color.white;
        EditorGUILayout.EndScrollView();
    }
    
    private void FixAll()
    {
        int fixCount = 0;
        foreach (var entry in _entries)
        {
            if (entry.hasIssue && !entry.isFixed && entry.spriteSheet != null)
            {
                ApplyFix(entry);
                fixCount++;
            }
        }
        
        // Cache sıfırla
        MemeData[] allMemes = Resources.LoadAll<MemeData>("Memes");
        foreach (var m in allMemes) m.ClearCache();
        MemeData.ClearGlobalCache();
        
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        
        EditorUtility.DisplayDialog("Sprite Sheet Doktor",
            $"{fixCount} meme düzeltildi!\nCache sıfırlandı — yeni grid ayarları aktif.",
            "Tamam");
        
        // Yeniden tara (durum güncellensin)
        RunDiagnostics();
    }
}

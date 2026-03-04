using UnityEngine;
using ScooterGame.Shop;
using System.Collections.Generic;

namespace ScooterGame.Memes
{
    /// <summary>
    /// Meme ses ve görsel eşleştirmesi için veri yapısı.
    /// Sprite Sheet Animasyonu destekler — tek bir resim yerine
    /// birden fazla kare arka arkaya oynatılarak video benzeri efekt verir.
    /// Runtime'da sprite sheet otomatik keşif ve grid düzeltme yapar.
    /// </summary>
    [CreateAssetMenu(fileName = "NewMeme", menuName = "ScooterGame/Meme Data", order = 1)]
    public class MemeData : ScriptableObject
    {
        [Header("Meme Bilgileri")]
        [Tooltip("Meme'in adı (örn: 'Nasip Yok Nasip')")]
        public string memeName;
        
        [Tooltip("Meme kategorisi (Türkçe veya Küresel)")]
        public MemeCategory memeCategory = MemeCategory.Turkish;
        
        [Header("Ses")]
        [Tooltip("Meme ses dosyası")]
        public AudioClip audioClip;
        
        [Header("Görsel (Statik — eski sistem, yedek olarak kalır)")]
        [Tooltip("Tek karelik statik görsel. Sprite sheet yoksa bu kullanılır.")]
        public Sprite sprite;
        
        [Header("Sprite Sheet Animasyonu")]
        [Tooltip("Sprite sheet texture (Resources/sprite/ içindeki PNG). Atanırsa animasyonlu meme olur.")]
        public Texture2D spriteSheet;
        
        [Tooltip("Sprite sheet'teki sütun sayısı")]
        [Min(1)]
        public int sheetColumns = 1;
        
        [Tooltip("Sprite sheet'teki satır sayısı")]
        [Min(1)]
        public int sheetRows = 1;
        
        [Tooltip("Toplam frame sayısı (son satır tam dolmayabilir). 0 = columns × rows")]
        [Min(0)]
        public int totalFrames = 0;
        
        [Tooltip("Saniyedeki frame sayısı (FPS)")]
        [Range(1f, 60f)]
        public float frameRate = 10f;
        
        [Tooltip("Animasyonu döngüye al")]
        public bool loopAnimation = true;
        
        [Header("Popup Ayarları")]
        [Tooltip("Görselin ekranda kalma süresi (0 = ses uzunluğu kadar)")]
        [Range(0f, 10f)]
        public float displayDuration = 0f;
        
        [Tooltip("Rastgele boyut çarpanı aralığı (min)")]
        [Range(0.5f, 1f)]
        public float minScale = 0.8f;
        
        [Tooltip("Rastgele boyut çarpanı aralığı (max)")]
        [Range(1f, 1.5f)]
        public float maxScale = 1.2f;
        
        [Tooltip("Bu meme'in seçilme ağırlığı (daha yüksek = daha sık)")]
        [Range(1, 10)]
        public int weight = 5;
        
        [Header("Ses Normalizasyonu")]
        [Tooltip("Bu meme'in ses seviyesi çarpanı. Düşük sesli meme'ler için 1'den büyük, yüksek sesli meme'ler için 1'den küçük yapın.")]
        [Range(0.1f, 3f)]
        public float volumeMultiplier = 1f;
        
        // ─── Runtime Cache & Auto-Discovery ──────────────────────
        [System.NonSerialized] private Sprite[] _cachedFrames;
        [System.NonSerialized] private bool _discoveryDone;
        [System.NonSerialized] private Texture2D _resolvedSheet;
        [System.NonSerialized] private int _resolvedCols;
        [System.NonSerialized] private int _resolvedRows;
        [System.NonSerialized] private int _resolvedFrameCount;
        
        // Static cache: tüm sprite sheet texture'ları (tüm MemeData arasında paylaşılır)
        private static Texture2D[] s_allSpriteTextures;
        private static bool s_texturesCached;
        
        // ─── Public Properties ───────────────────────────────────
        
        /// <summary>Animasyonlu meme mi? (sprite sheet var ve birden fazla frame)</summary>
        public bool IsAnimated
        {
            get
            {
                EnsureResolved();
                return _resolvedSheet != null && _resolvedFrameCount > 1;
            }
        }
        
        /// <summary>Gerçek frame sayısı</summary>
        public int FrameCount
        {
            get
            {
                EnsureResolved();
                return _resolvedFrameCount;
            }
        }
        
        /// <summary>
        /// Gösterim süresi: elle set edildiyse o, yoksa ses uzunluğu, o da yoksa 2 sn.
        /// </summary>
        public float EffectiveDisplayDuration
        {
            get
            {
                if (displayDuration > 0.01f) return displayDuration;
                if (audioClip != null) return audioClip.length;
                return 2f;
            }
        }
        
        // ─── Frame Oluşturma ─────────────────────────────────────
        
        /// <summary>
        /// Sprite sheet'ten frame Sprite dizisini döndürür.
        /// İlk çağrıda: grid doğrulanır/düzeltilir, gerekirse sprite sheet otomatik keşfedilir.
        /// Sonraki çağrılarda: cache'den döner.
        /// </summary>
        public Sprite[] GetAnimationFrames()
        {
            if (_cachedFrames != null && _cachedFrames.Length > 0)
                return _cachedFrames;
            
            EnsureResolved();
            
            if (_resolvedSheet == null || _resolvedFrameCount <= 0)
                return System.Array.Empty<Sprite>();
            
            int cols = _resolvedCols;
            int rows = _resolvedRows;
            int count = _resolvedFrameCount;
            
            float frameW = _resolvedSheet.width / (float)cols;
            float frameH = _resolvedSheet.height / (float)rows;
            
            // Piksel taşması kontrolü
            if (_resolvedSheet.width % cols != 0 || _resolvedSheet.height % rows != 0)
            {
                Debug.LogWarning($"[MemeData] '{memeName}' UYARI: frame boyutu tam sayı değil! " +
                                 $"sheet:{_resolvedSheet.width}×{_resolvedSheet.height}, " +
                                 $"grid:{cols}×{rows}, frame:{frameW:F1}×{frameH:F1}");
            }
            
            _cachedFrames = new Sprite[count];
            Vector2 pivot = new Vector2(0.5f, 0.5f);
            
            for (int i = 0; i < count; i++)
            {
                int col = i % cols;
                // Sprite sheet'te Y ekseni alttan yukarı: üst satır = rows-1
                int row = rows - 1 - (i / cols);
                
                Rect rect = new Rect(col * frameW, row * frameH, frameW, frameH);
                _cachedFrames[i] = Sprite.Create(
                    _resolvedSheet, rect, pivot, 100f,
                    0, SpriteMeshType.FullRect
                );
                _cachedFrames[i].name = $"{name}_frame_{i}";
            }
            
            Debug.Log($"[MemeData] '{memeName}' → {count} frame oluşturuldu ({cols}×{rows}, " +
                      $"{frameW:F0}×{frameH:F0}px/frame, sheet: {_resolvedSheet.width}×{_resolvedSheet.height}, " +
                      $"readable:{_resolvedSheet.isReadable})");
            
            return _cachedFrames;
        }
        
        /// <summary>Thumbnail için ilk frame veya eski sprite'ı döndürür.</summary>
        public Sprite GetThumbnail()
        {
            if (sprite != null) return sprite;
            if (IsAnimated)
            {
                var frames = GetAnimationFrames();
                if (frames.Length > 0) return frames[0];
            }
            return null;
        }
        
        // ─── Resolution: Grid Doğrulama + Otomatik Keşif ────────
        
        /// <summary>
        /// Sprite sheet ve grid değerlerini çözer/doğrular.
        /// Elle atanmış ve geçerli grid değerleri varsa onları kullanır.
        /// Yoksa audio süresinden beklenen frame sayısıyla otomatik algılar.
        /// </summary>
        private void EnsureResolved()
        {
            if (_discoveryDone) return;
            _discoveryDone = true;
            
            Texture2D sheet = spriteSheet;
            bool wasAutoDiscovered = false;
            
            // spriteSheet yoksa → otomatik keşfet
            if (sheet == null)
            {
                sheet = AutoFindSpriteSheet();
                wasAutoDiscovered = true;
                if (sheet == null)
                {
                    _resolvedSheet = null;
                    _resolvedCols = 1;
                    _resolvedRows = 1;
                    _resolvedFrameCount = 0;
                    return;
                }
            }
            
            _resolvedSheet = sheet;
            
            // Elle atanmış grid'i doğrula
            int cols = Mathf.Max(1, sheetColumns);
            int rows = Mathf.Max(1, sheetRows);
            
            // Grid geçerlilik kontrolü:
            // Kullanıcı elle cols>1 veya rows>1 girdiyse ve sprite sheet otomatik keşfedilmediyse,
            // doğrudan kullan. Unity texture downscale yapabilir, bu yüzden tam bölünme şartı aranmaz.
            bool userSetGrid = !wasAutoDiscovered && (cols > 1 || rows > 1) && cols * rows > 1;
            
            if (userSetGrid)
            {
                // Editor'de doğru ayarlanmış → olduğu gibi kullan
                _resolvedCols = cols;
                _resolvedRows = rows;
                int maxFrames = cols * rows;
                _resolvedFrameCount = (totalFrames > 0 && totalFrames <= maxFrames) ? totalFrames : maxFrames;
                
                // Bilgi logu (tam bölünme yoksa uyarı ver ama reddetme)
                if (sheet.width % cols != 0 || sheet.height % rows != 0)
                {
                    Debug.Log($"[MemeData] '{memeName}' grid kullanıcı değerleri kabul edildi ({cols}×{rows}). " +
                              $"Not: sheet {sheet.width}×{sheet.height} tam bölünmüyor, Unity texture boyut sınırı olabilir.");
                }
            }
            else
            {
                // Grid hatalı veya sprite sheet otomatik keşfedildi → akıllı algıla
                float audioDur = (audioClip != null) ? audioClip.length : 2f;
                float fps = Mathf.Max(1f, frameRate);
                int expectedFrames = Mathf.RoundToInt(audioDur * fps);
                
                AutoDetectGrid(sheet, expectedFrames, out cols, out rows);
                
                _resolvedCols = cols;
                _resolvedRows = rows;
                int maxFrames = cols * rows;
                _resolvedFrameCount = maxFrames;
                
                Debug.Log($"[MemeData] '{memeName}' grid otomatik hesaplandı: {cols}×{rows}={maxFrames}f " +
                          $"(audio:{audioDur:F1}s, sheet:{sheet.width}×{sheet.height})");
            }
        }
        
        // ─── Otomatik Sprite Sheet Keşfi ─────────────────────────
        
        /// <summary>
        /// Resources/sprite/ klasöründen bu meme'e uygun sprite sheet texture'ı bulur.
        /// İsim benzerliğine göre fuzzy eşleştirme yapar.
        /// </summary>
        private Texture2D AutoFindSpriteSheet()
        {
            Texture2D[] allTextures = GetAllSpriteTextures();
            if (allTextures == null || allTextures.Length == 0) return null;
            
            string memeKey = NormalizeName(memeName);
            string audioKey = audioClip != null ? NormalizeName(audioClip.name) : "";
            
            if (string.IsNullOrEmpty(memeKey) && string.IsNullOrEmpty(audioKey)) return null;
            
            float bestScore = 0f;
            Texture2D bestMatch = null;
            
            foreach (var tex in allTextures)
            {
                string texKey = NormalizeName(CleanSpriteSheetName(tex.name));
                if (string.IsNullOrEmpty(texKey)) continue;
                
                float score = 0f;
                if (!string.IsNullOrEmpty(memeKey))
                    score = Mathf.Max(score, FuzzyScore(memeKey, texKey));
                if (!string.IsNullOrEmpty(audioKey))
                    score = Mathf.Max(score, FuzzyScore(audioKey, texKey));
                
                if (score > bestScore)
                {
                    bestScore = score;
                    bestMatch = tex;
                }
            }
            
            if (bestScore >= 0.2f && bestMatch != null)
            {
                Debug.Log($"[MemeData] '{memeName}' → sprite sheet otomatik keşfedildi: " +
                          $"{bestMatch.name} (skor: {bestScore:F2})");
                return bestMatch;
            }
            
            return null;
        }
        
        /// <summary>Tüm sprite texture'larını yükler ve cache'ler.</summary>
        private static Texture2D[] GetAllSpriteTextures()
        {
            if (!s_texturesCached)
            {
                s_allSpriteTextures = Resources.LoadAll<Texture2D>("sprite");
                s_texturesCached = true;
                
                if (s_allSpriteTextures != null)
                    Debug.Log($"[MemeData] Resources/sprite/ → {s_allSpriteTextures.Length} texture yüklendi.");
            }
            return s_allSpriteTextures;
        }
        
        // ─── Grid Otomatik Algılama ──────────────────────────────
        
        /// <summary>
        /// Birden fazla sütun sayısını dener (1-15 arası), her biri için
        /// olası satır sayılarını değerlendirir. En iyi (cols, rows) kombinasyonu
        /// aspect ratio, frame sayısı yakınlığı ve piksel sınır analizi ile seçilir.
        /// ezgif.com varsayılanı 5'tir ama farklı sütun sayıları da olabilir.
        /// </summary>
        private static void AutoDetectGrid(Texture2D tex, int expectedFrames, out int cols, out int rows)
        {
            int w = tex.width;
            int h = tex.height;
            bool canRead = tex.isReadable;
            
            float[] standardAspects = { 1.778f, 1.333f, 1.0f, 0.75f, 0.5625f };
            
            float globalBestScore = float.MinValue;
            int bestCols = 5;
            int bestRows = 1;
            
            // Denenecek sütun sayıları: 1-15 (genişliğin tam bölenleri)
            for (int c = 1; c <= 15; c++)
            {
                if (w % c != 0) continue;
                
                int frameW = w / c;
                if (frameW < 50 || frameW > 1200) continue;
                
                // Bu sütun sayısı için olası satır sayıları
                List<int> rowCandidates = GetDivisorsInRange(h, 1, h);
                
                foreach (int r in rowCandidates)
                {
                    int fh = h / r;
                    if (fh < 50 || fh > 1200) continue;
                    
                    float aspect = (float)frameW / fh;
                    if (aspect < 0.3f || aspect > 3.0f) continue;
                    
                    int totalFrames = c * r;
                    if (totalFrames < 2) continue;
                    
                    // (1) Piksel sınır doğrulaması — frame sınırlarında renk süreksizliği
                    float pixelScore = 0f;
                    if (canRead)
                    {
                        pixelScore = CalculatePixelBoundaryScore(tex, w, h, frameW, fh, c, r);
                    }
                    
                    // (2) Aspect ratio skoru — standart video aspect ratio'larına yakınlık
                    float minAspectDist = float.MaxValue;
                    foreach (float sa in standardAspects)
                    {
                        float d = Mathf.Abs(aspect - sa);
                        if (d < minAspectDist) minAspectDist = d;
                    }
                    float aspectScore = -minAspectDist * 20f;
                    
                    // (3) Frame sayısı yakınlığı (beklenen sayıya ne kadar yakın)
                    float frameDist = Mathf.Abs(totalFrames - expectedFrames);
                    float frameScore = -frameDist * 0.5f;
                    
                    // (4) Minimum frame sayısı — video meme'lerde en az ~5 frame olmalı
                    if (totalFrames < 5) frameScore -= 15f;
                    
                    // (5) ezgif varsayılan sütun bonus (5 sütun tercih edilir)
                    float colBonus = (c == 5) ? 3f : 0f;
                    
                    // (6) Kare-ish frame bonus (aspect ~1.0 veya ~16:9 tercih edilir)
                    float squareBonus = 0f;
                    if (aspect >= 0.7f && aspect <= 1.5f) squareBonus = 2f;
                    else if (aspect >= 1.5f && aspect <= 1.85f) squareBonus = 1.5f;
                    
                    // Toplam skor
                    float score = pixelScore * 5f + aspectScore + frameScore + colBonus + squareBonus;
                    
                    if (score > globalBestScore)
                    {
                        globalBestScore = score;
                        bestCols = c;
                        bestRows = r;
                    }
                }
            }
            
            cols = Mathf.Max(1, bestCols);
            rows = Mathf.Max(1, bestRows);
            
            Debug.Log($"[MemeData] AutoDetectGrid: {w}×{h} → {cols}×{rows}={cols*rows}f " +
                      $"(expected:{expectedFrames}, frame:{w/cols}×{h/rows}px, " +
                      $"aspect:{((float)(w/cols)/(h/rows)):F2})");
        }
        
        /// <summary>
        /// Verilen frame boyutlarıyla piksel sınır analizi yapar.
        /// Satır ve sütun sınırlarındaki renk süreksizliği yüksekse → doğru grid.
        /// </summary>
        private static float CalculatePixelBoundaryScore(
            Texture2D tex, int w, int h, int frameW, int frameH, int cols, int rows)
        {
            const int SAMPLES_PER_BOUNDARY = 8;
            float boundaryDiff = 0f;
            float internalDiff = 0f;
            int boundarySamples = 0;
            int internalSamples = 0;
            
            // Satır sınırlarındaki piksel farkı
            for (int b = 1; b < Mathf.Min(rows, 5); b++)
            {
                int by = b * frameH;
                if (by >= h) break;
                for (int s = 0; s < SAMPLES_PER_BOUNDARY; s++)
                {
                    int x = (int)((s + 0.5f) / SAMPLES_PER_BOUNDARY * w);
                    x = Mathf.Clamp(x, 0, w - 1);
                    Color below = tex.GetPixel(x, Mathf.Clamp(by - 1, 0, h - 1));
                    Color above = tex.GetPixel(x, Mathf.Clamp(by, 0, h - 1));
                    boundaryDiff += ColorDist(below, above);
                    boundarySamples++;
                }
            }
            
            // Sütun sınırlarındaki piksel farkı
            for (int b = 1; b < Mathf.Min(cols, 5); b++)
            {
                int bx = b * frameW;
                if (bx >= w) break;
                for (int s = 0; s < SAMPLES_PER_BOUNDARY; s++)
                {
                    int y = (int)((s + 0.5f) / SAMPLES_PER_BOUNDARY * h);
                    y = Mathf.Clamp(y, 0, h - 1);
                    Color left = tex.GetPixel(Mathf.Clamp(bx - 1, 0, w - 1), y);
                    Color right = tex.GetPixel(Mathf.Clamp(bx, 0, w - 1), y);
                    boundaryDiff += ColorDist(left, right);
                    boundarySamples++;
                }
            }
            
            // İç referans: frame ortasındaki piksel farkı
            int midY = frameH / 2;
            int midX = frameW / 2;
            if (midY > 0 && midY < h)
            {
                for (int s = 0; s < SAMPLES_PER_BOUNDARY; s++)
                {
                    int x = (int)((s + 0.5f) / SAMPLES_PER_BOUNDARY * w);
                    x = Mathf.Clamp(x, 0, w - 1);
                    Color below = tex.GetPixel(x, Mathf.Clamp(midY - 1, 0, h - 1));
                    Color above = tex.GetPixel(x, Mathf.Clamp(midY, 0, h - 1));
                    internalDiff += ColorDist(below, above);
                    internalSamples++;
                }
            }
            if (midX > 0 && midX < w)
            {
                for (int s = 0; s < SAMPLES_PER_BOUNDARY; s++)
                {
                    int y = (int)((s + 0.5f) / SAMPLES_PER_BOUNDARY * h);
                    y = Mathf.Clamp(y, 0, h - 1);
                    Color left = tex.GetPixel(Mathf.Clamp(midX - 1, 0, w - 1), y);
                    Color right = tex.GetPixel(Mathf.Clamp(midX, 0, w - 1), y);
                    internalDiff += ColorDist(left, right);
                    internalSamples++;
                }
            }
            
            float avgBoundary = boundarySamples > 0 ? boundaryDiff / boundarySamples : 0f;
            float avgInternal = internalSamples > 0 ? internalDiff / internalSamples : 0.001f;
            float raw = avgInternal > 0.001f ? avgBoundary / avgInternal : avgBoundary * 5f;
            return Mathf.Min(raw, 3.0f);
        }
        
        /// <summary>İki renk arasındaki öklid mesafesi (0-1.73).</summary>
        private static float ColorDist(Color a, Color b)
        {
            float dr = a.r - b.r;
            float dg = a.g - b.g;
            float db = a.b - b.b;
            return Mathf.Sqrt(dr * dr + dg * dg + db * db);
        }
        
        /// <summary>n'nin min-max aralığındaki tüm bölenlerini döndürür.</summary>
        private static List<int> GetDivisorsInRange(int n, int min, int max)
        {
            var divisors = new List<int>();
            for (int d = 1; (long)d * d <= n; d++)
            {
                if (n % d != 0) continue;
                if (d >= min && d <= max) divisors.Add(d);
                int pair = n / d;
                if (pair != d && pair >= min && pair <= max) divisors.Add(pair);
            }
            return divisors;
        }
        
        // ─── İsim Eşleştirme Yardımcıları ───────────────────────
        
        /// <summary>Sprite sheet dosya adından ezgif/online-video-cutter son eklerini temizler.</summary>
        private static string CleanSpriteSheetName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            
            int idx = name.IndexOf("ezgif", System.StringComparison.OrdinalIgnoreCase);
            if (idx > 0) name = name.Substring(0, idx);
            
            idx = name.IndexOf("online-video-cutter", System.StringComparison.OrdinalIgnoreCase);
            if (idx > 0) name = name.Substring(0, idx);
            
            return name.Trim(' ', '-', '_', '(', ')');
        }
        
        /// <summary>Karşılaştırma için ismi normalize eder (küçük harf, boşluk/tire/alt çizgi kaldır).</summary>
        private static string NormalizeName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            var sb = new System.Text.StringBuilder(name.Length);
            foreach (char c in name)
            {
                if (char.IsLetterOrDigit(c))
                    sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }
        
        /// <summary>
        /// İki normalize string arasında fuzzy eşleşme skoru (0-1).
        /// Sıralı karakter eşleşme oranı.
        /// </summary>
        private static float FuzzyScore(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return 0f;
            
            int matches = 0;
            int bIdx = 0;
            for (int i = 0; i < a.Length && bIdx < b.Length; i++)
            {
                if (a[i] == b[bIdx])
                {
                    matches++;
                    bIdx++;
                }
            }
            
            int maxLen = Mathf.Max(a.Length, b.Length);
            return maxLen > 0 ? (float)matches / maxLen : 0f;
        }
        
        // ─── Temizlik ────────────────────────────────────────────
        
        private void OnDestroy()
        {
            if (_cachedFrames != null)
            {
                foreach (var s in _cachedFrames)
                {
                    if (s != null) DestroyImmediate(s);
                }
                _cachedFrames = null;
            }
        }
        
        /// <summary>Runtime cache'i sıfırlar (test/editor refresh için).</summary>
        public void ClearCache()
        {
            _discoveryDone = false;
            _cachedFrames = null;
            _resolvedSheet = null;
        }
        
        /// <summary>Static texture cache'i sıfırlar.</summary>
        public static void ClearGlobalCache()
        {
            s_texturesCached = false;
            s_allSpriteTextures = null;
        }
    }
}

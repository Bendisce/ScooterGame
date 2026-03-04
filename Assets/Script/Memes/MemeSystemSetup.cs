using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ScooterGame.Memes
{
    /// <summary>
    /// Meme Popup sistemini sahneye otomatik kurar.
    /// Oyun başladığında MemePopupManager yoksa oluşturur.
    /// </summary>
    public static class MemeSystemSetup
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoSetup()
        {
            // Zaten varsa kurulum yapma
            if (MemePopupManager.Instance != null)
            {
                return;
            }
            
            // Otomatik kurulum aktif mi kontrol et
            // Resources'tan ayar yükle veya varsayılan kullan
            
            // MemePopupManager oluştur
            GameObject managerObj = new GameObject("[MemePopupManager]");
            managerObj.AddComponent<MemePopupManager>();
            Object.DontDestroyOnLoad(managerObj);
            
            // Resources'tan meme'leri yükle
            LoadMemesFromResources();
            
            Debug.Log("[MemeSystemSetup] Meme Popup sistemi otomatik kuruldu!");
        }
        
        private static void LoadMemesFromResources()
        {
            if (MemePopupManager.Instance == null)
            {
                return;
            }
            
            // Resources/Memes klasöründen tüm MemeData'ları yükle
            MemeData[] memes = Resources.LoadAll<MemeData>("Memes");
            
            foreach (MemeData meme in memes)
            {
                MemePopupManager.Instance.AddMeme(meme);
            }
            
            if (memes.Length > 0)
            {
                Debug.Log($"[MemeSystemSetup] {memes.Length} meme yüklendi!");
            }
            else
            {
                Debug.LogWarning("[MemeSystemSetup] Resources/Memes klasöründe meme bulunamadı!");
            }
        }
    }
    
#if UNITY_EDITOR
    /// <summary>
    /// Meme oluşturmayı kolaylaştıran Editor menüsü.
    /// </summary>
    public static class MemeEditorTools
    {
        [MenuItem("Tools/ScooterGame/Create Meme Data")]
        public static void CreateMemeData()
        {
            MemeData asset = ScriptableObject.CreateInstance<MemeData>();
            
            string path = "Assets/Resources/Memes/NewMeme.asset";
            
            // Klasör yoksa oluştur
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Memes"))
            {
                AssetDatabase.CreateFolder("Assets/Resources", "Memes");
            }
            
            // Benzersiz isim al
            path = AssetDatabase.GenerateUniqueAssetPath(path);
            
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            
            EditorUtility.FocusProjectWindow();
            Selection.activeObject = asset;
            
            Debug.Log($"[MemeEditorTools] Yeni meme oluşturuldu: {path}");
        }
        
        [MenuItem("Tools/ScooterGame/Setup Meme System in Scene")]
        public static void SetupMemeSystemInScene()
        {
            if (Object.FindFirstObjectByType<MemePopupManager>() != null)
            {
                Debug.Log("[MemeEditorTools] Sahnede zaten MemePopupManager var!");
                return;
            }
            
            GameObject managerObj = new GameObject("[MemePopupManager]");
            MemePopupManager manager = managerObj.AddComponent<MemePopupManager>();
            
            // Resources'tan meme'leri yükle
            MemeData[] memes = Resources.LoadAll<MemeData>("Memes");
            foreach (MemeData meme in memes)
            {
                manager.AddMeme(meme);
            }
            
            Selection.activeGameObject = managerObj;
            
            Debug.Log($"[MemeEditorTools] MemePopupManager sahneye eklendi! ({memes.Length} meme bulundu)");
        }
    }
#endif
}

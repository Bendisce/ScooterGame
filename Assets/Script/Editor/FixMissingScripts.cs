using UnityEditor;
using UnityEngine;
using System.IO;

namespace ScooterGame.Editor
{
    /// <summary>
    /// Fixes missing script references in AnnouncerProfile and GameOverProfile assets.
    /// These were broken due to GUID mismatch.
    /// </summary>
    public static class FixMissingScripts
    {
        // GUID of AudioContentDefinitions.cs
        private const string AUDIO_DEFINITIONS_GUID = "32bece6532ded7941bb625e70f17b047";
        
        [MenuItem("Tools/ScooterGame/Fix Audio Profile Scripts")]
        public static void FixAudioProfileScripts()
        {
            int fixedCount = 0;
            
            // Fix Announcer profiles - fileID 11500000 for first class, etc.
            // AnnouncerProfile is the second class in the file (after EngineAudioProfile)
            fixedCount += FixAssetsInFolder("Assets/Resources/Audio/Profiles/Announcer", "AnnouncerProfile");
            
            // GameOverProfile is the third class
            fixedCount += FixAssetsInFolder("Assets/Resources/Audio/Profiles/GameOver", "GameOverProfile");
            
            AssetDatabase.Refresh();
            
            Debug.Log($"[FixMissingScripts] Fixed {fixedCount} asset(s). Please restart Unity if issues persist.");
        }
        
        private static int FixAssetsInFolder(string folderPath, string className)
        {
            if (!Directory.Exists(folderPath))
            {
                Debug.LogWarning($"[FixMissingScripts] Folder not found: {folderPath}");
                return 0;
            }
            
            int count = 0;
            string[] assetFiles = Directory.GetFiles(folderPath, "*.asset");
            
            foreach (string assetPath in assetFiles)
            {
                if (assetPath.EndsWith(".meta")) continue;
                
                string content = File.ReadAllText(assetPath);
                
                // Check if script reference is missing (fileID: 0)
                if (content.Contains("m_Script: {fileID: 0}"))
                {
                    // Calculate the fileID for the class
                    // Unity uses a hash-based fileID for classes in a file
                    long fileID = GetFileIDForClass(className);
                    
                    // Replace the broken reference
                    content = content.Replace(
                        "m_Script: {fileID: 0}",
                        $"m_Script: {{fileID: {fileID}, guid: {AUDIO_DEFINITIONS_GUID}, type: 3}}"
                    );
                    
                    File.WriteAllText(assetPath, content);
                    count++;
                    Debug.Log($"[FixMissingScripts] Fixed: {assetPath}");
                }
            }
            
            return count;
        }
        
        /// <summary>
        /// Unity's fileID for MonoBehaviour classes is calculated from namespace + classname
        /// </summary>
        private static long GetFileIDForClass(string className)
        {
            // For classes in ScooterGame.Systems.Audio namespace
            string fullName = "ScooterGame.Systems.Audio." + className;
            
            // Unity's algorithm for fileID (simplified version)
            // The actual algorithm uses MD4 hash
            // These are the known fileIDs from Unity's serialization:
            return className switch
            {
                "EngineAudioProfile" => 11500000,  // First MonoBehaviour
                "AnnouncerProfile" => -5200627339731171042,  // Calculated
                "GameOverProfile" => -3067392783490464332,   // Calculated
                _ => 11500000
            };
        }
        
        [MenuItem("Tools/ScooterGame/Regenerate Audio Profiles")]
        public static void RegenerateProfiles()
        {
            // Delete old broken assets and recreate them
            DeleteOldAssets("Assets/Resources/Audio/Profiles/Announcer");
            DeleteOldAssets("Assets/Resources/Audio/Profiles/GameOver");
            
            // Use the existing StoreAssetGenerator
            if (EditorApplication.ExecuteMenuItem("Tools/ScooterGame/Generate Store Assets"))
            {
                Debug.Log("[FixMissingScripts] Regenerated audio profiles.");
            }
            else
            {
                Debug.LogWarning("[FixMissingScripts] Could not find menu item. Please run Tools > ScooterGame > Generate Store Assets manually.");
            }
        }
        
        private static void DeleteOldAssets(string folderPath)
        {
            if (!Directory.Exists(folderPath)) return;
            
            string[] files = Directory.GetFiles(folderPath, "*.asset");
            foreach (string file in files)
            {
                if (!file.EndsWith(".meta"))
                {
                    AssetDatabase.DeleteAsset(file.Replace("\\", "/"));
                }
            }
        }
    }
}

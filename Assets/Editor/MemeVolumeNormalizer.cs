using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace ScooterGame.Editor
{
    /// <summary>
    /// Tüm MemeData asset'lerinin AudioClip loudness'ını ölçer ve
    /// volumeMultiplier değerini otomatik normalize eder.
    /// Yüksek sesli kliplerin çarpanı düşürülür, düşük sesli kliplerin artırılır.
    /// </summary>
    public static class MemeVolumeNormalizer
    {
        [MenuItem("Tools/Meme/Ses Seviyelerini Normalize Et")]
        public static void NormalizeMemeVolumes()
        {
            // Tüm MemeData asset'lerini bul
            string[] guids = AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/Resources/Memes" });
            
            if (guids.Length == 0)
            {
                Debug.LogWarning("[MemeVolumeNormalizer] Resources/Memes klasöründe MemeData bulunamadı!");
                return;
            }

            // Klip RMS seviyelerini hesapla
            var memeEntries = new List<(ScriptableObject so, AudioClip clip, float rms)>();
            
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var so = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                if (so == null) continue;
                
                // MemeData olup olmadığını kontrol et
                var serialized = new SerializedObject(so);
                var clipProp = serialized.FindProperty("audioClip");
                var volProp = serialized.FindProperty("volumeMultiplier");
                
                if (clipProp == null || volProp == null) continue;
                
                AudioClip clip = clipProp.objectReferenceValue as AudioClip;
                if (clip == null) continue;
                
                float rms = CalculateRMS(clip);
                if (rms > 0f)
                {
                    memeEntries.Add((so, clip, rms));
                }
            }

            if (memeEntries.Count == 0)
            {
                Debug.LogWarning("[MemeVolumeNormalizer] Normalize edilecek AudioClip bulunamadı!");
                return;
            }

            // Ortalama RMS hesapla
            float totalRms = 0f;
            foreach (var entry in memeEntries)
            {
                totalRms += entry.rms;
            }
            float avgRms = totalRms / memeEntries.Count;

            // Her klip için multiplier hesapla
            int modified = 0;
            foreach (var entry in memeEntries)
            {
                float multiplier = Mathf.Clamp(avgRms / entry.rms, 0.1f, 3f);
                
                var serialized = new SerializedObject(entry.so);
                var volProp = serialized.FindProperty("volumeMultiplier");
                
                if (volProp != null)
                {
                    volProp.floatValue = Mathf.Round(multiplier * 100f) / 100f; // 2 ondalık
                    serialized.ApplyModifiedProperties();
                    EditorUtility.SetDirty(entry.so);
                    modified++;
                    
                    Debug.Log($"[MemeVolumeNormalizer] {entry.so.name}: RMS={entry.rms:F4}, Multiplier={multiplier:F2}");
                }
            }
            
            AssetDatabase.SaveAssets();
            Debug.Log($"[MemeVolumeNormalizer] {modified} meme normalize edildi. Ortalama RMS: {avgRms:F4}");
        }
        
        /// <summary>
        /// AudioClip'in RMS (Root Mean Square) değerini hesaplar.
        /// </summary>
        private static float CalculateRMS(AudioClip clip)
        {
            if (clip == null || clip.samples == 0) return 0f;
            
            float[] samples = new float[clip.samples * clip.channels];
            if (!clip.GetData(samples, 0)) return 0f;
            
            double sum = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                sum += samples[i] * samples[i];
            }
            
            return Mathf.Sqrt((float)(sum / samples.Length));
        }
    }
}

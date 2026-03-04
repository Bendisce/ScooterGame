using UnityEngine;

namespace ScooterGame
{
    /// <summary>
    /// Generates simple sine-wave placeholder sounds on demand.
    /// </summary>
    public static class SfxLibrary
    {
        private static AudioClip _powerupPickupClip;
        private static AudioClip _crashClip;

        public static AudioClip PowerupPickupClip => _powerupPickupClip ??= CreateTone("PowerupPickup", 820f, 0.18f);
        public static AudioClip CrashClip => _crashClip ??= CreateTone("CrashImpact", 280f, 0.28f);

        private static AudioClip CreateTone(string name, float frequency, float durationSeconds)
        {
            durationSeconds = Mathf.Max(0.05f, durationSeconds);

            const int sampleRate = 44100;
            int sampleCount = Mathf.Clamp(Mathf.CeilToInt(sampleRate * durationSeconds), 1, sampleRate * 4);
            float[] buffer = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float time = i / (float)sampleRate;
                float envelope = 1f - Mathf.Clamp01(time / durationSeconds);
                buffer[i] = Mathf.Sin(2f * Mathf.PI * frequency * time) * envelope * 0.55f;
            }

            AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(buffer, 0);
            clip.hideFlags = HideFlags.HideAndDontSave;
            return clip;
        }
    }
}

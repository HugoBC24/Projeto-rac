using UnityEngine;

namespace ProjectRac.Audio
{
    /// <summary>
    /// Persists and applies the global master volume across all scenes via AudioListener.volume + PlayerPrefs.
    /// </summary>
    public static class MasterVolumeSettings
    {
        private const string VolumePrefKey = "MasterVolume";
        private const float DefaultVolume = 1.0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySavedVolumeOnBoot()
        {
            AudioListener.volume = GetVolume();
        }

        public static float GetVolume()
        {
            return Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePrefKey, DefaultVolume));
        }

        public static void SetVolume(float volume)
        {
            float clamped = Mathf.Clamp01(volume);
            AudioListener.volume = clamped;
            PlayerPrefs.SetFloat(VolumePrefKey, clamped);
            PlayerPrefs.Save();
        }
    }
}

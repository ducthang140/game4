using UnityEngine;

namespace GridPuzzle
{
    /// <summary>Player options (sound, music, vibration), saved in PlayerPrefs.</summary>
    public static class GameSettings
    {
        const string SfxKey = "settings.sfx", MusicKey = "settings.music", VibrationKey = "settings.vibration";

        /// <summary>Raised whenever any option changes.</summary>
        public static event System.Action Changed;

        /// <summary>Sound effects volume, 0..1.</summary>
        public static float Sfx
        {
            get => PlayerPrefs.GetFloat(SfxKey, 1f);
            set { PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value)); Changed?.Invoke(); }
        }

        /// <summary>Background music volume, 0..1.</summary>
        public static float Music
        {
            get => PlayerPrefs.GetFloat(MusicKey, 0.7f);
            set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); Changed?.Invoke(); }
        }

        public static bool Vibration
        {
            get => PlayerPrefs.GetInt(VibrationKey, 1) == 1;
            set { PlayerPrefs.SetInt(VibrationKey, value ? 1 : 0); Changed?.Invoke(); }
        }

        public static void Save() => PlayerPrefs.Save();
    }
}

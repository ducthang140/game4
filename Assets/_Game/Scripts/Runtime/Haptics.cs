using UnityEngine;

namespace GridPuzzle
{
    /// <summary>
    /// Short vibrations, off when the player turns Vibration off in settings.
    /// Android gets graded pulses (VibrationEffect on API 26+). iOS only has Unity's single long buzz,
    /// so there it is kept for the stage clear; the light ticks need a native haptics plugin.
    /// </summary>
    public static class Haptics
    {
        /// <summary>Barely-there tick (each step, each cascade pop).</summary>
        public static void Tick() => Pulse(8, 50);
        /// <summary>Light tap (teleport, gadget, goal).</summary>
        public static void Light() => Pulse(15, 90);
        /// <summary>Firm bump (a blocked move).</summary>
        public static void Medium() => Pulse(30, 160);
        /// <summary>Stage clear.</summary>
        public static void Success()
        {
            if (!GameSettings.Vibration) return;
#if UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#else
            Pulse(45, 220);
#endif
        }

        static void Pulse(long ms, int amplitude)
        {
            if (!GameSettings.Vibration) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            Android(ms, amplitude);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vibrator;
        static AndroidJavaClass effect;
        static int sdk = -1;

        static void Android(long ms, int amplitude)
        {
            try
            {
                if (sdk < 0)
                {
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION")) sdk = version.GetStatic<int>("SDK_INT");
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                        vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    if (sdk >= 26) effect = new AndroidJavaClass("android.os.VibrationEffect");
                }
                if (vibrator == null) return;
                if (sdk >= 26)
                    using (var e = effect.CallStatic<AndroidJavaObject>("createOneShot", ms, Mathf.Clamp(amplitude, 1, 255)))
                        vibrator.Call("vibrate", e);
                else
                    vibrator.Call("vibrate", ms);
            }
            catch (System.Exception) { vibrator = null; } // no vibrator: stay silent
        }
#endif

#if UNITY_ANDROID || UNITY_IOS
        // Never called: referencing Handheld.Vibrate makes Unity add the VIBRATE permission to the Android manifest.
        static void KeepVibratePermission() => Handheld.Vibrate();
#endif
    }
}

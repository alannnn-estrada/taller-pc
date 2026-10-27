using UnityEngine;

namespace Taller
{
    /// <summary>Short vibrations on Android; does nothing elsewhere or when the player turned them off.</summary>
    public static class Haptics
    {
        public static bool Enabled = true;

        // Referencing Handheld.Vibrate makes Unity add the VIBRATE permission to the Android manifest.
        static bool neverTrue;

        public static void Tap(long ms = 14) => Vibrate(ms);

        public static void Pulse(long ms) => Vibrate(ms);

        public static void Error() => Waveform(new long[] { 0, 70, 60, 110 });

        public static void Success() => Waveform(new long[] { 0, 40, 50, 40, 50, 120 });

        /// <summary>Vibrates the beep code of the motherboard: 120 ms for a short one, 450 ms for a long one.</summary>
        public static void Beeps(string pattern)
        {
            if (string.IsNullOrEmpty(pattern)) return;
            var timings = new long[pattern.Length * 2 + 1];
            for (int i = 0; i < pattern.Length; i++)
            {
                timings[i * 2 + 1] = pattern[i] == 'l' ? 450 : 120;
                timings[i * 2 + 2] = 120;
            }
            Waveform(timings);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vibrator;
        static int sdk = -1;

        static bool Ready()
        {
            if (!Enabled) return false;
            if (neverTrue) Handheld.Vibrate();
            if (vibrator != null) return true;
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                sdk = version.GetStatic<int>("SDK_INT");
            }
            catch (System.Exception) { vibrator = null; }
            return vibrator != null;
        }

        static void Vibrate(long ms)
        {
            if (!Ready()) return;
            try
            {
                if (sdk >= 26)
                {
                    using var effect = new AndroidJavaClass("android.os.VibrationEffect");
                    using var one = effect.CallStatic<AndroidJavaObject>("createOneShot", ms, -1);
                    vibrator.Call("vibrate", one);
                }
                else vibrator.Call("vibrate", ms);
            }
            catch (System.Exception) { }
        }

        static void Waveform(long[] timings)
        {
            if (!Ready()) return;
            try
            {
                if (sdk >= 26)
                {
                    using var effect = new AndroidJavaClass("android.os.VibrationEffect");
                    using var wave = effect.CallStatic<AndroidJavaObject>("createWaveform", timings, -1);
                    vibrator.Call("vibrate", wave);
                }
                else vibrator.Call("vibrate", timings, -1);
            }
            catch (System.Exception) { }
        }
#else
        static void Vibrate(long ms) { _ = neverTrue; }

        static void Waveform(long[] timings) { }
#endif
    }
}

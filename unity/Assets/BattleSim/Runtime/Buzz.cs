using System;
using System.Collections.Generic;
using UnityEngine;

namespace BattleSim
{
    /// <summary>
    /// Blows one can feel: a short tap at the start of a battle and at an explosion, a longer one at the end. Handheld.Vibrate alone is too long
    /// for that (about half a second), so each system is asked in its own way: Android by milliseconds, an iPhone by the kind of tap (Plugins/iOS/BattleSimTap.mm).
    /// </summary>
    static class Buzz
    {
        const string Key = "battlesim-buzz"; const float Apart = .25f; // seconds: at most four a second
        static bool on, read; static float last = -9;

        public static bool On
        {
            get { if (!read) { read = true; on = PlayerPrefs.GetString(Key, "on") != "off"; } return on; }
            set { read = true; on = value; PlayerPrefs.SetString(Key, value ? "on" : "off"); PlayerPrefs.Save(); }
        }

        /// <summary>Whether this device can do it at all.</summary>
        public static bool Able
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                return Motor != null && Motor.Call<bool>("hasVibrator");
#elif UNITY_IOS && !UNITY_EDITOR
                return true; // an iPad has no engine for it; it simply stays still
#else
                return false;
#endif
            }
        }

        public static void Start() => Go(25);
        public static void Won() => Go(30, 60, 30);
        public static void Lost() => Go(90);
        public static void Sample() => Go(30);

        /// <summary>What is felt of the sounds heard just now.</summary>
        public static void Feel(List<string> cues)
        {
            foreach (var c in cues) if (c == "boom") { Go(18); return; } else if (c == "cometHit") { Go(12); return; }
        }

        /// <summary>So many milliseconds, or on, off, on.</summary>
        static void Go(params int[] ms)
        {
            if (!On || Time.unscaledTime - last < Apart && ms.Length == 1 && ms[0] < 30) return; last = Time.unscaledTime;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (Motor == null) return;
                if (Sdk < 26) { if (ms.Length == 1) Motor.Call("vibrate", (long)ms[0]); else Motor.Call("vibrate", new long[] { 0, ms[0], ms[1], ms[2] }, -1); return; }
                using (var kind = new AndroidJavaClass("android.os.VibrationEffect"))
                using (var effect = ms.Length == 1 ? kind.CallStatic<AndroidJavaObject>("createOneShot", (long)ms[0], -1) : kind.CallStatic<AndroidJavaObject>("createWaveform", new long[] { 0, ms[0], ms[1], ms[2] }, -1))
                    Motor.Call("vibrate", effect);
            }
            catch (Exception e) { Debug.LogWarning("no vibration: " + e.Message); motor = null; asked = true; }
#elif UNITY_IOS && !UNITY_EDITOR
            BattleSimTap(ms.Length > 1 ? 3 : ms[0] >= 90 ? 4 : ms[0] <= 15 ? 0 : ms[0] < 25 ? 1 : 2);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject motor; static bool asked; static int sdk;
        static int Sdk { get { if (sdk == 0) using (var v = new AndroidJavaClass("android.os.Build$VERSION")) sdk = v.GetStatic<int>("SDK_INT"); return sdk; } }
        static AndroidJavaObject Motor
        {
            get
            {
                if (asked) return motor; asked = true;
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) using (var act = player.GetStatic<AndroidJavaObject>("currentActivity")) motor = act.Call<AndroidJavaObject>("getSystemService", "vibrator");
                return motor;
            }
        }
        /// <summary>Never called: Unity adds the right to vibrate to the app's manifest when it sees this name in the code.</summary>
        [UnityEngine.Scripting.Preserve] static void Permission() => Handheld.Vibrate();
#elif UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void BattleSimTap(int kind);
#endif
    }
}

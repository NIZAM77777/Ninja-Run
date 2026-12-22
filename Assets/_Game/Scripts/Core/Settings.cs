using UnityEngine;

namespace LittleNinja
{
    /// <summary>Player preferences: volumes, screen shake, vibration. Saved on the device and applied straight away.</summary>
    public static class Settings
    {
        public static float Music
        {
            get { return PlayerPrefs.GetFloat("set.music", 0.7f); }
            set { PlayerPrefs.SetFloat("set.music", Mathf.Clamp01(value)); Apply(); }
        }

        public static float Sound
        {
            get { return PlayerPrefs.GetFloat("set.sound", 0.9f); }
            set { PlayerPrefs.SetFloat("set.sound", Mathf.Clamp01(value)); Apply(); }
        }

        public static bool Shake
        {
            get { return PlayerPrefs.GetInt("set.shake", 1) != 0; }
            set { PlayerPrefs.SetInt("set.shake", value ? 1 : 0); Apply(); }
        }

        public static bool Vibration
        {
            get { return PlayerPrefs.GetInt("set.vibrate", 1) != 0; }
            set { PlayerPrefs.SetInt("set.vibrate", value ? 1 : 0); }
        }

        /// <summary>Red blood when blows land. Off: the same splashes in dark ink, for younger players.</summary>
        public static bool Blood
        {
            get { return PlayerPrefs.GetInt("set.blood", 1) != 0; }
            set { PlayerPrefs.SetInt("set.blood", value ? 1 : 0); }
        }

        /// <summary>Size of the on-screen stick and buttons, as a multiple of their normal size. Kept within sensible limits.</summary>
        public const float ControlMin = 0.7f, ControlMax = 1.4f;
        public static float ControlScale
        {
            get { return Mathf.Clamp(PlayerPrefs.GetFloat("set.controls", 1f), ControlMin, ControlMax); }
            set
            {
                PlayerPrefs.SetFloat("set.controls", Mathf.Clamp(value, ControlMin, ControlMax));
                if (TouchControls.Live != null) TouchControls.Live.ApplyScale();
            }
        }

        public static void Apply()
        {
            Sfx.MusicVolume = Music * 0.8f;
            Sfx.SfxVolume = Sound;
            Sfx.Refresh();
            if (CameraRig.I != null) CameraRig.I.shakeScale = Shake ? 1f : 0f;
        }

        public static void Save() { PlayerPrefs.Save(); }

        /// <summary>Short buzz on phones (hard hits, getting hurt). Does nothing on PC or when switched off.</summary>
        public static void Buzz(int milliseconds)
        {
            if (!Vibration || !Application.isMobilePlatform) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                    if (vibrator != null) vibrator.Call("vibrate", (long)milliseconds);
            }
            catch (System.Exception) { }
#endif
            if (milliseconds < 0) Handheld.Vibrate();      // never runs; its presence makes Unity add the vibrate permission
        }
    }
}

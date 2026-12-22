using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace LittleNinja
{
    /// <summary>In-game pause: freezes the action, quietens the music, offers resume, settings and the way back to the title.</summary>
    public static class PauseMenu
    {
        public static bool Paused { get; private set; }
        static GameObject _root;
        static RectTransform _overlay;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Paused = false; _root = null; _overlay = null; }

        /// <summary>The pause key or the phone's back button: open, step back out of a sub-screen, or resume.</summary>
        public static void Back()
        {
            if (!Paused) Pause();
            else if (Panels.Count > 1) Panels.Back();
            else Resume();
        }

        public static void Pause()
        {
            var g = GameRoot.I;
            if (Paused || g == null || g.player == null || !g.player.controlEnabled) return;      // not during story scenes
            Paused = true;
            Time.timeScale = 0f;
            Sfx.Play("ui_click", 0.9f, 0f);
            Sfx.FadeMusic(0.35f, 0.25f);
            var canvas = UiKit.Canvas("PauseMenu", 60, new Vector2(1513f, 851f), false);
            _root = canvas.gameObject;
            _overlay = UiKit.Fill(UiKit.Rect("Overlay", canvas.transform));
            Panels.Paused(_overlay, Resume, () => Panels.Settings(_overlay), () => g.StartCoroutine(Leave()));
        }

        public static void Resume()
        {
            if (!Paused) return;
            Paused = false;
            Time.timeScale = 1f;
            Settings.Save();
            Sfx.FadeMusic(1f, 0.3f);
            if (_root != null) Object.Destroy(_root);
            _root = null;
        }

        static IEnumerator Leave()
        {
            var fade = UiKit.Img("Fade", _root.transform, null, Color.clear, true);
            UiKit.Fill(fade.rectTransform);
            Sfx.FadeMusic(0f, 0.3f);
            for (float t = 0f; t < 0.32f; t += Time.unscaledDeltaTime) { fade.color = new Color(0f, 0f, 0f, t / 0.32f); yield return null; }
            fade.color = Color.black;
            Paused = false;
            GameRoot.ToMainMenu();
        }

        /// <summary>Drop the pause screen without touching the game clock (used when the level is torn down).</summary>
        public static void Close()
        {
            Paused = false;
            if (_root != null) Object.Destroy(_root);
            _root = null;
        }
    }
}

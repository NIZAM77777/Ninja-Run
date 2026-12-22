using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace LittleNinja
{
    /// <summary>
    /// The title screen, laid out exactly like the menu painting (Resources/UI): the painting is the backdrop and the
    /// four buttons are cut from it, so at rest every pixel sits where it was painted. Positions are in the painting's
    /// own pixels (1847 x 851); the whole stage scales up until it covers the screen.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        public static MainMenu I { get; private set; }
        const float W = 1847f, H = 851f;

        Action _onPlay;
        RectTransform _stage, _overlay;
        Image _fade, _glow;
        UiButton[] _buttons;
        int _sel = -1, _pick, _pickStage = 1;
        bool _busy;
        float _clock;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { I = null; }

        public static MainMenu Show(Action onPlay)
        {
            var canvas = UiKit.Canvas("MainMenu", 50, new Vector2(W, H), true);
            var m = canvas.gameObject.AddComponent<MainMenu>();
            m._onPlay = onPlay;
            m.Build(canvas);
            I = m;
            return m;
        }

        /// <summary>Place something by its rectangle in the painting (x, y from the top-left corner).</summary>
        static RectTransform Place(RectTransform rt, float x, float y, float w, float h)
        {
            return UiKit.At(rt, x + w * 0.5f - W * 0.5f, H * 0.5f - (y + h * 0.5f), w, h);
        }

        UiButton Button(string art, float x, float y, float w, float h, Action click, string sound)
        {
            var img = UiKit.Img(art, _stage, UiKit.Art("btn_" + art), Color.white, true);
            Place(img.rectTransform, x, y, w, h);
            var b = img.gameObject.AddComponent<UiButton>();
            b.onClick = click; b.sound = sound;
            return b;
        }

        void Build(Canvas canvas)
        {
            _stage = UiKit.At(UiKit.Rect("Stage", canvas.transform), 0f, 0f, W, H);
            var art = UiKit.Art("menu_bg");
            var bg = UiKit.Img("Background", _stage, art, art != null ? Color.white : UiKit.Ink, true);
            UiKit.Fill(bg.rectTransform);
            MenuLeaves.Create(_stage, W, H);

            _glow = UiKit.Img("PlayGlow", _stage, UiKit.Art("btn_play"), new Color(1f, 0.7f, 0.55f, 0f));
            Place(_glow.rectTransform, 670f, 310f, 533f, 131f);
            _buttons = new[]
            {
                Button("play", 670f, 310f, 533f, 131f, Play, "ui_confirm"),
                Button("settings", 728f, 432f, 415f, 84f, () => Panels.Settings(_overlay), "ui_click"),
                Button("store", 730f, 514f, 413f, 83f, () => Panels.Store(_overlay), "ui_click"),
                Button("exit", 731f, 596f, 409f, 83f, AskExit, "ui_click"),
            };

            _overlay = UiKit.Fill(UiKit.Rect("Overlay", canvas.transform));
            _fade = UiKit.Img("Fade", canvas.transform, null, Color.black, true);
            UiKit.Fill(_fade.rectTransform);

            Sfx.Music("music_hometown", 0.84f);      // the home theme, slower and lower, as the title music
            StartCoroutine(Intro());
        }

        IEnumerator Intro()
        {
            _busy = true;
            foreach (var b in _buttons) { b.alpha = 0f; b.slide = new Vector2(90f, 0f); b.interactable = false; }
            for (float t = 0f; t < 0.45f; t += Time.unscaledDeltaTime) { _fade.color = new Color(0f, 0f, 0f, 1f - t / 0.45f); yield return null; }
            _fade.color = Color.clear; _fade.raycastTarget = false;

            // the buttons arrive one after another
            const float dur = 0.34f, gap = 0.075f;
            float total = dur + gap * (_buttons.Length - 1);
            for (float t = 0f; t < total; t += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < _buttons.Length; i++)
                {
                    float u = Mathf.Clamp01((t - gap * i) / dur);
                    _buttons[i].alpha = Mathf.Clamp01(u * 2.2f);
                    _buttons[i].slide = new Vector2(90f * (1f - PoseClip.Apply(Ease.OutBack, u)), 0f);
                }
                yield return null;
            }
            foreach (var b in _buttons) { b.alpha = 1f; b.slide = Vector2.zero; b.interactable = true; }
            _busy = false;
        }

        void Update()
        {
            _clock += Time.unscaledDeltaTime;
            // PLAY glows slowly, like embers
            float p = 0.5f + 0.5f * Mathf.Sin(_clock * 2.6f);
            var play = (RectTransform)_buttons[0].transform;
            _glow.color = new Color(1f, 0.72f, 0.55f, (0.10f + 0.32f * p) * _buttons[0].alpha);
            _glow.rectTransform.anchoredPosition = play.anchoredPosition;
            _glow.rectTransform.localScale = play.localScale * (1.04f + 0.035f * p);
            if (_busy) return;

            bool back = MenuInput.Back;
            if (Panels.AnyOpen) { if (back) Panels.Back(); return; }
            if (back) { AskExit(); return; }

            int move = -MenuInput.StepY;          // down the list is the next button
            if (move != 0)
            {
                _sel = _sel < 0 ? 0 : (_sel + move + _buttons.Length) % _buttons.Length;
                for (int i = 0; i < _buttons.Length; i++) _buttons[i].selected = i == _sel;
                Sfx.Play("ui_hover", 0.4f, 0f);
            }
            bool submit = MenuInput.Submit;
            if (submit) _buttons[_sel < 0 ? 0 : _sel].Click();
        }

        public void Click(int index) { if (!_busy && index >= 0 && index < _buttons.Length) _buttons[index].Click(); }

        void AskExit() { Panels.Confirm(_overlay, "LEAVE THE GAME?", "EXIT", Quit); }

        static void Quit()
        {
            Settings.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Play()
        {
            if (_busy) return;
            WorldSelect.Open(_overlay, Go);      // choose your path
        }

        /// <summary>Start a world at the stage reached in it (automated tests).</summary>
        public void Pick(int world) { Go(world, Progress.NextStage(world)); }
        public void Pick(int world, int stage) { Go(world, stage); }

        /// <summary>Open the store on one of its sections (automated tests).</summary>
        public void OpenStore(int tab) { Panels.Store(_overlay, tab); }

        /// <summary>Straight to the stage map of a world: where the player lands after a stage.</summary>
        public void OpenMap(int world)
        {
            WorldSelect.Open(_overlay, Go, world);
            StageSelect.Open(_overlay, world, s => Go(world, s));
        }

        void Go(int world, int stage)
        {
            if (_busy) return;
            _pick = world; _pickStage = stage;
            StartCoroutine(Leave());
        }

        IEnumerator Leave()
        {
            _busy = true;
            foreach (var b in _buttons) b.interactable = false;
            _fade.raycastTarget = true;
            Sfx.FadeMusic(0f, 0.4f);
            for (float t = 0f; t < 0.42f; t += Time.unscaledDeltaTime) { _fade.color = new Color(0f, 0f, 0f, t / 0.42f); yield return null; }
            _fade.color = Color.black;
            if (_pick != GameRoot.Level || _pickStage != GameRoot.Stage || GameRoot.NeedsRebuild) { I = null; GameRoot.StartStage(_pick, _pickStage); yield break; }      // a different stage or a new skin: build it fresh
            _stage.gameObject.SetActive(false);
            _overlay.gameObject.SetActive(false);
            I = null;
            if (_onPlay != null) _onPlay();
            yield return null;
            for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime) { _fade.color = new Color(0f, 0f, 0f, 1f - t / 0.5f); yield return null; }
            Destroy(gameObject);
        }

        /// <summary>Go straight into the game with no fades (automated tests).</summary>
        public void Skip()
        {
            I = null;
            if (_onPlay != null) _onPlay();
            Destroy(gameObject);
        }
    }

    /// <summary>Red leaves drifting across the title screen.</summary>
    public class MenuLeaves : MonoBehaviour
    {
        struct Leaf { public RectTransform rt; public Vector2 vel; public float phase, spin, size; }
        Leaf[] _leaves;
        float _w, _h;

        public static void Create(RectTransform stage, float w, float h, int count = 14)
        {
            var root = UiKit.Fill(UiKit.Rect("Leaves", stage));
            var m = root.gameObject.AddComponent<MenuLeaves>();
            m._w = w; m._h = h;
            Color[] tints = { new Color(0.85f, 0.10f, 0.10f, 0.95f), new Color(0.96f, 0.28f, 0.12f, 0.95f), new Color(0.62f, 0.06f, 0.10f, 0.95f) };
            m._leaves = new Leaf[count];
            for (int i = 0; i < count; i++)
            {
                m._leaves[i].rt = UiKit.Img("Leaf", root, UiKit.Leaf, tints[i % tints.Length]).rectTransform;
                m.Respawn(ref m._leaves[i], true);
            }
        }

        void Respawn(ref Leaf l, bool anywhere)
        {
            float x = UnityEngine.Random.Range(-_w * 0.5f, _w * 0.75f);
            float y = anywhere ? UnityEngine.Random.Range(-_h * 0.5f, _h * 0.5f) : _h * 0.5f + UnityEngine.Random.Range(10f, 120f);
            l.rt.anchoredPosition = new Vector2(x, y);
            l.vel = new Vector2(UnityEngine.Random.Range(-150f, -50f), UnityEngine.Random.Range(-115f, -55f));
            l.phase = UnityEngine.Random.Range(0f, 6.28f);
            l.spin = UnityEngine.Random.Range(-130f, 130f);
            l.size = UnityEngine.Random.Range(13f, 26f);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f), t = Time.unscaledTime;
            for (int i = 0; i < _leaves.Length; i++)
            {
                var l = _leaves[i];
                var p = l.rt.anchoredPosition;
                p.x += (l.vel.x + Mathf.Sin(t * 1.7f + l.phase) * 70f) * dt;
                p.y += (l.vel.y + Mathf.Cos(t * 2.3f + l.phase) * 30f) * dt;
                l.rt.anchoredPosition = p;
                l.rt.localRotation = Quaternion.Euler(0f, 0f, l.spin * t * 0.5f + l.phase * 57f);
                l.rt.sizeDelta = new Vector2(l.size * 1.9f, l.size * Mathf.Abs(Mathf.Cos(t * 2.6f + l.phase)) + 2f);
                if (p.y < -_h * 0.5f - 40f || p.x < -_w * 0.5f - 60f) Respawn(ref _leaves[i], false);
            }
        }
    }
}

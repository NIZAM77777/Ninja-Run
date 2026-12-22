using UnityEngine;
using UnityEngine.UI;

namespace LittleNinja
{
    /// <summary>
    /// The screen during play. Top left: the hero's portrait, health (red), how far through the world he is (gold) and the
    /// world number. Top right: coins, diamonds and the gear that pauses. Also the boss bar, the world's name as it opens,
    /// the cinematic bars and captions of the story scenes, and the phone controls. Scales from a 1920x1080 reference.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        public static Hud I { get; private set; }
        const float HealthW = 400f, ProgressW = 300f, BossW = 700f;

        RectTransform _top, _bottom, _health, _lag, _progress, _bossFill;
        Text _caption, _coins, _gems, _banner, _bossName, _level;
        GameObject _boss;
        Image _fadeImg;
        CanvasGroup _corners;
        float _bar, _barTarget, _alpha, _alphaTarget, _bannerT, _fade, _hp = 1f, _hpLag = 1f, _prog, _progShown;

        public void SetHealth(float v) { _hp = Mathf.Clamp01(v); if (_health != null) _health.sizeDelta = new Vector2(Mathf.Max(20f, HealthW * _hp) * (_hp > 0f ? 1f : 0f), 22f); }
        /// <summary>How far through the world the hero is, 0 at the start to 1 at the gate.</summary>
        public void SetProgress(float v) { _prog = Mathf.Clamp01(v); }
        string _stageText = "STAGE 1-1"; int _foes = -1;
        public void SetStage(int world, int stage) { _stageText = "STAGE " + world + "-" + stage; _foes = -1; if (_level != null) _level.text = _stageText; }
        /// <summary>How many enemies still stand between him and the gate (0: the gate is open).</summary>
        public void SetFoes(int left)
        {
            if (left == _foes || _level == null) return;
            _foes = left;
            _level.text = _stageText + (left > 0 ? "     " + left + (left == 1 ? " ENEMY LEFT" : " ENEMIES LEFT") : "     GATE OPEN");
        }
        public void SetCoins(int n) { if (_coins != null) _coins.text = n.ToString("N0"); }
        public void SetDiamonds(int n) { if (_gems != null) _gems.text = n.ToString("N0"); }
        public void Banner(string text) { _banner.text = text; _bannerT = 3.4f; }
        public void FadeIn() { _fade = 1f; }

        /// <summary>Show the boss bar (name and health 0..1); a null name hides it.</summary>
        public void Boss(string name, float fraction)
        {
            bool show = !string.IsNullOrEmpty(name);
            _boss.SetActive(show);
            if (!show) return;
            _bossName.text = name;
            _bossFill.sizeDelta = new Vector2(BossW * Mathf.Clamp01(fraction), 16f);
        }

        static RectTransform Top(RectTransform rt, float ax, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(ax, 1f); rt.pivot = new Vector2(ax, 0.5f);
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>A bar that grows from its left end: dark backing, then the fill.</summary>
        static RectTransform Gauge(Transform parent, float x, float y, float w, float h, Color c, out RectTransform lag)
        {
            Top(UiKit.Img("Back", parent, UiKit.Slant, new Color(0.02f, 0.02f, 0.04f, 0.72f)).rectTransform, 0f, x - 5f, y, w + 10f, h + 8f);
            lag = Top(UiKit.Img("Lag", parent, UiKit.Slant, new Color(1f, 1f, 1f, 0.55f)).rectTransform, 0f, x, y, w, h);
            return Top(UiKit.Img("Fill", parent, UiKit.Slant, c).rectTransform, 0f, x, y, w, h);
        }

        /// <summary>The hero's face in a ring, in the colours of the skin he wears.</summary>
        static void Portrait(Transform parent, float x, float y)
        {
            var skin = Skins.All[Progress.Skin];
            var root = UiKit.Pin(UiKit.Rect("Portrait", parent), 0f, 1f, x, y, 124f, 124f);
            UiKit.Fill(UiKit.Img("Disc", root, UiKit.Dot, Color.Lerp(Color.Lerp(skin.rim, skin.scarf, 0.5f), new Color(0.10f, 0.08f, 0.13f), 0.55f)).rectTransform);
            // the scarf's tails fly out behind the head
            var tail = UiKit.At(UiKit.Img("Tail", root, UiKit.Pill, skin.scarf).rectTransform, -34f, 16f, 46f, 13f); tail.localRotation = Quaternion.Euler(0f, 0f, -24f);
            var tail2 = UiKit.At(UiKit.Img("Tail", root, UiKit.Pill, skin.scarf * 0.8f).rectTransform, -37f, 2f, 38f, 11f); tail2.localRotation = Quaternion.Euler(0f, 0f, -4f);
            Color body = skin.body.grayscale > 0.5f ? skin.body : Color.Lerp(skin.body, Color.black, 0.3f);
            UiKit.At(UiKit.Img("Head", root, UiKit.Dot, body).rectTransform, 5f, -5f, 78f, 78f);
            var band = UiKit.At(UiKit.Img("Band", root, UiKit.Pill, skin.scarf).rectTransform, 4f, 11f, 80f, 15f); band.localRotation = Quaternion.Euler(0f, 0f, -7f);
            var eye = UiKit.At(UiKit.Img("Eye", root, UiKit.Pill, skin.eye).rectTransform, 18f, -8f, 27f, 10f); eye.localRotation = Quaternion.Euler(0f, 0f, 16f);
            var eye2 = UiKit.At(UiKit.Img("Eye", root, UiKit.Pill, skin.eye).rectTransform, -8f, -11f, 17f, 8f); eye2.localRotation = Quaternion.Euler(0f, 0f, -14f);
            UiKit.At(UiKit.Img("Ring", root, UiKit.Hoop, new Color(skin.scarf.r, skin.scarf.g, skin.scarf.b, 1f)).rectTransform, 0f, 0f, 134f, 134f);
        }

        /// <summary>A dark capsule with a picture and a number: coins, diamonds.</summary>
        static Text Purse(Transform parent, float x, float w, int icon, Color tint)
        {
            var pill = UiKit.Img("Purse", parent, UiKit.Pill, new Color(0.03f, 0.03f, 0.06f, 0.74f));
            UiKit.Pin(pill.rectTransform, 1f, 1f, x, -64f, w, 56f);
            UiKit.IconImg(pill.transform, icon, tint, -w * 0.5f + 34f, 0f, 40f);
            var t = UiKit.Label("Amount", pill.transform, "0", 30, new Color(1f, 0.96f, 0.86f), TextAnchor.MiddleLeft);
            UiKit.At(t.rectTransform, 30f, 0f, w - 84f, 44f);
            return t;
        }

        public static Hud Create()
        {
            var go = new GameObject("HUD");
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            UiKit.EnsureEventSystem();
            var hud = go.AddComponent<Hud>();
            I = hud;

            // ---- the corners, inside the safe area; they step aside during story scenes
            var safe = UiKit.SafeArea(go.transform);
            safe.name = "Corners";
            hud._corners = safe.gameObject.AddComponent<CanvasGroup>();
            Portrait(safe, 88f, -88f);
            hud._health = Gauge(safe, 162f, -62f, HealthW, 22f, new Color(0.92f, 0.13f, 0.15f), out hud._lag);
            RectTransform none;
            hud._progress = Gauge(safe, 156f, -96f, ProgressW, 10f, new Color(1f, 0.80f, 0.22f), out none);
            none.gameObject.SetActive(false);
            hud._level = UiKit.Label("Level", safe, "STAGE 1-1", 28, new Color(1f, 0.97f, 0.92f), TextAnchor.MiddleLeft);
            Top(hud._level.rectTransform, 0f, 158f, -130f, 640f, 40f);
            var sh = hud._level.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, 0.7f); sh.effectDistance = new Vector2(1.5f, -2f);

            var gear = UiKit.Img("Gear", safe, UiKit.Dot, new Color(0.03f, 0.03f, 0.06f, 0.74f), true);
            UiKit.Pin(gear.rectTransform, 1f, 1f, -68f, -64f, 84f, 84f);
            UiKit.Fill(UiKit.Img("Ring", gear.transform, UiKit.Hoop, new Color(1f, 1f, 1f, 0.75f)).rectTransform);
            UiKit.IconImg(gear.transform, UiKit.IconGear, new Color(1f, 1f, 1f, 0.95f), 0f, 0f, 46f);
            var gb = gear.gameObject.AddComponent<UiButton>(); gb.onClick = PauseMenu.Pause; gb.tint = gear.color; gb.sound = null;
            hud._gems = Purse(safe, -232f, 196f, UiKit.IconDiamond, new Color(1f, 0.26f, 0.32f));
            hud._coins = Purse(safe, -452f, 216f, UiKit.IconCoin, new Color(1f, 0.80f, 0.22f));

            // world name, shown for a moment when the fighting starts
            hud._banner = UiKit.Label("Banner", go.transform, "", 44, new Color(1f, 1f, 1f, 0f));
            Top(hud._banner.rectTransform, 0.5f, 0f, -200f, 1400f, 60f);
            var bs = hud._banner.gameObject.AddComponent<Shadow>(); bs.effectColor = new Color(0f, 0f, 0f, 0.6f); bs.effectDistance = new Vector2(2f, -2f);
            // boss bar
            var boss = UiKit.Rect("Boss", go.transform);
            Top(boss, 0.5f, 0f, -70f, BossW + 20f, 70f);
            hud._boss = boss.gameObject;
            hud._bossName = UiKit.Label("Name", boss, "", 26, Color.white);
            UiKit.At(hud._bossName.rectTransform, 0f, 20f, BossW, 32f);
            UiKit.At(UiKit.Img("Back", boss, null, new Color(0f, 0f, 0f, 0.8f)).rectTransform, 0f, -10f, BossW + 8f, 24f);
            var fill = UiKit.Img("Fill", boss, null, new Color(0.92f, 0.14f, 0.14f)).rectTransform;
            fill.anchorMin = fill.anchorMax = new Vector2(0.5f, 0.5f); fill.pivot = new Vector2(0f, 0.5f);
            fill.anchoredPosition = new Vector2(-BossW * 0.5f, -10f); fill.sizeDelta = new Vector2(BossW, 16f);
            hud._bossFill = fill;
            boss.gameObject.SetActive(false);

            // ---- story scenes: black bars and a caption
            hud._top = Bar(go.transform, true);
            hud._bottom = Bar(go.transform, false);
            var cap = UiKit.Label("Caption", go.transform, "", 46, new Color(1f, 1f, 1f, 0f), TextAnchor.MiddleCenter, FontStyle.Italic);
            cap.horizontalOverflow = HorizontalWrapMode.Wrap;
            var rt = cap.rectTransform;
            rt.anchorMin = new Vector2(0.1f, 0f); rt.anchorMax = new Vector2(0.9f, 0f); rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 24f); rt.sizeDelta = new Vector2(0f, 100f);
            hud._caption = cap;
            var cs = cap.gameObject.AddComponent<Shadow>(); cs.effectColor = new Color(0f, 0f, 0f, 0.8f); cs.effectDistance = new Vector2(2f, -2f);

            // phone controls; also shown in the editor so the layout can be checked with the mouse
            if (Application.isMobilePlatform || Application.isEditor) TouchControls.Create(canvas);
            // curtain for fading in after a reload
            hud._fadeImg = UiKit.Img("Fade", go.transform, null, new Color(0f, 0f, 0f, 0f));
            UiKit.Fill(hud._fadeImg.rectTransform);
            hud.SetCoins(Progress.Coins); hud.SetDiamonds(Progress.Diamonds); hud.SetStage(Mathf.Max(1, GameRoot.Level), Mathf.Max(1, GameRoot.Stage));
            return hud;
        }

        static RectTransform Bar(Transform parent, bool top)
        {
            var img = UiKit.Img(top ? "BarTop" : "BarBottom", parent, null, Color.black);
            var rt = img.rectTransform;
            float y = top ? 1f : 0f;
            rt.anchorMin = new Vector2(0f, y); rt.anchorMax = new Vector2(1f, y); rt.pivot = new Vector2(0.5f, y);
            rt.anchoredPosition = Vector2.zero; rt.sizeDelta = Vector2.zero;
            return rt;
        }

        public void Letterbox(bool on) { _barTarget = on ? 140f : 0f; }

        public void Caption(string text)
        {
            if (!string.IsNullOrEmpty(text))
            {
                _caption.text = text;
                // story lines sit on the lower black bar; advice during play goes up under the stage name, clear of the stick and the buttons
                var rt = _caption.rectTransform;
                if (_barTarget > 0f)
                {
                    rt.anchorMin = new Vector2(0.1f, 0f); rt.anchorMax = new Vector2(0.9f, 0f); rt.pivot = new Vector2(0.5f, 0f);
                    rt.anchoredPosition = new Vector2(0f, 24f); rt.sizeDelta = new Vector2(0f, 100f);
                    _caption.fontSize = 46;
                }
                else
                {
                    rt.anchorMin = new Vector2(0.2f, 1f); rt.anchorMax = new Vector2(0.8f, 1f); rt.pivot = new Vector2(0.5f, 1f);
                    rt.anchoredPosition = new Vector2(0f, -268f); rt.sizeDelta = new Vector2(0f, 110f);
                    _caption.fontSize = 40;
                }
            }
            _alphaTarget = string.IsNullOrEmpty(text) ? 0f : 1f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _bar = Mathf.MoveTowards(_bar, _barTarget, 420f * dt);
            _top.sizeDelta = new Vector2(0f, _bar);
            _bottom.sizeDelta = new Vector2(0f, _bar);
            _corners.alpha = Mathf.MoveTowards(_corners.alpha, _barTarget > 0f ? 0f : 1f, dt * 4f);
            _alpha = Mathf.MoveTowards(_alpha, _alphaTarget, 3f * dt);
            _caption.color = new Color(1f, 1f, 1f, _alpha);
            _bannerT -= dt;
            _banner.color = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Min(_bannerT, 3.4f - _bannerT) * 2.5f));
            if (_fade > 0f) { _fade = Mathf.Max(0f, _fade - dt * 2.2f); _fadeImg.color = new Color(0f, 0f, 0f, _fade); }
            // the pale bar shows what the last blow cost, then drains away
            _hpLag = _hpLag < _hp ? _hp : Mathf.MoveTowards(_hpLag, _hp, dt * 0.45f);
            _lag.sizeDelta = new Vector2(_hpLag > _hp + 0.002f ? Mathf.Max(20f, HealthW * _hpLag) : 0f, 22f);
            _progShown = Mathf.MoveTowards(_progShown, _prog, dt * 0.6f);
            _progress.sizeDelta = new Vector2(_progShown > 0.01f ? Mathf.Max(20f, ProgressW * _progShown) : 0f, 10f);
        }
    }
}

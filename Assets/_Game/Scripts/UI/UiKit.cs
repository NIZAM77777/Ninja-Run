using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LittleNinja
{
    /// <summary>Building blocks for the menus: canvases, images, labels, and a few shapes drawn in code.</summary>
    public static class UiKit
    {
        public static readonly Color Red = new Color(0.90f, 0.11f, 0.10f), Ink = new Color(0.075f, 0.065f, 0.09f), Paper = new Color(1f, 0.95f, 0.93f);

        static Font _font;
        static Sprite _panel, _pill, _dot, _leaf, _ring, _hoop, _fade, _frame, _slant, _fist, _throw;
        static readonly Sprite[] Icons = new Sprite[16];
        static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _font = null; _panel = null; _pill = null; _dot = null; _leaf = null; _ring = null; _hoop = null; _fade = null; _frame = null; _slant = null; _fist = null; _throw = null; Sprites.Clear(); for (int i = 0; i < Icons.Length; i++) Icons[i] = null; }

        public static Font Font { get { if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); return _font; } }

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            var system = es.GetComponent<EventSystem>();
            system.sendNavigationEvents = false;                                // the menus read keys and the pad themselves
            // how far a finger may wander and still be a tap: about two millimetres, whatever the screen (the default is ten pixels,
            // next to nothing on a phone, so taps on the world cards were being taken for swipes)
            float dpi = Screen.dpi;
            system.pixelDragThreshold = Mathf.Max(10, Mathf.RoundToInt(dpi > 1f ? dpi * 0.08f : Screen.height * 0.015f));
            UnityEngine.Object.DontDestroyOnLoad(es);
        }

        /// <summary>A picture from Resources/UI as a sprite (cached). Null if it is missing.</summary>
        public static Sprite Art(string name)
        {
            if (Sprites.TryGetValue(name, out var s) && s != null) return s;
            var t = Resources.Load<Texture2D>("UI/" + name);
            if (t == null)
            {
                // big paintings are kept as JPEG data (a third of the size of a phone texture) and opened when first shown
                var data = Resources.Load<TextAsset>("UI/" + name);
                if (data == null) return null;
                t = new Texture2D(2, 2, TextureFormat.RGB24, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                t.LoadImage(data.bytes, true);
                Resources.UnloadAsset(data);
            }
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            Sprites[name] = s;
            return s;
        }

        // the icon sheet (Resources/UI/icons): white shapes, four to a row, tinted where they are used
        public const int IconSword = 0, IconKick = 1, IconJump = 2, IconDash = 3, IconSlide = 4, IconGun = 5, IconGear = 6, IconCoin = 7,
                         IconDiamond = 8, IconLock = 9, IconStar = 10, IconLeft = 11, IconPlay = 12, IconBack = 13, IconTorii = 14, IconAdvert = 15;

        public static Sprite Icon(int index)
        {
            if (Icons[index] != null) return Icons[index];
            var t = Resources.Load<Texture2D>("UI/icons");
            if (t == null) return Dot;
            float cell = t.width / 4f;
            Icons[index] = Sprite.Create(t, new Rect((index % 4) * cell, t.height - (index / 4 + 1) * cell, cell, cell), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            return Icons[index];
        }

        /// <summary>A round button face: soft dark disc inside a bright rim.</summary>
        public static Sprite Ring
        {
            get
            {
                if (_ring == null) _ring = Draw(128, 0, (x, y) =>
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(64f, 64f));
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(d - 58f) / 3.2f), inside = Mathf.Clamp01(58f - d);
                    return new Color(1f, 1f, 1f, Mathf.Max(rim, inside * 0.30f));
                });
                return _ring;
            }
        }

        /// <summary>Just the bright rim of a round button, empty inside.</summary>
        public static Sprite Hoop
        {
            get
            {
                if (_hoop == null) _hoop = Draw(128, 0, (x, y) =>
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(64f, 64f));
                    return new Color(1f, 1f, 1f, Mathf.Clamp01(1f - Mathf.Abs(d - 58.5f) / 3.4f));
                });
                return _hoop;
            }
        }

        /// <summary>White that fades from nothing at the top to solid at the bottom (stretch it for mist, shade, vignettes).</summary>
        public static Sprite Fade
        {
            get
            {
                if (_fade == null) _fade = Draw(32, 0, (x, y) => { float k = 1f - y / 32f; return new Color(1f, 1f, 1f, k * k * (3f - 2f * k)); });
                return _fade;
            }
        }

        /// <summary>An empty picture frame: pale line with rounded corners, stretchable.</summary>
        public static Sprite Frame
        {
            get
            {
                if (_frame != null) return _frame;
                const int n = 64; const float r = 10f;
                _frame = Draw(n, 24, (x, y) =>
                {
                    float qx = Mathf.Abs(x - n * 0.5f) - (n * 0.5f - r - 1f), qy = Mathf.Abs(y - n * 0.5f) - (n * 0.5f - r - 1f);
                    float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                    float line = Mathf.Clamp01(1f - Mathf.Abs(d + 1.8f) / 1.6f), outside = Mathf.Clamp01(d + 0.5f);
                    return new Color(1f, 1f, 1f, Mathf.Max(line, 0f) * (1f - outside));
                });
                return _frame;
            }
        }

        /// <summary>A bar with slanted ends, leaning to the right (stretchable): the health and progress bars.</summary>
        public static Sprite Slant
        {
            get
            {
                if (_slant != null) return _slant;
                const int w = 48, h = 16; const float lean = 7f;
                var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float off = (y + 0.5f) / h * lean, px = x + 0.5f;
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(px - off) * Mathf.Clamp01(w - lean + off - px)));
                    }
                t.Apply();
                _slant = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(10f, 0f, 10f, 0f));
                return _slant;
            }
        }

        /// <summary>A closed fist, for the hit button before the hero has a sword.</summary>
        public static Sprite Fist
        {
            get
            {
                if (_fist == null) _fist = Draw(96, 0, (x, y) =>
                {
                    float Box(float cx, float cy, float hx, float hy, float r)
                    {
                        float qx = Mathf.Abs(x - cx) - (hx - r), qy = Mathf.Abs(y - cy) - (hy - r);
                        return Mathf.Clamp01(0.5f - (new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r));
                    }
                    float a = 0f;
                    for (int i = 0; i < 4; i++) a = Mathf.Max(a, Box(25f + i * 15.5f, 58f - Mathf.Abs(i - 1.5f) * 2f, 7f, 17f, 6f));      // four fingers, knuckles up
                    a = Mathf.Max(a, Box(48f, 36f, 30f, 13f, 8f));                                                                // the palm under them
                    a = Mathf.Max(a, Box(36f, 30f, 21f, 8f, 7f) * 0.999f);
                    float gap = Mathf.Clamp01(1.6f - Mathf.Abs(y - 39.5f)) * Mathf.Clamp01((60f - x) * 0.5f) * Mathf.Clamp01((x - 14f) * 0.5f);     // the thumb folded across
                    return new Color(1f, 1f, 1f, a * (1f - gap * 0.85f));
                });
                return _fist;
            }
        }

        /// <summary>A blade in flight, for the throw button.</summary>
        public static Sprite Throw
        {
            get
            {
                if (_throw == null) _throw = Draw(96, 0, (x, y) =>
                {
                    float cx = x - 50f, cy = y - 48f;
                    float u = cx * 0.94f + cy * 0.34f, v = -cx * 0.34f + cy * 0.94f, av = Mathf.Abs(v);      // along and across the blade, tilted up a little
                    float a = 0f;
                    if (u >= -6f && u <= 38f) a = Mathf.Max(a, Mathf.Clamp01(8.5f * (1f - (u + 6f) / 44f) + 0.5f - av));        // blade, tapering to the point
                    a = Mathf.Max(a, Mathf.Clamp01(Mathf.Min(u + 11.5f, -5.5f - u)) * Mathf.Clamp01(13.5f - av));                // guard
                    a = Mathf.Max(a, Mathf.Clamp01(Mathf.Min(u + 27.5f, -10.5f - u)) * Mathf.Clamp01(4.8f - av));                // grip
                    float lines = Mathf.Max(Mathf.Clamp01(Mathf.Min(u + 44.5f, -18.5f - u)) * Mathf.Clamp01(2.2f - Mathf.Abs(av - 17f)),
                                            Mathf.Clamp01(Mathf.Min(u + 46.5f, -32.5f - u)) * Mathf.Clamp01(2.2f - av));        // the air it leaves behind
                    return new Color(1f, 1f, 1f, Mathf.Max(a, lines * 0.6f));
                });
                return _throw;
            }
        }

        static Sprite Draw(int size, int border, Func<float, float, Color> pixel)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++) t.SetPixel(x, y, pixel(x + 0.5f, y + 0.5f));
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        /// <summary>Dark ink panel with a thin pale edge, stretchable.</summary>
        public static Sprite Panel
        {
            get
            {
                if (_panel != null) return _panel;
                const int n = 64; const float r = 13f, edge = 2.2f;
                _panel = Draw(n, 24, (x, y) =>
                {
                    float qx = Mathf.Abs(x - n * 0.5f) - (n * 0.5f - r - 1f), qy = Mathf.Abs(y - n * 0.5f) - (n * 0.5f - r - 1f);
                    float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                    float inside = Mathf.Clamp01(0.5f - d), inner = Mathf.Clamp01(0.5f - (d + edge));
                    Color c = Color.Lerp(Paper, Ink, inner);
                    c.a = inside * Mathf.Lerp(0.92f, 0.988f, inner);      // the project blends in linear light, where anything less looks see-through
                    return c;
                });
                return _panel;
            }
        }

        /// <summary>White rounded bar (stretchable): slider tracks, toggles, underlines.</summary>
        public static Sprite Pill
        {
            get
            {
                if (_pill == null) _pill = Draw(32, 15, (x, y) => new Color(1f, 1f, 1f, Mathf.Clamp01(15.5f - Vector2.Distance(new Vector2(x, y), new Vector2(16f, 16f)))));
                return _pill;
            }
        }

        public static Sprite Dot
        {
            get
            {
                if (_dot == null) _dot = Draw(64, 0, (x, y) => new Color(1f, 1f, 1f, Mathf.Clamp01(31f - Vector2.Distance(new Vector2(x, y), new Vector2(32f, 32f)))));
                return _dot;
            }
        }

        public static Sprite Leaf
        {
            get
            {
                if (_leaf == null) { var t = Tex.Leaf; _leaf = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f); }
                return _leaf;
            }
        }

        /// <summary>cover = true scales the reference size up until it fills the screen (edges may crop); otherwise it scales by height.</summary>
        public static Canvas Canvas(string name, int order, Vector2 reference, bool cover)
        {
            var go = new GameObject(name);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = reference;
            if (cover) s.screenMatchMode = CanvasScaler.ScreenMatchMode.Shrink;
            else { s.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; s.matchWidthOrHeight = 1f; }
            go.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            return c;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>Centre-anchored: x right, y up from the middle of the parent.</summary>
        public static RectTransform At(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static Image Img(string name, Transform parent, Sprite sprite, Color c, bool raycast = false)
        {
            var img = Rect(name, parent).gameObject.AddComponent<Image>();
            img.sprite = sprite; img.color = c; img.raycastTarget = raycast;
            if (sprite != null && sprite.border.sqrMagnitude > 0f) img.type = Image.Type.Sliced;
            return img;
        }

        /// <summary>Anchored to a point of the parent (0,0 bottom-left .. 1,1 top-right); x and y are measured from there.</summary>
        public static RectTransform Pin(RectTransform rt, float ax, float ay, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(ax, ay); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>The part of the screen that is free of notches and rounded corners.</summary>
        public static RectTransform SafeArea(Transform parent)
        {
            var rt = Rect("Safe", parent);
            Rect safe = Screen.safeArea;
            float w = Mathf.Max(1, Screen.width), h = Mathf.Max(1, Screen.height);
            rt.anchorMin = new Vector2(safe.xMin / w, safe.yMin / h); rt.anchorMax = new Vector2(safe.xMax / w, safe.yMax / h);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>One of the sheet's icons, centred at x, y in its parent.</summary>
        public static Image IconImg(Transform parent, int icon, Color c, float x, float y, float size)
        {
            var img = Img("Icon", parent, Icon(icon), c);
            At(img.rectTransform, x, y, size, size);
            return img;
        }

        public static Text Label(string name, Transform parent, string text, int size, Color c, TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
        {
            var t = Rect(name, parent).gameObject.AddComponent<Text>();
            t.font = Font; t.text = text; t.fontSize = size; t.fontStyle = style; t.color = c; t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }
    }

    /// <summary>A button that feels pressed: dips under the finger, springs back with a small bounce, brightens when pointed at.</summary>
    public class UiButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public Action onClick;
        public string sound = "ui_click";
        public bool selected, interactable = true;
        public float alpha = 1f;
        public Color tint = Color.white;      // the button's own colour; brightness is animated on top of it
        public Vector2 slide;                 // extra offset, used by arrival animations

        Image _img; RectTransform _rt; CanvasGroup _group;
        Vector2 _home; bool _down, _over, _hasHome;
        float _s = 1f, _v, _glow;

        void Awake()
        {
            _img = GetComponent<Image>(); _rt = (RectTransform)transform;
            _group = gameObject.AddComponent<CanvasGroup>();
        }

        void Update()
        {
            if (!_hasHome) { _home = _rt.anchoredPosition; _hasHome = true; }
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float want = _down ? 0.93f : (_over || selected ? 1.045f : 1f);
            _v += ((want - _s) * 520f - _v * 26f) * dt;
            _s += _v * dt;
            _rt.localScale = new Vector3(_s, _s, 1f);
            _glow = Mathf.MoveTowards(_glow, (_over || selected) && !_down ? 1f : 0f, dt * 7f);
            float b = Mathf.Lerp(0.90f, 1f, _glow) * (_down ? 0.80f : 1f);
            if (_img != null) _img.color = new Color(tint.r * b, tint.g * b, tint.b * b, tint.a);
            _group.alpha = alpha;
            _rt.anchoredPosition = _home + slide;
        }

        public void OnPointerDown(PointerEventData e) { if (interactable) _down = true; }
        public void OnPointerUp(PointerEventData e) { _down = false; }
        public void OnPointerEnter(PointerEventData e)
        {
            if (!interactable) return;
            _over = true;
            if (!Application.isMobilePlatform) Sfx.Play("ui_hover", 0.3f, 0f);
        }
        public void OnPointerExit(PointerEventData e) { _over = false; _down = false; }
        public void OnPointerClick(PointerEventData e) { Click(); }

        public void Click()
        {
            if (!interactable) return;
            if (!string.IsNullOrEmpty(sound)) Sfx.Play(sound, 0.9f, 0f);
            _v -= 1.1f;
            if (onClick != null) onClick();
        }
    }

    /// <summary>Volume-style slider: drag anywhere along it. Value 0..1.</summary>
    public class UiSlider : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public float value;
        public Action<float> onChange;
        public Action onRelease;
        RectTransform _track, _fill, _knob;
        float _width, _shown;

        public static UiSlider Create(Transform parent, float width, float value)
        {
            var root = UiKit.Img("Slider", parent, null, new Color(0f, 0f, 0f, 0f), true);
            root.rectTransform.sizeDelta = new Vector2(width + 44f, 60f);
            var s = root.gameObject.AddComponent<UiSlider>();
            s._width = width; s.value = s._shown = Mathf.Clamp01(value);
            s._track = UiKit.At(UiKit.Img("Track", root.transform, UiKit.Pill, new Color(1f, 1f, 1f, 0.17f)).rectTransform, 0f, 0f, width, 14f);
            var fill = UiKit.Img("Fill", s._track, UiKit.Pill, UiKit.Red).rectTransform;
            fill.anchorMin = fill.anchorMax = new Vector2(0f, 0.5f); fill.pivot = new Vector2(0f, 0.5f); fill.anchoredPosition = Vector2.zero;
            s._fill = fill;
            s._knob = UiKit.At(UiKit.Img("Knob", s._track, UiKit.Dot, Color.white).rectTransform, 0f, 0f, 38f, 38f);
            s.Layout();
            return s;
        }

        void Layout()
        {
            _fill.sizeDelta = new Vector2(Mathf.Max(14f, _width * _shown), 14f);
            _knob.anchoredPosition = new Vector2((_shown - 0.5f) * _width, 0f);
        }

        void Read(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_track, e.position, e.pressEventCamera, out var lp)) return;
            float v = Mathf.Clamp01(lp.x / _width + 0.5f);
            if (Mathf.Approximately(v, value)) return;
            value = v;
            if (onChange != null) onChange(v);
        }

        public void OnPointerDown(PointerEventData e) { Read(e); }
        public void OnDrag(PointerEventData e) { Read(e); }
        public void OnPointerUp(PointerEventData e) { if (onRelease != null) onRelease(); }

        void Update()
        {
            _shown = Mathf.Lerp(_shown, value, 1f - Mathf.Exp(-28f * Time.unscaledDeltaTime));
            Layout();
        }
    }

    /// <summary>On/off switch.</summary>
    public class UiToggle : MonoBehaviour, IPointerClickHandler
    {
        public bool on;
        public Action<bool> onChange;
        Image _track; RectTransform _knob;
        float _k;

        public static UiToggle Create(Transform parent, bool on)
        {
            var track = UiKit.Img("Toggle", parent, UiKit.Pill, Color.white, true);
            track.rectTransform.sizeDelta = new Vector2(96f, 46f);
            var t = track.gameObject.AddComponent<UiToggle>();
            t._track = track; t.on = on; t._k = on ? 1f : 0f;
            t._knob = UiKit.At(UiKit.Img("Knob", track.transform, UiKit.Dot, Color.white).rectTransform, 0f, 0f, 36f, 36f);
            t.Update();
            return t;
        }

        public void OnPointerClick(PointerEventData e)
        {
            on = !on;
            Sfx.Play("ui_click", 0.9f, 0f);
            if (onChange != null) onChange(on);
        }

        void Update()
        {
            _k = Mathf.MoveTowards(_k, on ? 1f : 0f, Time.unscaledDeltaTime * 7f);
            float e = _k * _k * (3f - 2f * _k);
            _knob.anchoredPosition = new Vector2(Mathf.Lerp(-25f, 25f, e), 0f);
            _track.color = Color.Lerp(new Color(1f, 1f, 1f, 0.20f), UiKit.Red, e);
        }
    }
}

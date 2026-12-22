using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LittleNinja
{
    /// <summary>One round on-screen button. Reports press and release; several can be held at once (multi-touch).</summary>
    public class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public System.Action<bool> onChange;
        public Image rim, back;
        public Color tint = Color.white;
        bool _down; float _s = 1f;

        public void OnPointerDown(PointerEventData e) { _down = true; if (onChange != null) onChange(true); }
        public void OnPointerUp(PointerEventData e) { if (!_down) return; _down = false; if (onChange != null) onChange(false); }
        void OnDisable() { if (_down) { _down = false; if (onChange != null) onChange(false); } }

        void Update()
        {
            _s = Mathf.Lerp(_s, _down ? 0.90f : 1f, 1f - Mathf.Exp(-30f * Time.unscaledDeltaTime));
            transform.localScale = new Vector3(_s, _s, 1f);
            if (rim != null) rim.color = new Color(tint.r, tint.g, tint.b, _down ? 1f : 0.86f);
            if (back != null) back.color = _down ? new Color(tint.r * 0.55f, tint.g * 0.55f, tint.b * 0.55f, 0.66f) : new Color(tint.r * 0.10f, tint.g * 0.08f, tint.b * 0.06f, 0.46f);
        }
    }

    /// <summary>
    /// The on-screen stick. Pushing it left or right runs; up and down only do something where there is a ladder or a
    /// rope to climb, and away from one the knob only slides sideways, so the screen shows what the stick can do.
    /// </summary>
    public class TouchStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform knob;
        public float radius = 105f;
        Vector2 _value; bool _held;

        public void OnPointerDown(PointerEventData e) { _held = true; Read(e); }
        public void OnDrag(PointerEventData e) { if (_held) Read(e); }
        public void OnPointerUp(PointerEventData e) { Let(); }
        void OnDisable() { Let(); }

        void Let() { _held = false; _value = Vector2.zero; if (GameInput.I != null) GameInput.I.touchStick = Vector2.zero; }

        void Read(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out var lp)) return;
            _value = Vector2.ClampMagnitude(lp / radius, 1f);
            if (GameInput.I != null) GameInput.I.touchStick = _value;
        }

        void Update()
        {
            bool climb = GameInput.I != null && GameInput.I.climbNear;
            Vector2 shown = climb ? _value : new Vector2(_value.x, 0f);
            knob.anchoredPosition = Vector2.Lerp(knob.anchoredPosition, shown * radius * 0.60f, 1f - Mathf.Exp(-40f * Time.unscaledDeltaTime));
        }
    }

    /// <summary>
    /// Phone controls: the stick under the left thumb, round picture buttons under the right. Their size is the player's
    /// choice (Settings > Controls size, within limits); each group grows from its own corner so nothing leaves the screen.
    /// Laid out on a 1920x1080 reference and kept inside the device safe area (notches, rounded corners).
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
        public static TouchControls Live { get; private set; }

        RectTransform _left, _right;
        CanvasGroup _group;
        TouchButton _throw;
        Image _throwWait;
        static readonly Color ThrowBlue = new Color(0.62f, 0.86f, 1f);
        Image _up, _down;
        float _climb;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Live = null; }

        public static TouchControls Create(Canvas canvas)
        {
            UiKit.EnsureEventSystem();
            if (canvas.GetComponent<GraphicRaycaster>() == null) canvas.gameObject.AddComponent<GraphicRaycaster>();
            var root = UiKit.SafeArea(canvas.transform);
            root.name = "TouchControls";
            var tc = root.gameObject.AddComponent<TouchControls>();
            tc._group = root.gameObject.AddComponent<CanvasGroup>();
            tc._left = Corner(root, 0f);
            tc._right = Corner(root, 1f);
            var gi = GameInput.I;

            // ---- the stick
            var pad = UiKit.Img("Stick", tc._left, null, new Color(0f, 0f, 0f, 0f), true);
            UiKit.At(pad.rectTransform, 205f, 195f, 390f, 370f);
            UiKit.At(UiKit.Img("Back", pad.transform, UiKit.Dot, new Color(0f, 0f, 0f, 0.38f)).rectTransform, 0f, 0f, 256f, 256f);
            UiKit.At(UiKit.Img("Ring", pad.transform, UiKit.Hoop, new Color(1f, 1f, 1f, 0.80f)).rectTransform, 0f, 0f, 262f, 262f);
            Arrow(pad.transform, -96f, 0f, 0f, 0.85f);
            Arrow(pad.transform, 96f, 0f, 180f, 0.85f);
            tc._up = Arrow(pad.transform, 0f, 96f, -90f, 0.16f);
            tc._down = Arrow(pad.transform, 0f, -96f, 90f, 0.16f);
            var knob = UiKit.Img("Knob", pad.transform, UiKit.Dot, new Color(1f, 1f, 1f, 0.50f));
            UiKit.At(knob.rectTransform, 0f, 0f, 100f, 100f);
            pad.gameObject.AddComponent<TouchStick>().knob = knob.rectTransform;

            // ---- the buttons: the blow he uses most is the big one in the corner, the rest sit round it within a thumb's reach
            bool sword = GameRoot.Level >= Progress.SwordFrom;
            Color gold = new Color(1f, 0.78f, 0.36f);
            Button(tc._right, "Attack", -168f, 166f, 204f, sword ? UiKit.Icon(UiKit.IconSword) : UiKit.Fist, gold, on => { if (on) gi.touchLight = true; });
            Button(tc._right, "Jump", -388f, 128f, 152f, UiKit.Icon(UiKit.IconJump), Color.white, on => { gi.touchJumpHeld = on; if (on) gi.touchJump = true; });
            Button(tc._right, "Kick", -338f, 318f, 134f, UiKit.Icon(UiKit.IconKick), Color.white, on => { if (on) gi.touchHeavy = true; });
            Button(tc._right, "Dash", -158f, 388f, 134f, UiKit.Icon(UiKit.IconDash), Color.white, on => { if (on) gi.touchDash = true; });
            Button(tc._right, "Slide", -572f, 108f, 118f, UiKit.Icon(UiKit.IconSlide), Color.white, on => gi.touchSlide = on);
            // throw: the sword once he has one (press again to call it back); before that, whoever is within reach
            // The same button calls the sword back. After a throw it is a while before the next: the button fills as he gets his breath.
            tc._throw = Button(tc._right, "Throw", -514f, 284f, 126f, UiKit.Throw, ThrowBlue, on => { if (on) gi.touchThrow = true; });
            tc._throwWait = UiKit.Img("Wait", tc._throw.transform, UiKit.Dot, new Color(0f, 0f, 0f, 0.62f));
            UiKit.Fill(tc._throwWait.rectTransform);
            tc._throwWait.type = Image.Type.Filled; tc._throwWait.fillMethod = Image.FillMethod.Radial360; tc._throwWait.fillOrigin = (int)Image.Origin360.Top;
            tc._throwWait.fillClockwise = false; tc._throwWait.fillAmount = 0f;

            Live = tc;
            tc.ApplyScale();
            return tc;
        }

        static RectTransform Corner(RectTransform root, float side)
        {
            var rt = UiKit.Rect(side < 0.5f ? "Left" : "Right", root);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(side, 0f);
            rt.anchoredPosition = Vector2.zero; rt.sizeDelta = Vector2.zero;
            return rt;
        }

        static Image Arrow(Transform parent, float x, float y, float turn, float alpha)
        {
            var img = UiKit.IconImg(parent, UiKit.IconLeft, new Color(1f, 1f, 1f, alpha), x, y, 40f);
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, turn);
            return img;
        }

        static TouchButton Button(RectTransform group, string name, float x, float y, float size, Sprite icon, Color tint, System.Action<bool> onChange)
        {
            var hit = UiKit.Img(name, group, null, new Color(0f, 0f, 0f, 0f), true);
            UiKit.At(hit.rectTransform, x, y, size, size);
            var b = hit.gameObject.AddComponent<TouchButton>();
            b.onChange = onChange; b.tint = tint;
            b.back = UiKit.Img("Back", hit.transform, UiKit.Dot, new Color(0f, 0f, 0f, 0.42f));
            UiKit.Fill(b.back.rectTransform);
            b.rim = UiKit.Img("Rim", hit.transform, UiKit.Hoop, tint);
            UiKit.Fill(b.rim.rectTransform);
            var ic = UiKit.Img("Icon", hit.transform, icon, new Color(1f, 1f, 1f, 0.95f));
            UiKit.At(ic.rectTransform, 0f, 0f, size * 0.54f, size * 0.54f);
            return b;
        }

        /// <summary>Resize both groups to the size chosen in the settings.</summary>
        public void ApplyScale()
        {
            float s = Settings.ControlScale;
            _left.localScale = _right.localScale = new Vector3(s, s, 1f);
        }

        void Update()
        {
            var g = GameRoot.I;
            bool live = g != null && g.player != null && g.player.controlEnabled;
            _group.alpha = Mathf.MoveTowards(_group.alpha, live ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            _group.blocksRaycasts = live;
            // the up and down arrows light when there is something to climb
            _climb = Mathf.MoveTowards(_climb, GameInput.I != null && GameInput.I.climbNear ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 6f);
            var c = Color.Lerp(new Color(1f, 1f, 1f, 0.16f), new Color(1f, 0.84f, 0.40f, pulse), _climb);
            _up.color = c; _down.color = c;
            if (_throw != null && g != null && g.combat != null)
            {
                bool away = g.combat.SwordAway;
                _throwWait.fillAmount = away ? 0f : 1f - g.combat.ThrowReady;
                _throw.tint = away ? Color.Lerp(new Color(1f, 0.78f, 0.36f), Color.white, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f)) : ThrowBlue;      // gold and beating: press to call it back
            }
        }

        void OnDestroy()
        {
            if (Live == this) Live = null;
            var gi = GameInput.I;
            if (gi != null) { gi.touchStick = Vector2.zero; gi.touchSlide = false; gi.touchJumpHeld = false; }
        }
    }
}

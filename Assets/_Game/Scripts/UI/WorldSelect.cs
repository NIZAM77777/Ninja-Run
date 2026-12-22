using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LittleNinja
{
    /// <summary>Something that can be tapped without the squash-and-spring of a button (the world cards move on their own).</summary>
    public class Tap : MonoBehaviour, IPointerClickHandler
    {
        public Action onTap;
        public void OnPointerClick(PointerEventData e) { if (!e.dragging && onTap != null) onTap(); }
    }

    /// <summary>
    /// "Choose your path": the eight worlds as a fan of picture cards. The one in the middle is the choice: its number,
    /// name, the stars won there and PLAY. Worlds not reached yet show a lock. Swipe, tap a card, use the arrows or the
    /// keyboard to turn the fan. Sized for the menu canvas (851 high, as wide as the screen makes it).
    /// </summary>
    public class WorldSelect : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public static WorldSelect Live { get; private set; }
        const float CardW = 500f, CardH = 436f;

        class View { public RectTransform rt; public CanvasGroup group, front; public Image dim; public float pos; }

        View[] _cards;
        RawImage _bgA, _bgB;
        Image[] _dots;
        Text _count, _coins, _gems, _level;
        PanelAnim _anim;
        RectTransform _parent;
        Action<int, int> _onPick;
        int _sel, _shownCoins = -1, _shownGems = -1;
        float _bgT = 1f, _dragX, _age;
        int Count { get { return Progress.LevelCount; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Live = null; }

        public static WorldSelect Open(RectTransform parent, Action<int, int> onPick, int world = 0)
        {
            var root = UiKit.Fill(UiKit.Rect("Panel_WORLDS", parent));
            var ws = root.gameObject.AddComponent<WorldSelect>();
            ws._parent = parent; ws._onPick = onPick;
            ws._sel = Mathf.Clamp((world > 0 ? world : GameRoot.Level > 0 ? GameRoot.Level : Progress.Unlocked) - 1, 0, Progress.LevelCount - 1);
            ws.Build(root);
            ws._anim = Panels.Open(root);
            Live = ws;
            return ws;
        }

        static void Shade(Text t, float a = 0.6f)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, a); s.effectDistance = new Vector2(1.5f, -2f);
        }

        static RawImage Picture(Transform parent, Texture tex, Color c)
        {
            var r = UiKit.Rect("Picture", parent).gameObject.AddComponent<RawImage>();
            r.texture = tex; r.color = c; r.raycastTarget = false;
            return r;
        }

        void Build(RectTransform root)
        {
            var area = _parent.rect;
            float w = area.width > 100f ? area.width : 1513f, h = area.height > 100f ? area.height : 851f;
            float left = -w * 0.5f, right = w * 0.5f, top = h * 0.5f, bottom = -h * 0.5f;

            // ---- the chosen world, out of focus, washed pale like an ink painting; it changes with the choice
            UiKit.Fill(UiKit.Img("Base", root, null, UiKit.Paper, true).rectTransform);
            _bgA = Picture(root, Worlds.Blur(Levels.Get(_sel + 1).art), Color.white);
            _bgB = Picture(root, null, new Color(1f, 1f, 1f, 0f));
            foreach (var b in new[] { _bgA, _bgB }) UiKit.At(b.rectTransform, 0f, 0f, Mathf.Max(w, h * 2f), Mathf.Max(h, w * 0.5f));
            UiKit.Fill(UiKit.Img("Wash", root, null, new Color(1f, 0.96f, 0.93f, 0.70f)).rectTransform);
            var mist = UiKit.Img("Mist", root, UiKit.Fade, new Color(0.10f, 0.09f, 0.13f, 0.50f));
            UiKit.At(mist.rectTransform, 0f, bottom + h * 0.15f, w, h * 0.30f);
            MenuLeaves.Create(root, w, h, 9);

            // ---- heading
            var kicker = UiKit.Label("Kicker", root, "T H E   R O A D   T H R O U G H   E I G H T   W O R L D S", 18, new Color(0.24f, 0.21f, 0.25f), TextAnchor.MiddleLeft);
            UiKit.At(kicker.rectTransform, left + 70f + 300f, top - 52f, 600f, 26f);
            var t1 = UiKit.Label("Choose", root, "CHOOSE YOUR", 68, UiKit.Ink, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic);
            UiKit.At(t1.rectTransform, left + 70f + 300f, top - 106f, 600f, 80f);
            float tw = t1.preferredWidth;
            var t2 = UiKit.Label("Path", root, "PATH", 68, UiKit.Red, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic);
            UiKit.At(t2.rectTransform, left + 70f + tw + 24f + 150f, top - 106f, 300f, 80f);
            var stroke = UiKit.At(UiKit.Img("Stroke", root, UiKit.Pill, UiKit.Red).rectTransform, left + 70f + tw + 24f + t2.preferredWidth * 0.5f + 46f, top - 146f, t2.preferredWidth + 130f, 9f);
            stroke.localRotation = Quaternion.Euler(0f, 0f, -1.6f);
            var sub = UiKit.Label("Sub", root, "Twenty stages in every world, each harder than the last. Thirty stars in a world open the next one.", 18, new Color(0.22f, 0.20f, 0.24f), TextAnchor.MiddleLeft, FontStyle.Normal);
            UiKit.At(sub.rectTransform, left + 70f + 450f, top - 176f, 900f, 26f);

            // ---- purse, level, back
            var back = UiKit.Img("Back", root, UiKit.Pill, UiKit.Ink, true);
            UiKit.At(back.rectTransform, right - 132f, top - 62f, 176f, 58f);
            UiKit.IconImg(back.transform, UiKit.IconBack, Color.white, -44f, 0f, 30f);
            UiKit.At(UiKit.Label("Label", back.transform, "BACK", 25, Color.white).rectTransform, 22f, 0f, 100f, 40f);
            var bb = back.gameObject.AddComponent<UiButton>(); bb.tint = UiKit.Ink; bb.sound = null; bb.onClick = () => Panels.Back();
            var purse = UiKit.Img("Purse", root, UiKit.Pill, new Color(0.075f, 0.065f, 0.09f, 0.92f));
            UiKit.At(purse.rectTransform, right - 478f, top - 62f, 470f, 58f);
            UiKit.IconImg(purse.transform, UiKit.IconCoin, new Color(1f, 0.80f, 0.22f), -204f, 0f, 36f);
            _coins = UiKit.Label("Coins", purse.transform, "", 23, new Color(1f, 0.94f, 0.80f), TextAnchor.MiddleLeft);
            UiKit.At(_coins.rectTransform, -108f, 0f, 140f, 36f);
            UiKit.IconImg(purse.transform, UiKit.IconDiamond, new Color(1f, 0.26f, 0.32f), -14f, 0f, 34f);
            _gems = UiKit.Label("Diamonds", purse.transform, "", 23, new Color(1f, 0.94f, 0.80f), TextAnchor.MiddleLeft);
            UiKit.At(_gems.rectTransform, 58f, 0f, 100f, 36f);
            UiKit.At(UiKit.Img("Rule", purse.transform, null, new Color(1f, 1f, 1f, 0.25f)).rectTransform, 96f, 0f, 2f, 26f);
            _level = UiKit.Label("Level", purse.transform, "", 21, new Color(1f, 0.94f, 0.80f));
            UiKit.At(_level.rectTransform, 164f, 0f, 120f, 36f);

            // ---- the cards
            _cards = new View[Count];
            var fan = UiKit.At(UiKit.Rect("Fan", root), 0f, -6f, 10f, 10f);
            for (int i = 0; i < Count; i++) _cards[i] = Card(fan, i);

            // ---- arrows, dots, count
            Arrow(root, -CardW * 0.5f - 22f, -6f, -1);
            Arrow(root, CardW * 0.5f + 22f, -6f, 1);
            _dots = new Image[Count];
            for (int i = 0; i < Count; i++)
            {
                int n = i;
                var hit = UiKit.Img("Dot" + i, root, null, new Color(0f, 0f, 0f, 0f), true);
                UiKit.At(hit.rectTransform, (i - (Count - 1) * 0.5f) * 30f, -CardH * 0.5f - 44f, 30f, 40f);
                hit.gameObject.AddComponent<Tap>().onTap = () => Select(n);
                _dots[i] = UiKit.Img("Mark", hit.transform, UiKit.Dot, Color.white);
                UiKit.At(_dots[i].rectTransform, 0f, 0f, 15f, 15f);
            }
            _count = UiKit.Label("Count", root, "", 19, new Color(1f, 1f, 1f, 0.92f));
            UiKit.At(_count.rectTransform, 0f, -CardH * 0.5f - 82f, 400f, 30f);
            Shade(_count, 0.8f);

            // ---- the dojo: skins and diamonds
            var dojo = UiKit.Img("Dojo", root, UiKit.Pill, UiKit.Ink, true);
            UiKit.At(dojo.rectTransform, right - 216f, bottom + 62f, 344f, 66f);
            UiKit.IconImg(dojo.transform, UiKit.IconTorii, new Color(1f, 0.84f, 0.55f), -128f, 0f, 38f);
            UiKit.At(UiKit.Label("Label", dojo.transform, "VISIT THE DOJO", 25, Color.white).rectTransform, 26f, 0f, 250f, 40f);
            var db = dojo.gameObject.AddComponent<UiButton>(); db.tint = UiKit.Ink; db.onClick = () => Panels.Store(_parent, 2);
            var hint = UiKit.Label("Hint", root, "Training, skins and diamonds", 17, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleRight, FontStyle.Italic);
            UiKit.At(hint.rectTransform, right - 216f - 344f * 0.5f - 160f, bottom + 62f, 300f, 26f);

            Refresh();
            Place(true);
        }

        void Arrow(RectTransform root, float x, float y, int dir)
        {
            var img = UiKit.Img(dir < 0 ? "Prev" : "Next", root, UiKit.Dot, UiKit.Ink, true);
            UiKit.At(img.rectTransform, x, y, 78f, 78f);
            UiKit.Fill(UiKit.Img("Ring", img.transform, UiKit.Hoop, new Color(1f, 1f, 1f, 0.85f)).rectTransform);
            var ic = UiKit.IconImg(img.transform, UiKit.IconLeft, Color.white, dir < 0 ? -3f : 3f, 0f, 34f);
            if (dir > 0) ic.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            var b = img.gameObject.AddComponent<UiButton>(); b.tint = UiKit.Ink; b.sound = null; b.onClick = () => Step(dir);
        }

        View Card(RectTransform fan, int i)
        {
            int n = i + 1;
            var def = Levels.Get(n);
            bool open = Progress.WorldOpen(n);
            var v = new View();
            v.rt = UiKit.At(UiKit.Rect("World" + n, fan), 0f, 0f, CardW, CardH);
            v.group = v.rt.gameObject.AddComponent<CanvasGroup>();
            var hit = UiKit.Img("Hit", v.rt, null, new Color(0.05f, 0.05f, 0.07f, 1f), true);
            UiKit.Fill(hit.rectTransform);
            hit.gameObject.AddComponent<Tap>().onTap = () => { if (_sel == i) Pick(); else Select(i); };
            UiKit.Fill(Picture(v.rt, Worlds.Card(def.art), open ? Color.white : new Color(0.55f, 0.55f, 0.62f)).rectTransform);
            UiKit.Fill(UiKit.Img("Veil", v.rt, null, new Color(0f, 0f, 0f, 0.20f)).rectTransform);
            var foot = UiKit.Img("Foot", v.rt, UiKit.Fade, new Color(0f, 0f, 0f, 0.74f));
            UiKit.At(foot.rectTransform, 0f, -CardH * 0.22f, CardW, CardH * 0.56f);

            float lx = -CardW * 0.5f + 34f;
            var num = UiKit.Label("Number", v.rt, n.ToString("00"), 62, new Color(1f, 0.97f, 0.92f), TextAnchor.MiddleLeft);
            UiKit.At(num.rectTransform, lx + 150f, CardH * 0.5f - 58f, 300f, 70f); Shade(num);
            var name = UiKit.Label("Name", v.rt, def.name, 20, new Color(1f, 0.84f, 0.58f), TextAnchor.MiddleLeft);
            UiKit.At(name.rectTransform, lx + 150f, CardH * 0.5f - 106f, 300f, 28f); Shade(name, 0.8f);
            var title = UiKit.Label("Title", v.rt, def.title, 44, Color.white, TextAnchor.UpperLeft, FontStyle.BoldAndItalic);
            title.horizontalOverflow = HorizontalWrapMode.Wrap; title.lineSpacing = 0.86f;
            UiKit.At(title.rectTransform, lx + 150f, CardH * 0.5f - 180f, 300f, 110f); Shade(title, 0.75f);

            v.front = UiKit.Fill(UiKit.Rect("Front", v.rt)).gameObject.AddComponent<CanvasGroup>();
            var blurb = UiKit.Label("Blurb", v.front.transform, def.blurb, 20, new Color(1f, 0.97f, 0.94f), TextAnchor.UpperLeft, FontStyle.Normal);
            blurb.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiKit.At(blurb.rectTransform, lx + 150f, -44f, 300f, 56f); Shade(blurb, 0.85f);
            if (open)
            {
                int have = Progress.WorldStars(n), done = Progress.StagesCleared(n);
                UiKit.IconImg(v.rt, UiKit.IconStar, new Color(1f, 0.80f, 0.22f), lx + 18f, -98f, 36f);
                var count = UiKit.Label("Stars", v.rt, have + " / " + (Progress.StagesPerWorld * 3) + "      STAGE " + Mathf.Min(done + 1, Progress.StagesPerWorld) + " OF " + Progress.StagesPerWorld, 22, Color.white, TextAnchor.MiddleLeft);
                UiKit.At(count.rectTransform, lx + 44f + 190f, -98f, 380f, 34f); Shade(count, 0.85f);
                var play = Panels.Plate(v.front.transform, true, "     PLAY", -CardH * 0.5f + 56f, Pick, 0.58f, 0f, 32);
                play.sound = "ui_confirm";
                UiKit.IconImg(play.transform, UiKit.IconPlay, Color.white, -58f, 0f, 34f);
            }
            else
            {
                UiKit.At(UiKit.Img("LockBack", v.rt, UiKit.Panel, new Color(1f, 1f, 1f, 0.9f)).rectTransform, 0f, -96f, 92f, 92f);
                UiKit.IconImg(v.rt, UiKit.IconLock, new Color(1f, 1f, 1f, 0.85f), 0f, -96f, 54f);
                Panels.Stars(v.rt, 0f, -170f, 30f, 0, 1.12f, TextAnchor.MiddleCenter, true);
                int got = Progress.WorldStars(n - 1);
                var need = UiKit.Label("Need", v.front.transform, Progress.StarsToOpen + " stars in " + Levels.Get(n - 1).name + " to open  (" + got + " so far)", 19, new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleCenter, FontStyle.Italic);
                UiKit.At(need.rectTransform, 0f, -CardH * 0.5f + 24f, CardW, 26f); Shade(need, 0.9f);
            }
            UiKit.Fill(UiKit.Img("Frame", v.rt, UiKit.Frame, new Color(1f, 0.96f, 0.90f, 0.9f)).rectTransform);
            v.dim = UiKit.Img("Dim", v.rt, null, new Color(0.04f, 0.04f, 0.07f, 0f));
            UiKit.Fill(v.dim.rectTransform);
            v.pos = Offset(i);
            return v;
        }

        /// <summary>How many places card i is from the middle, going the short way round.</summary>
        float Offset(int i)
        {
            int d = i - _sel;
            if (d > Count / 2) d -= Count; else if (d < -Count / 2) d += Count;
            return d;
        }

        public void Step(int dir) { Select((_sel + dir + Count) % Count); }

        public void Select(int i)
        {
            if (i == _sel) return;
            _sel = i;
            Sfx.Play("ui_hover", 0.5f, 0f);
            // the backdrop changes to the new world
            _bgB.texture = _bgA.texture; _bgB.color = Color.white;
            _bgA.texture = Worlds.Blur(Levels.Get(_sel + 1).art);
            _bgT = 0f;
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < Count; i++)
            {
                bool on = i == _sel;
                _dots[i].color = on ? UiKit.Red : new Color(1f, 1f, 1f, 0.55f);
                _dots[i].rectTransform.sizeDelta = on ? new Vector2(19f, 19f) : new Vector2(14f, 14f);
            }
            _count.text = "W O R L D   " + (_sel + 1).ToString("00") + "  /  " + Count.ToString("00");
        }

        public void Pick()
        {
            int n = _sel + 1;
            if (!Progress.WorldOpen(n)) { Sfx.Play("ui_back", 0.9f, 0f); return; }
            StageSelect.Open(_parent, n, s => { if (_onPick != null) _onPick(n, s); });
        }

        static float Key(float a, float k0, float k1, float k2, float k3)
        {
            if (a < 1f) return Mathf.Lerp(k0, k1, a);
            if (a < 2f) return Mathf.Lerp(k1, k2, a - 1f);
            return Mathf.Lerp(k2, k3, Mathf.Clamp01(a - 2f));
        }

        /// <summary>Move every card towards its place in the fan. The middle one is full size and bright; the rest step back, turn away and darken.</summary>
        void Place(bool snap)
        {
            float k = snap ? 1f : 1f - Mathf.Exp(-11f * Mathf.Min(Time.unscaledDeltaTime, 0.05f));
            int front = 0; float best = 99f;
            for (int i = 0; i < Count; i++)
            {
                var v = _cards[i];
                float want = Offset(i);
                if (want - v.pos > Count * 0.5f) v.pos += Count; else if (v.pos - want > Count * 0.5f) v.pos -= Count;       // go round the back, not across the front
                v.pos = Mathf.Lerp(v.pos, want, k);
                float a = Mathf.Abs(v.pos), side = Mathf.Sign(v.pos);
                v.rt.anchoredPosition = new Vector2(side * Key(a, 0f, 368f, 572f, 700f), Key(a, 0f, -8f, -14f, -18f));
                float s = Key(a, 1f, 0.66f, 0.54f, 0.44f);
                v.rt.localScale = new Vector3(s, s, 1f);
                v.rt.localRotation = Quaternion.Euler(0f, -side * Key(a, 0f, 26f, 34f, 40f), 0f);
                v.group.alpha = Mathf.Clamp01(3f - a);
                v.group.blocksRaycasts = a < 2.5f;
                v.dim.color = new Color(0.04f, 0.04f, 0.07f, Key(a, 0f, 0.42f, 0.60f, 0.7f));
                v.front.alpha = Mathf.Clamp01(1f - a * 2.5f);
                v.front.blocksRaycasts = a < 0.3f;
                if (a < best) { best = a; front = i; }
            }
            // nearest the middle is drawn last, on top
            for (int rank = Count / 2; rank >= 0; rank--)
                for (int i = 0; i < Count; i++)
                    if (Mathf.RoundToInt(Mathf.Abs(_cards[i].pos)) == rank) _cards[i].rt.SetAsLastSibling();
            _cards[front].rt.SetAsLastSibling();
        }

        void Update()
        {
            Place(false);
            if (_bgT < 1f) { _bgT = Mathf.Min(1f, _bgT + Time.unscaledDeltaTime * 2.6f); _bgB.color = new Color(1f, 1f, 1f, 1f - _bgT); }
            if (_shownCoins != Progress.Coins) { _shownCoins = Progress.Coins; _coins.text = _shownCoins.ToString("N0"); }
            if (_shownGems != Progress.Diamonds) { _shownGems = Progress.Diamonds; _gems.text = _shownGems.ToString("N0"); }
            _level.text = "WORLD " + Progress.Unlocked;
            _age += Time.unscaledDeltaTime;
            if (!Panels.IsTop(_anim) || _age < 0.25f) return;
            int turn = MenuInput.StepX;
            if (turn != 0) Step(turn);
            if (MenuInput.Submit) Pick();
        }

        // a swipe across the screen turns the fan one place
        public void OnBeginDrag(PointerEventData e) { _dragX = e.position.x; }
        public void OnDrag(PointerEventData e) { }
        public void OnEndDrag(PointerEventData e)
        {
            float dx = e.position.x - _dragX;
            if (Mathf.Abs(dx) > Screen.width * 0.05f) Step(dx < 0f ? 1 : -1);
        }

        void OnDestroy()
        {
            if (Live == this) Live = null;
            Worlds.Release('t'); Worlds.Release('b');
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LittleNinja
{
    /// <summary>A pop-up that eases in and out. Lives on the panel's root object.</summary>
    public class PanelAnim : MonoBehaviour
    {
        public RectTransform box;
        public Action onClosed;
        CanvasGroup _group;
        bool _closing;

        void Awake() { _group = gameObject.AddComponent<CanvasGroup>(); _group.alpha = 0f; }
        void OnEnable() { StartCoroutine(Run(true)); }
        void OnDestroy() { Panels.Forget(this); }

        public void Close()
        {
            if (_closing) return;
            _closing = true;
            StartCoroutine(Run(false));
        }

        IEnumerator Run(bool open)
        {
            const float dur = 0.16f;
            for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
            {
                float u = Mathf.Clamp01(t / dur); u = open ? u : 1f - u;
                float e = 1f - (1f - u) * (1f - u);
                _group.alpha = e;
                if (box != null) box.localScale = Vector3.one * Mathf.Lerp(0.90f, 1f, e);
                yield return null;
            }
            _group.alpha = open ? 1f : 0f;
            if (box != null) box.localScale = Vector3.one;
            if (!open)
            {
                var done = onClosed;
                Destroy(gameObject);
                if (done != null) done();
            }
        }
    }

    /// <summary>A line of text that appears, holds for a moment and fades: "+80 diamonds".</summary>
    public class ToastFade : MonoBehaviour
    {
        Text _t; float _left;
        void Awake() { _t = GetComponent<Text>(); }
        public void Show(string text) { _t.text = text; _left = 1.8f; }
        void Update()
        {
            _left -= Time.unscaledDeltaTime;
            var c = _t.color; c.a = Mathf.Clamp01(_left * 2f); _t.color = c;
        }
    }

    /// <summary>The pop-up screens shared by the main menu and the pause menu: settings, store, confirm, paused.</summary>
    public static class Panels
    {
        static readonly List<PanelAnim> Stack = new List<PanelAnim>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Stack.Clear(); }

        public static int Count { get { return Stack.Count; } }
        public static bool AnyOpen { get { return Stack.Count > 0; } }
        public static void Forget(PanelAnim p) { Stack.Remove(p); }

        /// <summary>Close the top pop-up (Back, Escape). Returns false if there was none.</summary>
        public static bool Back()
        {
            if (Stack.Count == 0) return false;
            Sfx.Play("ui_back", 0.9f, 0f);
            var top = Stack[Stack.Count - 1];
            Stack.RemoveAt(Stack.Count - 1);
            top.Close();
            return true;
        }

        static PanelAnim Frame(Transform parent, string title, float w, float h, out RectTransform box)
        {
            var root = UiKit.Fill(UiKit.Rect("Panel_" + title, parent));
            UiKit.Fill(UiKit.Img("Dim", root, null, new Color(0f, 0f, 0f, 0.82f), true).rectTransform);
            box = UiKit.At(UiKit.Img("Box", root, UiKit.Panel, Color.white, true).rectTransform, 0f, 0f, w, h);
            var t = UiKit.Label("Title", box, title, 46, Color.white);
            UiKit.At(t.rectTransform, 0f, h * 0.5f - 64f, w, 60f);
            UiKit.At(UiKit.Img("Rule", box, UiKit.Pill, UiKit.Red).rectTransform, 0f, h * 0.5f - 104f, 150f, 6f);
            var anim = root.gameObject.AddComponent<PanelAnim>();
            anim.box = box;
            Stack.Add(anim);
            return anim;
        }

        /// <summary>A button on one of the painted plates (red or dark) with its own lettering.</summary>
        public static UiButton Plate(Transform parent, bool red, string text, float y, Action click, float scale = 0.78f, float x = 0f, int fontSize = 0)
        {
            var art = UiKit.Art(red ? "btn_blank_red" : "btn_blank_dark");
            var img = UiKit.Img(text, parent, art, Color.white, true);
            Vector2 size = art != null ? new Vector2(art.rect.width, art.rect.height) * scale : new Vector2(320f, 64f);
            if (art == null) { img.sprite = UiKit.Panel; img.type = Image.Type.Sliced; }
            UiKit.At(img.rectTransform, x, y, size.x, size.y);
            var label = UiKit.Label("Label", img.transform, text, fontSize > 0 ? fontSize : red ? 34 : 30, Color.white);
            UiKit.Fill(label.rectTransform);
            var sh = label.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.55f); sh.effectDistance = new Vector2(1.5f, -2f);
            var b = img.gameObject.AddComponent<UiButton>();
            b.onClick = click;
            return b;
        }

        /// <summary>Put a full-screen panel of your own on the stack, so Back closes it like the others.</summary>
        public static PanelAnim Open(RectTransform root, RectTransform box = null)
        {
            var anim = root.gameObject.AddComponent<PanelAnim>();
            anim.box = box;
            Stack.Add(anim);
            return anim;
        }

        public static bool IsTop(PanelAnim p) { return Stack.Count > 0 && Stack[Stack.Count - 1] == p; }

        static void Row(RectTransform box, string label, float y, out RectTransform slot)
        {
            var t = UiKit.Label(label, box, label, 28, UiKit.Paper, TextAnchor.MiddleLeft);
            UiKit.At(t.rectTransform, -150f, y, 340f, 50f);
            slot = UiKit.At(UiKit.Rect("Slot", box), 170f, y, 340f, 60f);
        }

        public static void Settings(Transform parent)
        {
            Frame(parent, "SETTINGS", 800f, 790f, out var box);
            Row(box, "MUSIC", 232f, out var s1);
            var music = UiSlider.Create(s1, 300f, LittleNinja.Settings.Music);
            UiKit.At((RectTransform)music.transform, 0f, 0f, 344f, 60f);
            music.onChange = v => LittleNinja.Settings.Music = v;

            Row(box, "SOUND EFFECTS", 164f, out var s2);
            var sound = UiSlider.Create(s2, 300f, LittleNinja.Settings.Sound);
            UiKit.At((RectTransform)sound.transform, 0f, 0f, 344f, 60f);
            sound.onChange = v => LittleNinja.Settings.Sound = v;
            sound.onRelease = () => Sfx.Play("hit_light_1", 0.9f, 0f);       // hear the new level

            Row(box, "SCREEN SHAKE", 96f, out var s3);
            var shake = UiToggle.Create(s3, LittleNinja.Settings.Shake);
            UiKit.At((RectTransform)shake.transform, 102f, 0f, 96f, 46f);
            shake.onChange = on => LittleNinja.Settings.Shake = on;

            Row(box, "VIBRATION", 28f, out var s4);
            var vib = UiToggle.Create(s4, LittleNinja.Settings.Vibration);
            UiKit.At((RectTransform)vib.transform, 102f, 0f, 96f, 46f);
            vib.onChange = on => { LittleNinja.Settings.Vibration = on; if (on) LittleNinja.Settings.Buzz(30); };

            // blood when blows land; switched off, the same splashes are dark ink
            Row(box, "BLOOD", -40f, out var s6);
            var blood = UiToggle.Create(s6, LittleNinja.Settings.Blood);
            UiKit.At((RectTransform)blood.transform, 102f, 0f, 96f, 46f);
            blood.onChange = on => LittleNinja.Settings.Blood = on;

            // how big the on-screen stick and buttons are: from 70% to 140% of normal, with a button drawn at the chosen size
            const float lo = LittleNinja.Settings.ControlMin, hi = LittleNinja.Settings.ControlMax;
            Row(box, "CONTROLS SIZE", -108f, out var s5);
            var size = UiSlider.Create(s5, 300f, Mathf.InverseLerp(lo, hi, LittleNinja.Settings.ControlScale));
            UiKit.At((RectTransform)size.transform, 0f, 0f, 344f, 60f);
            var sample = UiKit.At(UiKit.Rect("Sample", box), -214f, -196f, 78f, 78f);
            UiKit.Fill(UiKit.Img("Back", sample, UiKit.Dot, new Color(0f, 0f, 0f, 0.5f)).rectTransform);
            UiKit.Fill(UiKit.Img("Rim", sample, UiKit.Hoop, new Color(1f, 0.80f, 0.42f)).rectTransform);
            UiKit.IconImg(sample, UiKit.IconSword, Color.white, 0f, 0f, 42f);
            var pct = UiKit.Label("Percent", box, "", 26, Color.white);
            UiKit.At(pct.rectTransform, 170f, -158f, 120f, 34f);
            UiKit.At(UiKit.Label("Small", box, "SMALL", 17, new Color(1f, 1f, 1f, 0.55f), TextAnchor.MiddleLeft, FontStyle.Normal).rectTransform, 80f, -158f, 120f, 30f);
            UiKit.At(UiKit.Label("Large", box, "LARGE", 17, new Color(1f, 1f, 1f, 0.55f), TextAnchor.MiddleRight, FontStyle.Normal).rectTransform, 260f, -158f, 120f, 30f);
            UiKit.At(UiKit.Label("Hint", box, "Stick and buttons, as drawn here", 19, new Color(1f, 1f, 1f, 0.55f), TextAnchor.MiddleLeft, FontStyle.Italic).rectTransform, 28f, -198f, 380f, 30f);
            Action<float> show = k =>
            {
                float v = Mathf.Lerp(lo, hi, k);
                sample.localScale = new Vector3(v, v, 1f);
                pct.text = Mathf.RoundToInt(v * 100f) + "%";
            };
            show(size.value);
            size.onChange = k => { LittleNinja.Settings.ControlScale = Mathf.Lerp(lo, hi, k); show(k); };

            Plate(box, false, "BACK", -322f, () => { LittleNinja.Settings.Save(); Back(); }).sound = null;
        }

        static void Body(RectTransform box, string text, float y, int size = 28)
        {
            var t = UiKit.Label("Body", box, text, size, UiKit.Paper, TextAnchor.MiddleCenter, FontStyle.Normal);
            UiKit.At(t.rectTransform, 0f, y, 700f, 200f);
        }

        /// <summary>Three stars in a row, the earned ones gold.</summary>
        public static void Stars(Transform parent, float x, float y, float size, int earned, float gap = 1.12f, TextAnchor align = TextAnchor.MiddleCenter, bool onPicture = false)
        {
            float x0 = align == TextAnchor.MiddleLeft ? x + size * 0.5f : x - size * gap;
            Color empty = onPicture ? new Color(0.06f, 0.06f, 0.10f, 0.62f) : new Color(1f, 1f, 1f, 0.22f);
            for (int i = 0; i < 3; i++)
                UiKit.IconImg(parent, UiKit.IconStar, i < earned ? new Color(1f, 0.80f, 0.22f) : empty, x0 + i * size * gap, y, size);
        }

        /// <summary>A stage is cleared: its stars, what was won, and where to go: on, again, or back to the stage map.</summary>
        public static void StageClear(Transform parent, string title, int stars, string text, string nextLabel, Action next, Action retry, Action map)
        {
            Frame(parent, title, 880f, 720f, out var box);
            Stars(box, 0f, 176f, 84f, stars);
            Body(box, text, 34f, 26);
            if (next != null) Plate(box, true, nextLabel, -148f, next, 0.74f).sound = "ui_confirm";
            else Plate(box, true, "STAGES", -148f, map, 0.74f).sound = "ui_confirm";
            Plate(box, false, "PLAY AGAIN", -262f, retry, 0.70f, next != null ? -160f : 0f);
            if (next != null) Plate(box, false, "STAGES", -262f, map, 0.70f, 160f);
        }

        /// <summary>Beaten. Diamonds buy a second wind on the spot; otherwise start the world again.</summary>
        public static void Defeated(Transform parent, Action retry, Action menu, Action revive)
        {
            Frame(parent, "DEFEATED", 700f, 620f, out var box);
            bool can = Progress.Diamonds >= Shop.ReviveCost;
            var r = Plate(box, true, "REVIVE     " + Shop.ReviveCost, 110f, revive, 0.74f);
            r.sound = "ui_confirm";
            UiKit.IconImg(r.transform, UiKit.IconDiamond, Color.white, 132f, 0f, 38f);
            if (!can) { r.interactable = false; r.alpha = 0.35f; }
            var note = UiKit.Label("Note", box, can ? "Get up on the last safe ground, with full health.   You have " + Progress.Diamonds.ToString("N0") + " diamonds."
                                                     : "Not enough diamonds.   Earn them with stars, or visit the store.", 20, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter, FontStyle.Italic);
            UiKit.At(note.rectTransform, 0f, 40f, 640f, 30f);
            Plate(box, false, "TRY AGAIN", -50f, retry).sound = "ui_confirm";
            Plate(box, false, "STAGES", -150f, menu);
        }

        public static void Ending(Transform parent, string text, Action menu)
        {
            Frame(parent, "THE END", 860f, 580f, out var box);
            Body(box, text, 40f, 30);
            Plate(box, true, "MAIN MENU", -190f, menu, 0.74f);
        }

        static Action<int> _storeTab;

        /// <summary>Switch the open store to a section: 0 skins, 1 diamonds, 2 training.</summary>
        public static void StoreTab(int tab) { if (_storeTab != null) _storeTab(tab); }

        static UiButton PillButton(Transform parent, string text, float x, float y, float w, float h, int fontSize, Action click, out Text label)
        {
            var pill = UiKit.Img(text, parent, UiKit.Pill, Color.white, true);
            UiKit.At(pill.rectTransform, x, y, w, h);
            label = UiKit.Label("Label", pill.transform, text, fontSize, Color.white);
            UiKit.Fill(label.rectTransform);
            var b = pill.gameObject.AddComponent<UiButton>();
            b.sound = null; b.onClick = click;
            return b;
        }

        /// <summary>
        /// The store (the dojo). TRAINING: fists, blade, throw and health, bought with coins one level at a time.
        /// SKINS: the seven skins on cards, bought with coins earned in play. DIAMONDS: watch an advert for a
        /// few, buy a pack with money, or trade diamonds for coins. Payments and adverts go through Shop, which says
        /// whether they are connected yet.
        /// </summary>
        public static void Store(Transform parent, int tab = 2)
        {
            var root = UiKit.Fill(UiKit.Rect("Panel_STORE", parent));
            var art = UiKit.Art("menu_bg");
            var bg = UiKit.Img("Backdrop", root, art, art != null ? new Color(0.26f, 0.24f, 0.32f) : UiKit.Ink, true);
            if (art != null) UiKit.At(bg.rectTransform, 0f, 0f, 1847f, 851f); else UiKit.Fill(bg.rectTransform);
            var area = ((RectTransform)parent).rect;
            float w = area.width > 100f ? area.width : 1513f, h = area.height > 100f ? area.height : 851f;

            var banner = UiKit.Img("Banner", root, UiKit.Art("btn_blank_red"), new Color(0.70f, 0.24f, 0.32f));
            UiKit.At(banner.rectTransform, -w * 0.5f + 190f, h * 0.5f - 70f, 330f, 92f);
            UiKit.Fill(UiKit.Label("Title", banner.transform, "STORE", 46, Color.white, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic).rectTransform);

            // what he has to spend
            var purseBack = UiKit.Img("Purse", root, UiKit.Pill, new Color(0.03f, 0.03f, 0.06f, 0.80f));
            UiKit.At(purseBack.rectTransform, w * 0.5f - 250f, h * 0.5f - 70f, 440f, 60f);
            UiKit.IconImg(purseBack.transform, UiKit.IconCoin, new Color(1f, 0.80f, 0.22f), -186f, 0f, 40f);
            var purse = UiKit.Label("Coins", purseBack.transform, "", 30, new Color(1f, 0.92f, 0.6f), TextAnchor.MiddleLeft);
            UiKit.At(purse.rectTransform, -74f, 0f, 170f, 44f);
            UiKit.IconImg(purseBack.transform, UiKit.IconDiamond, new Color(1f, 0.26f, 0.32f), 42f, 0f, 40f);
            var gems = UiKit.Label("Diamonds", purseBack.transform, "", 30, new Color(1f, 0.86f, 0.88f), TextAnchor.MiddleLeft);
            UiKit.At(gems.rectTransform, 142f, 0f, 150f, 44f);

            // the three sections
            var skinsRoot = UiKit.Fill(UiKit.Rect("Skins", root));
            var gemsRoot = UiKit.Fill(UiKit.Rect("Diamonds", root));
            var upRoot = UiKit.Fill(UiKit.Rect("Training", root));
            Text l1, l2, l3;
            var tabC = PillButton(root, "TRAINING", -235f, h * 0.5f - 70f, 190f, 58f, 23, () => StoreTab(2), out l3);
            var tabA = PillButton(root, "SKINS", -30f, h * 0.5f - 70f, 190f, 58f, 23, () => StoreTab(0), out l1);
            var tabB = PillButton(root, "DIAMONDS", 175f, h * 0.5f - 70f, 190f, 58f, 23, () => StoreTab(1), out l2);
            tabA.sound = tabB.sound = tabC.sound = "ui_click";

            // ---- skins
            int n = Skins.All.Length;
            const float gap = 12f;
            float cw = Mathf.Min(232f, (w - 70f - gap * (n - 1)) / n), ch = 470f;
            var preview = SkinPreview.Create(root.gameObject);
            var buttons = new UiButton[n]; var labels = new Text[n];
            Action refresh = null;
            for (int i = 0; i < n; i++)
            {
                int id = i;
                var skin = Skins.All[i];
                var card = UiKit.Img("Card" + i, skinsRoot, UiKit.Panel, Color.Lerp(Color.white, skin.rim, 0.8f), true);
                UiKit.At(card.rectTransform, (i - (n - 1) * 0.5f) * (cw + gap), -36f, cw, ch);
                var shot = UiKit.Rect("Preview", card.transform).gameObject.AddComponent<RawImage>();
                shot.texture = preview.texture; shot.uvRect = new Rect(i / (float)n, 0f, 1f / n, 1f); shot.raycastTarget = false;
                float pw = cw - 12f;
                UiKit.At(shot.rectTransform, 0f, 62f, pw, pw * 1.5f);
                UiKit.At(UiKit.Label("Name", card.transform, skin.name, 25, Color.white, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic).rectTransform, 0f, -ch * 0.5f + 116f, cw, 34f);
                buttons[i] = PillButton(card.transform, "", 0f, -ch * 0.5f + 54f, cw - 36f, 50f, 23, null, out labels[i]);
                buttons[i].onClick = () =>
                {
                    bool had = Progress.Owns(id);
                    if (!had && !Progress.Buy(id)) { Sfx.Play("ui_back", 0.9f, 0f); return; }      // not enough coins
                    Sfx.Play(had ? "ui_click" : "ui_confirm", 0.9f, 0f);
                    if (Progress.Skin != id) { Progress.Skin = id; GameRoot.NeedsRebuild = true; }
                    refresh();
                };
            }

            // ---- diamonds: free ones for watching an advert, three packs for money, and a way to turn diamonds into coins
            Color red = new Color(1f, 0.26f, 0.32f), gold = new Color(1f, 0.80f, 0.22f), green = new Color(0.16f, 0.62f, 0.28f), amber = new Color(0.96f, 0.62f, 0.12f);
            const int cards = 5;
            float dw = Mathf.Min(270f, (w - 80f - 14f * (cards - 1)) / cards), dh = 430f;
            var toast = UiKit.Label("Toast", gemsRoot, "", 34, new Color(1f, 0.95f, 0.7f, 0f));
            UiKit.At(toast.rectTransform, 0f, -dh * 0.5f - 66f, 900f, 44f);
            var fade = toast.gameObject.AddComponent<ToastFade>();
            UiButton tradeButton = null;
            Func<int, string, Color, RectTransform> gemCard = (slot, head, tint) =>
            {
                var c = UiKit.Img("Card" + slot, gemsRoot, UiKit.Panel, Color.Lerp(Color.white, tint, 0.75f), true);
                UiKit.At(c.rectTransform, (slot - (cards - 1) * 0.5f) * (dw + 14f), -36f, dw, dh);
                UiKit.At(UiKit.Label("Head", c.transform, head, 22, new Color(1f, 1f, 1f, 0.7f)).rectTransform, 0f, dh * 0.5f - 44f, dw, 30f);
                return c.rectTransform;
            };
            Text unused;
            {
                var c = gemCard(0, "FREE", green);
                UiKit.IconImg(c, UiKit.IconAdvert, Color.white, 0f, 62f, 120f);
                UiKit.At(UiKit.Label("Amount", c, "+" + Shop.AdReward, 54, Color.white).rectTransform, -20f, -62f, dw, 60f);
                UiKit.IconImg(c, UiKit.IconDiamond, red, 46f, -62f, 46f);
                PillButton(c, "WATCH AD", 0f, -dh * 0.5f + 54f, dw - 36f, 54f, 23, () =>
                    Shop.ShowAdvert(ok => { if (ok) { Sfx.Play("ui_confirm", 0.9f, 0f); fade.Show("+" + Shop.AdReward + " diamonds"); } refresh(); }), out unused).tint = green;
            }
            for (int i = 0; i < Shop.Packs.Length && i < 3; i++)
            {
                var pack = Shop.Packs[i];
                var c = gemCard(i + 1, i == 0 ? "HANDFUL" : i == 1 ? "POUCH" : "CHEST", red);
                float big = 96f + i * 22f;
                if (i > 0) UiKit.IconImg(c, UiKit.IconDiamond, red * 0.7f, -big * 0.36f, 52f, big * 0.74f);
                if (i > 1) UiKit.IconImg(c, UiKit.IconDiamond, red * 0.7f, big * 0.36f, 52f, big * 0.74f);
                UiKit.IconImg(c, UiKit.IconDiamond, red, 0f, 66f, big);
                UiKit.At(UiKit.Label("Amount", c, pack.diamonds.ToString("N0"), 54, Color.white).rectTransform, 0f, -62f, dw, 60f);
                PillButton(c, pack.price, 0f, -dh * 0.5f + 54f, dw - 36f, 54f, 26, () =>
                    Shop.Purchase(pack, ok => { if (ok) { Sfx.Play("ui_confirm", 0.9f, 0f); fade.Show("+" + pack.diamonds.ToString("N0") + " diamonds"); } refresh(); }), out unused).tint = amber;
            }
            {
                var c = gemCard(4, "TRADE", gold);
                UiKit.IconImg(c, UiKit.IconCoin, gold, 0f, 62f, 110f);
                UiKit.At(UiKit.Label("Amount", c, Shop.TradeCoins.ToString("N0"), 50, Color.white).rectTransform, 0f, -52f, dw, 56f);
                UiKit.At(UiKit.Label("Unit", c, "COINS", 20, new Color(1f, 1f, 1f, 0.7f)).rectTransform, 0f, -92f, dw, 26f);
                Text tl;
                tradeButton = PillButton(c, "FOR " + Shop.TradeCost + "     ", 0f, -dh * 0.5f + 54f, dw - 36f, 54f, 23, () =>
                {
                    if (Shop.Trade()) { Sfx.Play("ui_confirm", 0.9f, 0f); fade.Show("+" + Shop.TradeCoins.ToString("N0") + " coins"); }
                    else { Sfx.Play("ui_back", 0.9f, 0f); fade.Show("Not enough diamonds"); }
                    refresh();
                }, out tl);
                UiKit.IconImg(tradeButton.transform, UiKit.IconDiamond, Color.white, 52f, 0f, 30f);
            }
            // ---- training: what the hero can get better at, one level at a time, for coins
            int un = Upgrades.All.Length;
            float uw = Mathf.Min(330f, (w - 80f - 14f * (un - 1)) / un), uh = 470f;
            var upButtons = new UiButton[un]; var upLabels = new Text[un]; var upNow = new Text[un]; var upPips = new Image[un][];
            Sprite[] upIcons = { UiKit.Fist, UiKit.Icon(UiKit.IconSword), UiKit.Throw, null };
            Color[] upTints = { new Color(1f, 0.62f, 0.25f), new Color(0.55f, 0.80f, 1f), new Color(0.50f, 0.90f, 0.80f), red };
            for (int i = 0; i < un; i++)
            {
                int id = i;
                var up = Upgrades.All[i];
                var c = UiKit.Img("Up" + i, upRoot, UiKit.Panel, Color.Lerp(Color.white, upTints[i], 0.72f), true);
                UiKit.At(c.rectTransform, (i - (un - 1) * 0.5f) * (uw + 14f), -36f, uw, uh);
                UiKit.At(UiKit.Label("Head", c.transform, up.name, 25, Color.white, TextAnchor.MiddleCenter, FontStyle.BoldAndItalic).rectTransform, 0f, uh * 0.5f - 46f, uw, 32f);
                if (upIcons[i] != null) UiKit.At(UiKit.Img("Icon", c.transform, upIcons[i], Color.white).rectTransform, 0f, 104f, 104f, 104f);
                else
                {
                    UiKit.At(UiKit.Img("Icon", c.transform, UiKit.Dot, red).rectTransform, 0f, 104f, 98f, 98f);
                    UiKit.At(UiKit.Img("Bar", c.transform, UiKit.Pill, Color.white).rectTransform, 0f, 104f, 56f, 16f);
                    UiKit.At(UiKit.Img("Bar", c.transform, UiKit.Pill, Color.white).rectTransform, 0f, 104f, 16f, 56f);
                }
                upNow[i] = UiKit.Label("Now", c.transform, "", 32, Color.white);
                UiKit.At(upNow[i].rectTransform, 0f, 18f, uw, 44f);
                var what = UiKit.Label("What", c.transform, up.what, 18, new Color(1f, 1f, 1f, 0.72f), TextAnchor.MiddleCenter, FontStyle.Italic);
                what.horizontalOverflow = HorizontalWrapMode.Wrap;
                UiKit.At(what.rectTransform, 0f, -38f, uw - 44f, 52f);
                upPips[i] = new Image[up.Max];
                float pw = Mathf.Min(22f, (uw - 56f) / up.Max - 4f);
                for (int k = 0; k < up.Max; k++)
                {
                    upPips[i][k] = UiKit.Img("Pip", c.transform, UiKit.Pill, Color.white);
                    UiKit.At(upPips[i][k].rectTransform, (k - (up.Max - 1) * 0.5f) * (pw + 4f), -98f, pw, 10f);
                }
                upButtons[i] = PillButton(c.transform, "", 0f, -uh * 0.5f + 54f, uw - 36f, 54f, 24, null, out upLabels[i]);
                UiKit.IconImg(upButtons[i].transform, UiKit.IconCoin, Color.white, -(uw - 36f) * 0.5f + 34f, 0f, 30f);
                upButtons[i].onClick = () =>
                {
                    if (Upgrades.Buy(id)) { Sfx.Play("ui_confirm", 0.9f, 0f); GameRoot.NeedsRebuild = true; }      // the stage waiting behind the menu is rebuilt with the stronger hero
                    else Sfx.Play("ui_back", 0.9f, 0f);
                    refresh();
                };
            }
            var upNote = UiKit.Label("Note", upRoot, "Coins come from every enemy beaten and every stage cleared. Stars pay more.", 19, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleCenter, FontStyle.Italic);
            UiKit.At(upNote.rectTransform, 0f, -uh * 0.5f - 66f, 900f, 28f);

            if (!Shop.Live)
            {
                var note = UiKit.Label("Test", gemsRoot, "TEST MODE   The store account and adverts are not connected yet, so these buttons add diamonds without charging anything or showing an advert.",
                    19, new Color(1f, 0.90f, 0.62f, 0.9f), TextAnchor.MiddleCenter, FontStyle.Italic);
                note.horizontalOverflow = HorizontalWrapMode.Wrap;
                UiKit.At(note.rectTransform, 0f, dh * 0.5f + 2f, Mathf.Min(w - 120f, 1300f), 30f);
            }

            int shown = -1;
            refresh = () =>
            {
                purse.text = Progress.Coins.ToString("N0");
                gems.text = Progress.Diamonds.ToString("N0");
                for (int i = 0; i < n; i++)
                {
                    bool own = Progress.Owns(i), worn = Progress.Skin == i;
                    labels[i].text = worn ? "EQUIPPED" : own ? "SELECT" : Skins.All[i].price.ToString("N0");
                    buttons[i].tint = worn ? green : own ? new Color(0.30f, 0.30f, 0.38f) : Progress.Coins >= Skins.All[i].price ? amber : new Color(0.55f, 0.40f, 0.20f);
                }
                if (tradeButton != null) tradeButton.tint = Progress.Diamonds >= Shop.TradeCost ? amber : new Color(0.55f, 0.40f, 0.20f);
                for (int i = 0; i < un; i++)
                {
                    var up = Upgrades.All[i];
                    int lv = Upgrades.Level(i), cost = Upgrades.Cost(i);
                    upNow[i].text = lv < up.Max ? up.show(lv) + "   >   " + up.show(lv + 1) : up.show(lv);
                    upLabels[i].text = cost < 0 ? "MAX" : "   " + cost.ToString("N0");
                    upButtons[i].tint = cost < 0 ? green : Progress.Coins >= cost ? amber : new Color(0.55f, 0.40f, 0.20f);
                    for (int k = 0; k < up.Max; k++) upPips[i][k].color = k < lv ? gold : new Color(1f, 1f, 1f, 0.18f);
                }
                if (Hud.I != null) { Hud.I.SetCoins(Progress.Coins); Hud.I.SetDiamonds(Progress.Diamonds); }
            };
            _storeTab = t =>
            {
                if (root == null) return;
                shown = Mathf.Clamp(t, 0, 2);
                skinsRoot.gameObject.SetActive(shown == 0); gemsRoot.gameObject.SetActive(shown == 1); upRoot.gameObject.SetActive(shown == 2);
                Color off = new Color(0.20f, 0.19f, 0.25f);
                tabA.tint = shown == 0 ? UiKit.Red : off; tabB.tint = shown == 1 ? UiKit.Red : off; tabC.tint = shown == 2 ? UiKit.Red : off;
                refresh();
            };
            _storeTab(tab);

            Plate(root, false, "BACK", -h * 0.5f + 52f, () => Back(), 0.66f).sound = null;
            Open(root);
        }

        public static void Confirm(Transform parent, string question, string yes, Action onYes)
        {
            Frame(parent, question, 760f, 420f, out var box);
            Plate(box, true, yes, -8f, onYes, 0.66f);
            Plate(box, false, "CANCEL", -128f, () => Back(), 0.74f).sound = null;
        }

        public static void Paused(Transform parent, Action resume, Action settings, Action toMenu)
        {
            Frame(parent, "PAUSED", 700f, 600f, out var box);
            Plate(box, true, "RESUME", 92f, resume, 0.74f).sound = "ui_confirm";
            Plate(box, false, "SETTINGS", -38f, settings);
            Plate(box, false, "MAIN MENU", -128f, toMenu);
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.UI;

namespace LittleNinja
{
    /// <summary>
    /// The twenty stages of one world, four rows of five. A stage opens when the one before it is cleared and keeps the
    /// best stars won on it; the last is the world's boss. Along the top: the stars held in this world and how many more
    /// open the next one. Tap a stage to play it; arrows and Enter work as well.
    /// </summary>
    public class StageSelect : MonoBehaviour
    {
        public static StageSelect Live { get; private set; }
        const int Cols = 5, Rows = 4;

        int _world, _sel;
        Action<int> _onPick;
        PanelAnim _anim;
        UiButton[] _tiles;
        Image[] _rings;
        float _age;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Live = null; }

        public static StageSelect Open(RectTransform parent, int world, Action<int> onPick)
        {
            var root = UiKit.Fill(UiKit.Rect("Panel_STAGES", parent));
            var ss = root.gameObject.AddComponent<StageSelect>();
            ss._world = Mathf.Clamp(world, 1, Progress.LevelCount); ss._onPick = onPick;
            ss.Build(root, parent);
            ss._anim = Panels.Open(root);
            Live = ss;
            return ss;
        }

        static void Shade(Text t, float a = 0.7f)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, a); s.effectDistance = new Vector2(1.5f, -2f);
        }

        void Build(RectTransform root, RectTransform parent)
        {
            var area = parent.rect;
            float w = area.width > 100f ? area.width : 1513f, h = area.height > 100f ? area.height : 851f;
            float left = -w * 0.5f, right = w * 0.5f, top = h * 0.5f, bottom = -h * 0.5f;
            var def = Levels.Get(_world);
            Color gold = new Color(1f, 0.80f, 0.22f);

            // ---- the world itself, out of focus and dimmed, behind everything
            UiKit.Fill(UiKit.Img("Base", root, null, UiKit.Ink, true).rectTransform);
            var pic = UiKit.Rect("Picture", root).gameObject.AddComponent<RawImage>();
            pic.texture = Worlds.Blur(def.art); pic.raycastTarget = false; pic.color = new Color(0.62f, 0.62f, 0.70f);
            UiKit.At(pic.rectTransform, 0f, 0f, Mathf.Max(w, h * 2f), Mathf.Max(h, w * 0.5f));
            UiKit.Fill(UiKit.Img("Wash", root, null, new Color(0.03f, 0.03f, 0.06f, 0.52f)).rectTransform);

            // ---- heading
            var kicker = UiKit.Label("Kicker", root, "W O R L D   " + _world.ToString("00"), 20, gold, TextAnchor.MiddleLeft);
            UiKit.At(kicker.rectTransform, left + 70f + 300f, top - 48f, 600f, 28f); Shade(kicker);
            var name = UiKit.Label("Name", root, def.name, 60, Color.white, TextAnchor.MiddleLeft, FontStyle.BoldAndItalic);
            UiKit.At(name.rectTransform, left + 70f + 400f, top - 98f, 800f, 72f); Shade(name);
            var title = UiKit.Label("Title", root, def.title + ".  " + def.blurb, 20, new Color(1f, 1f, 1f, 0.82f), TextAnchor.MiddleLeft, FontStyle.Italic);
            UiKit.At(title.rectTransform, left + 70f + 450f, top - 146f, 900f, 28f); Shade(title);

            // ---- back
            var back = UiKit.Img("Back", root, UiKit.Pill, UiKit.Ink, true);
            UiKit.At(back.rectTransform, right - 132f, top - 62f, 176f, 58f);
            UiKit.IconImg(back.transform, UiKit.IconBack, Color.white, -44f, 0f, 30f);
            UiKit.At(UiKit.Label("Label", back.transform, "BACK", 25, Color.white).rectTransform, 22f, 0f, 100f, 40f);
            var bb = back.gameObject.AddComponent<UiButton>(); bb.tint = UiKit.Ink; bb.sound = null; bb.onClick = () => Panels.Back();

            // ---- the stars of this world, and the mark at thirty where the next world opens
            int stars = Progress.WorldStars(_world), all = Progress.StagesPerWorld * 3;
            float barW = 420f, bx = right - 132f - 176f * 0.5f - 40f - barW * 0.5f, by = top - 62f;
            var purse = UiKit.Img("Stars", root, UiKit.Pill, new Color(0.075f, 0.065f, 0.09f, 0.92f));
            UiKit.At(purse.rectTransform, bx, by, barW + 40f, 58f);
            UiKit.IconImg(purse.transform, UiKit.IconStar, gold, -barW * 0.5f + 12f, 0f, 34f);
            var count = UiKit.Label("Count", purse.transform, stars + " / " + all, 24, new Color(1f, 0.94f, 0.80f), TextAnchor.MiddleLeft);
            UiKit.At(count.rectTransform, -barW * 0.5f + 40f + 60f, 0f, 120f, 36f);
            float tw = 200f, tx = barW * 0.5f - tw * 0.5f - 6f;
            UiKit.At(UiKit.Img("Track", purse.transform, UiKit.Pill, new Color(1f, 1f, 1f, 0.16f)).rectTransform, tx, 0f, tw, 12f);
            var fill = UiKit.Img("Fill", purse.transform, UiKit.Pill, gold).rectTransform;
            float fw = Mathf.Max(12f, tw * Mathf.Clamp01(stars / (float)all));
            UiKit.At(fill, tx - tw * 0.5f + fw * 0.5f, 0f, fw, 12f);
            UiKit.At(UiKit.Img("Mark", purse.transform, null, Color.white).rectTransform, tx - tw * 0.5f + tw * Progress.StarsToOpen / all, 0f, 3f, 26f);

            // ---- what the stars are for
            string rule;
            if (_world >= Progress.LevelCount) rule = "The last world. The masked one waits at stage 20.";
            else if (Progress.WorldOpen(_world + 1)) rule = "WORLD " + (_world + 1) + "  " + Levels.Get(_world + 1).name + " is open.";
            else rule = (Progress.StarsToOpen - stars) + " more stars here open WORLD " + (_world + 1) + "  " + Levels.Get(_world + 1).name + ".";
            var need = UiKit.Label("Rule", root, rule, 21, new Color(1f, 0.92f, 0.70f), TextAnchor.MiddleRight, FontStyle.Italic);
            UiKit.At(need.rectTransform, right - 44f - 400f, top - 118f, 800f, 28f); Shade(need);

            // ---- the stages
            float gap = 16f, gridW = Mathf.Min(w - 150f, 1320f), tileW = (gridW - gap * (Cols - 1)) / Cols, tileH = Mathf.Min(122f, (h - 300f - gap * (Rows - 1)) / Rows);
            float gy = top - 196f - tileH * 0.5f;
            int next = Progress.NextStage(_world);
            _sel = Mathf.Clamp((GameRoot.Level == _world ? Mathf.Max(GameRoot.Stage, 1) : next) - 1, 0, Progress.StagesPerWorld - 1);
            if (!Progress.StageOpen(_world, _sel + 1)) _sel = next - 1;
            _tiles = new UiButton[Progress.StagesPerWorld]; _rings = new Image[Progress.StagesPerWorld];
            for (int i = 0; i < Progress.StagesPerWorld; i++)
            {
                int stage = i + 1;
                bool open = Progress.StageOpen(_world, stage), boss = Stages.IsBoss(stage);
                int got = Progress.StageStars(_world, stage);
                Color tint = !open ? new Color(0.10f, 0.10f, 0.13f, 0.88f) : boss ? new Color(0.50f, 0.10f, 0.12f) : got > 0 ? new Color(0.16f, 0.17f, 0.24f) : new Color(0.24f, 0.22f, 0.30f);
                var tile = UiKit.Img("Stage" + stage, root, UiKit.Panel, tint, true);
                UiKit.At(tile.rectTransform, (i % Cols - (Cols - 1) * 0.5f) * (tileW + gap), gy - (i / Cols) * (tileH + gap), tileW, tileH);
                var b = tile.gameObject.AddComponent<UiButton>();
                b.tint = tint; b.sound = open ? "ui_confirm" : "ui_back";
                b.onClick = () => Pick(stage);
                _tiles[i] = b;
                var num = UiKit.Label("Number", tile.transform, boss ? "BOSS" : stage.ToString(), boss ? 34 : 46, open ? Color.white : new Color(1f, 1f, 1f, 0.35f), TextAnchor.MiddleLeft, FontStyle.BoldAndItalic);
                UiKit.At(num.rectTransform, -tileW * 0.5f + 22f + 80f, tileH * 0.5f - 38f, 160f, 54f);
                if (boss) { var who = UiKit.Label("Who", tile.transform, Stages.Boss(_world).title, 15, new Color(1f, 0.85f, 0.7f, open ? 0.95f : 0.4f), TextAnchor.MiddleLeft, FontStyle.Italic); UiKit.At(who.rectTransform, -tileW * 0.5f + 22f + 110f, -2f, 220f, 22f); }
                else { var lab = UiKit.Label("Label", tile.transform, _world + "-" + stage, 16, new Color(1f, 1f, 1f, open ? 0.55f : 0.25f), TextAnchor.MiddleRight); UiKit.At(lab.rectTransform, tileW * 0.5f - 18f - 40f, tileH * 0.5f - 26f, 80f, 22f); }
                if (open) Panels.Stars(tile.transform, -tileW * 0.5f + 20f, -tileH * 0.5f + 28f, 30f, got, 1.1f, TextAnchor.MiddleLeft);
                else UiKit.IconImg(tile.transform, UiKit.IconLock, new Color(1f, 1f, 1f, 0.45f), tileW * 0.5f - 40f, -tileH * 0.5f + 34f, 36f);
                if (open && stage == next && got == 0)
                {
                    var play = UiKit.Label("Play", tile.transform, "PLAY", 18, gold, TextAnchor.MiddleRight);
                    UiKit.At(play.rectTransform, tileW * 0.5f - 18f - 50f, -tileH * 0.5f + 28f, 100f, 24f);
                }
                _rings[i] = UiKit.Img("Ring", tile.transform, UiKit.Frame, new Color(1f, 0.80f, 0.22f, 0f));
                UiKit.Fill(_rings[i].rectTransform);
            }

            // ---- the dojo: training, skins, diamonds
            var dojo = UiKit.Img("Dojo", root, UiKit.Pill, UiKit.Ink, true);
            UiKit.At(dojo.rectTransform, right - 216f, bottom + 54f, 344f, 62f);
            UiKit.IconImg(dojo.transform, UiKit.IconTorii, new Color(1f, 0.84f, 0.55f), -128f, 0f, 36f);
            UiKit.At(UiKit.Label("Label", dojo.transform, "VISIT THE DOJO", 25, Color.white).rectTransform, 26f, 0f, 250f, 40f);
            var db = dojo.gameObject.AddComponent<UiButton>(); db.tint = UiKit.Ink; db.onClick = () => Panels.Store(parent, 2);
            var hint = UiKit.Label("Hint", root, "Train his fists, blade, throw and health", 18, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleRight, FontStyle.Italic);
            UiKit.At(hint.rectTransform, right - 216f - 344f * 0.5f - 220f, bottom + 54f, 420f, 26f); Shade(hint);
            var tip = UiKit.Label("Tip", root, "Three stars: reach the gate with most of your health.   Traps kill at a touch.", 18, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleLeft, FontStyle.Italic);
            UiKit.At(tip.rectTransform, left + 70f + 360f, bottom + 54f, 720f, 26f); Shade(tip);
        }

        public void Pick(int stage)
        {
            if (!Progress.StageOpen(_world, stage)) return;
            if (_onPick != null) _onPick(stage);
        }

        void Update()
        {
            _age += Time.unscaledDeltaTime;
            float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 5f);
            for (int i = 0; i < _rings.Length; i++) _rings[i].color = new Color(1f, 0.80f, 0.22f, i == _sel ? pulse : 0f);
            if (!Panels.IsTop(_anim) || _age < 0.25f) return;
            int dx = MenuInput.StepX, dy = MenuInput.StepY;
            if (dx != 0 || dy != 0)
            {
                int c = Mathf.Clamp(_sel % Cols + dx, 0, Cols - 1), r = Mathf.Clamp(_sel / Cols - dy, 0, Rows - 1);
                int to = r * Cols + c;
                if (to != _sel) { _sel = to; Sfx.Play("ui_hover", 0.5f, 0f); }
            }
            if (MenuInput.Submit) { if (Progress.StageOpen(_world, _sel + 1)) { Sfx.Play("ui_confirm", 0.9f, 0f); Pick(_sel + 1); } else Sfx.Play("ui_back", 0.9f, 0f); }
        }

        void OnDestroy() { if (Live == this) Live = null; }
    }
}

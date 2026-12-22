using System;
using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>Light and furniture of one region. The Blender-built objects it uses are filled in by Dress.Setup.</summary>
    public class Theme
    {
        public Color lightUp, shade, mist, deep, card = Color.white;
        public Color[] drift;                 // what floats through the air: leaves, petals, embers, snow
        public string platform = "Platform", platformHigh, grass = "Grass";
        public string[] hazards = { "Spikes" }, drops = { "Open" };
        public float grassEvery = 3f;
        public bool gate, dressed;
        public Scatter[] scatter;
        public Piece[] pieces;
    }

    public class Spawn { public float x, y; public EnemyKind kind; }

    /// <summary>A stretch of ground at one height.</summary>
    public class Terrace { public float x0, x1, y; }

    /// <summary>One world of the story (its names, opening line, music, painting), or one stage of it as Stages.Def fills it in.</summary>
    public class LevelDef
    {
        public int number, art;               // number: the world, 1 to 8; art: the painting in Resources/Worlds
        public int stage = 1;                 // 1 to 20 within the world
        public int traps = 2;                 // how many of every six things on the road are traps
        public int gapChance = 64;            // how often (in a hundred) the ground changes between them: a step, a cliff, a pit
        public Might might = Might.Base;      // how strong this stage's enemies are
        public string name, title, blurb, intro, music = "music_hometown", ambience = "amb_street", clearNote, tip;
        public float musicPitch = 1f, length = 90f;
        public EnemyKind[] mix = { EnemyKind.Grunt };
        public int enemies = 8;
        public EnemyKind boss;
        public Theme theme;
    }

    /// <summary>The gate at the end of a stage. Barred until every enemy on the stage is down.</summary>
    public class ExitGate : MonoBehaviour
    {
        public bool open = true;
        GameObject _bars; Transform _glow; float _t;

        public static ExitGate Create(Transform root, float x, float y, bool locked)
        {
            var go = new GameObject("ExitGate");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(x, y, 0f);
            var g = go.AddComponent<ExitGate>();
            Color dark = new Color(0.10f, 0.08f, 0.12f);
            Props.Dummy("Torii", go.transform, x, y, 0.9f, 0.82f);
            var glow = new GameObject("Glow");
            glow.transform.SetParent(go.transform, false);
            glow.transform.localPosition = new Vector3(0f, 1.7f, 1.0f); glow.transform.localScale = new Vector3(2.4f, 3.2f, 1f);
            glow.AddComponent<MeshFilter>().sharedMesh = MeshGen.Quad;
            glow.AddComponent<MeshRenderer>().sharedMaterial = Mats.Sprite(new Color(1f, 0.9f, 0.55f, 0.16f));
            glow.AddComponent<Card>().bias = -3;
            g._glow = glow.transform;
            if (locked)
            {
                g.open = false;
                g._bars = new GameObject("Bars") { layer = Layers.Ground };
                g._bars.transform.SetParent(go.transform, false);
                g._bars.transform.localPosition = new Vector3(-1.2f, 7f, 0f);
                g._bars.AddComponent<BoxCollider2D>().size = new Vector2(0.5f, 14f);
                for (int i = -2; i <= 2; i++)
                {
                    var bar = new GameObject("Bar");
                    bar.transform.SetParent(g._bars.transform, false);
                    bar.transform.localPosition = new Vector3(0f, -4.8f, i * 0.3f); bar.transform.localScale = new Vector3(0.12f, 4.4f, 0.12f);
                    bar.AddComponent<MeshFilter>().sharedMesh = MeshGen.Cube;
                    var mr = bar.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = Mats.Unlit(dark);
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                glow.SetActive(false);
            }
            return g;
        }

        public void Open()
        {
            if (open) return;
            open = true;
            if (_bars != null) Destroy(_bars);
            _glow.gameObject.SetActive(true);
            Sfx.Play("checkpoint", 0.9f);
        }

        void Update()
        {
            _t += Time.deltaTime;
            if (_glow != null) _glow.localScale = new Vector3(2.4f + Mathf.Sin(_t * 2.2f) * 0.15f, 3.2f, 1f);
        }
    }

    /// <summary>Plain timber pieces built from boxes: posts, beams, the frames that hold decks and blades up.</summary>
    public static class Deco
    {
        static Transform _root;
        public static void Begin(Transform root, Color fog) { _root = root; }

        public static Transform Box(float x, float y, float z, float sx, float sy, float sz, Color c, float rz = 0f)
        {
            var go = new GameObject("Deco");
            go.transform.SetParent(_root, false);
            go.transform.position = new Vector3(x, y, z); go.transform.localScale = new Vector3(sx, sy, sz); go.transform.rotation = Quaternion.Euler(0f, 0f, rz);
            go.AddComponent<MeshFilter>().sharedMesh = MeshGen.Cube;
            var mr = go.AddComponent<MeshRenderer>();
            Color32 q = c;
            q.r = (byte)(q.r & 0xF8); q.g = (byte)(q.g & 0xF8); q.b = (byte)(q.b & 0xF8);       // fewer distinct materials
            mr.sharedMaterial = Mats.Unlit(q);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go.transform;
        }

        /// <summary>Two posts and a cross of braces standing behind a deck, from the ground up to it.</summary>
        public static void Scaffold(float xMid, float width, float yTop, float yBase, Color wood)
        {
            float hgt = yTop - yBase;
            if (hgt < 0.8f) return;
            Color dark = Color.Lerp(wood, Color.black, 0.55f);
            float half = width * 0.5f - 0.35f, z = 1.05f;
            Box(xMid - half, yBase + hgt * 0.5f, z, 0.20f, hgt, 0.20f, dark); Box(xMid + half, yBase + hgt * 0.5f, z, 0.20f, hgt, 0.20f, dark);
            float diag = Mathf.Sqrt(4f * half * half + hgt * hgt * 0.64f), ang = Mathf.Atan2(hgt * 0.8f, 2f * half) * Mathf.Rad2Deg;
            Box(xMid, yBase + hgt * 0.5f, z + 0.02f, diag, 0.11f, 0.11f, dark, ang); Box(xMid, yBase + hgt * 0.5f, z + 0.04f, diag, 0.11f, 0.11f, dark, -ang);
            Box(xMid, yTop - 0.10f, z, width - 0.3f, 0.16f, 0.22f, dark);
        }
    }

    /// <summary>The eight regions, and the code that lays one out.</summary>
    public static class Levels
    {
        static Color[] C(params float[] v)
        {
            var c = new Color[v.Length / 3];
            for (int i = 0; i < c.Length; i++) c[i] = new Color(v[i * 3], v[i * 3 + 1], v[i * 3 + 2], 0.95f);
            return c;
        }

        public static readonly LevelDef[] All =
        {
            new LevelDef
            {
                number = 1, art = 1, name = "HOME TOWN", title = "The Vanishing", blurb = "The quiet street where it all began.", intro = "",
                music = "music_hometown", ambience = "amb_street", enemies = 6, length = 74f,
                theme = new Theme { lightUp = new Color(1f, 0.74f, 0.52f), shade = new Color(0.36f, 0.24f, 0.34f), mist = new Color(0.80f, 0.60f, 0.58f), deep = new Color(0.15f, 0.08f, 0.11f),
                    card = new Color(1f, 0.90f, 0.84f), drift = C(0.80f, 0.10f, 0.10f, 0.93f, 0.26f, 0.12f, 0.60f, 0.07f, 0.10f) },
            },
            new LevelDef
            {
                number = 2, art = 4, name = "EMERALD FOREST", title = "Green Shadows", blurb = "The trail leads into the old forest.",
                intro = "The trail leads into the old forest.\nHe carries a blade now: cut with it, thrust with it, throw it.", music = "music_bamboo_explore", ambience = "amb_bamboo",
                mix = new[] { EnemyKind.Grunt, EnemyKind.Grunt, EnemyKind.Assassin }, enemies = 8, length = 90f,
                theme = new Theme { lightUp = new Color(1f, 0.98f, 0.80f), shade = new Color(0.24f, 0.38f, 0.40f), mist = new Color(0.58f, 0.82f, 0.82f), deep = new Color(0.05f, 0.13f, 0.13f),
                    card = new Color(0.95f, 1f, 0.95f), drift = C(0.45f, 0.75f, 0.25f, 0.70f, 0.86f, 0.35f, 0.30f, 0.55f, 0.20f) },
            },
            new LevelDef
            {
                number = 3, art = 8, name = "MOUNTAIN TEMPLE", title = "Temple Guardian", blurb = "A thousand lanterns guard the mountain road.",
                intro = "A temple of a thousand lanterns guards the mountain road.", music = "music_bamboo_explore", musicPitch = 0.9f, ambience = "amb_bamboo",
                mix = new[] { EnemyKind.Grunt, EnemyKind.Grunt, EnemyKind.Brute }, enemies = 7, length = 106f,
                theme = new Theme { lightUp = new Color(0.95f, 0.76f, 0.96f), shade = new Color(0.30f, 0.24f, 0.46f), mist = new Color(0.56f, 0.46f, 0.76f), deep = new Color(0.09f, 0.06f, 0.17f),
                    card = new Color(0.86f, 0.80f, 0.98f), drift = C(1f, 0.55f, 0.80f, 0.98f, 0.72f, 0.88f, 0.90f, 0.40f, 0.70f) },
            },
            new LevelDef
            {
                number = 4, art = 6, name = "DESERT RUINS", title = "Sand and Steel", blurb = "Blade in hand, across the land of the dead kings.",
                intro = "Blade in hand, he crosses the land of the dead kings.", music = "music_bamboo_combat", ambience = "amb_bamboo",
                mix = new[] { EnemyKind.Swordsman, EnemyKind.Grunt, EnemyKind.Swordsman }, enemies = 9, length = 98f,
                theme = new Theme { lightUp = new Color(1f, 0.82f, 0.54f), shade = new Color(0.40f, 0.28f, 0.30f), mist = new Color(0.88f, 0.68f, 0.48f), deep = new Color(0.19f, 0.11f, 0.07f),
                    card = new Color(1f, 0.92f, 0.80f), drift = C(0.95f, 0.80f, 0.50f, 0.85f, 0.62f, 0.34f, 1f, 0.90f, 0.66f) },
            },
            new LevelDef
            {
                number = 5, art = 7, name = "SNOW MOUNTAIN", title = "Frozen Pass", blurb = "The trail climbs into the ice.",
                intro = "The trail climbs into the ice.\nThe Shadow Sword is his now.", music = "music_hometown", musicPitch = 1.08f, ambience = "amb_bamboo",
                mix = new[] { EnemyKind.Swordsman, EnemyKind.Assassin, EnemyKind.Brute }, enemies = 10, length = 102f,
                theme = new Theme { lightUp = new Color(0.82f, 0.93f, 1f), shade = new Color(0.24f, 0.36f, 0.56f), mist = new Color(0.58f, 0.80f, 0.96f), deep = new Color(0.05f, 0.11f, 0.23f),
                    card = new Color(0.86f, 0.93f, 1f), drift = C(1f, 1f, 1f, 0.85f, 0.93f, 1f, 0.95f, 0.98f, 1f) },
            },
            new LevelDef
            {
                number = 6, art = 3, name = "VOLCANO", title = "Ash Forge", blurb = "Where the masked one's army is forged.",
                intro = "Smoke marks the forge where the masked one's army is made.", music = "music_bamboo_combat", musicPitch = 0.92f, ambience = "amb_street",
                mix = new[] { EnemyKind.Swordsman, EnemyKind.Brute, EnemyKind.Assassin, EnemyKind.Swordsman }, enemies = 11, length = 106f,
                theme = new Theme { lightUp = new Color(1f, 0.62f, 0.38f), shade = new Color(0.34f, 0.18f, 0.20f), mist = new Color(0.72f, 0.36f, 0.30f), deep = new Color(0.15f, 0.04f, 0.04f),
                    card = new Color(1f, 0.82f, 0.74f), drift = C(1f, 0.55f, 0.15f, 1f, 0.80f, 0.30f, 0.95f, 0.30f, 0.10f) },
            },
            new LevelDef
            {
                number = 7, art = 5, name = "SPIRIT GATE", title = "Sky Wardens", blurb = "Beyond the fire, the old gates still hum.",
                intro = "Beyond the fire, the old gates still hum.\nHe is close now.", music = "music_bamboo_explore", musicPitch = 0.8f, ambience = "amb_street",
                mix = new[] { EnemyKind.Assassin, EnemyKind.Swordsman, EnemyKind.Brute }, enemies = 12, length = 106f,
                theme = new Theme { lightUp = new Color(0.80f, 0.82f, 1f), shade = new Color(0.26f, 0.26f, 0.52f), mist = new Color(0.52f, 0.54f, 0.84f), deep = new Color(0.06f, 0.06f, 0.19f),
                    card = new Color(0.84f, 0.86f, 1f), drift = C(0.90f, 0.45f, 1f, 0.45f, 0.90f, 1f, 0.75f, 0.60f, 1f) },
            },
            new LevelDef
            {
                number = 8, art = 2, name = "SHADOW CASTLE", title = "The Masked One", blurb = "The last gate. He is waiting.",
                intro = "The last gate.\nThe masked one is waiting.", music = "music_bamboo_combat", musicPitch = 1.05f, ambience = "amb_street",
                mix = new[] { EnemyKind.Swordsman, EnemyKind.Assassin, EnemyKind.Brute }, enemies = 9, length = 114f,
                theme = new Theme { lightUp = new Color(0.82f, 0.80f, 1f), shade = new Color(0.24f, 0.24f, 0.50f), mist = new Color(0.50f, 0.52f, 0.82f), deep = new Color(0.05f, 0.05f, 0.17f),
                    card = new Color(0.82f, 0.82f, 1f), drift = C(0.75f, 0.40f, 1f, 0.55f, 0.35f, 0.90f, 0.90f, 0.60f, 1f) },
            },
        };

        public static LevelDef Get(int number) { return All[Mathf.Clamp(number, 1, All.Length) - 1]; }

        /// <summary>Build a region: ground at several heights, what stands on it, scenery, the painting behind, the exit gate. Returns the camera limits.</summary>
        public static Rect Create(LevelDef def, Transform root, Camera cam, List<Spawn> spawns, out ExitGate gate)
        {
            var th = def.theme;
            Dress.Setup(def);
            Deco.Begin(root, th.mist);
            Props.Light(Color.Lerp(Color.white, th.lightUp, 0.55f) * 1.18f, Color.Lerp(th.shade, new Color(0.5f, 0.5f, 0.6f), 0.35f) * 1.15f, new Color(th.mist.r, th.mist.g, th.mist.b, 0f), th.card);
            Dress.Begin();
            var rock = LevelBuilder.RockMat(th);
            var terraces = new List<Terrace>();
            Rect bounds; float gateX, gateY;
            if (def.number == 1 && def.stage == 1) { bounds = HomeTown.Build(root, rock, terraces, spawns); gateX = 70.5f; gateY = 0f; }
            else bounds = Lay(def, root, rock, terraces, spawns, out gateX, out gateY);
            gate = ExitGate.Create(root, gateX, gateY, true);        // barred until the stage is cleared of enemies

            Worlds.Release('w');
            var art = Worlds.Backdrop(def.art);
            if (art != null) WorldBackdrop.Create(root, cam, art, bounds.xMin, bounds.xMax, th.mist, th.deep);
            cam.backgroundColor = th.deep;
            Dress.Scenery(def, new System.Random(4000 + def.number * 31 + def.stage * 613), root, terraces);
            LeafFall.Create(root, cam, 14, th.drift);
            return bounds;
        }

        /// <summary>
        /// Lay out one of the generated regions. The road is a run of terraces at three heights joined by steps, cliffs with
        /// ladders, and drops full of spikes; on each stretch stands one kind of obstacle, dealt like cards so every region
        /// shows each kind before one repeats. The gaps in between are where the fights happen.
        /// </summary>
        static Rect Lay(LevelDef def, Transform root, Material rock, List<Terrace> terraces, List<Spawn> spawns, out float gateX, out float gateY)
        {
            var th = def.theme;
            var rng = new System.Random(1000 + def.number * 77 + def.stage * 131);
            Func<float> rnd = () => (float)rng.NextDouble();
            float x0 = -12f, x1 = def.length + 8f;
            Color wc = new Color(0.46f, 0.30f, 0.24f);
            var open = new List<Vector3>();              // free stretches: from, to, height
            float h = 0f, tStart = x0;
            float x = 11f, end = def.length - (def.boss != null ? 36f : 12f), prev = 6f;
            int trap = 0, drop = 0; bool gated = false;
            var bag = new List<int>();
            while (x < end)
            {
                float w = 0f;
                if (bag.Count == 0)
                {
                    bag.AddRange(new[] { 0, 1, 2, 4 });
                    for (int i = 0; i < def.traps; i++) bag.Add(3);
                    for (int i = bag.Count - 1; i > 0; i--) { int j = rng.Next(0, i + 1); int tmp = bag[i]; bag[i] = bag[j]; bag[j] = tmp; }
                }
                int pick = bag[bag.Count - 1]; bag.RemoveAt(bag.Count - 1);
                if (pick == 3 && x < 20f) { bag.Insert(0, 3); pick = 4; }        // no traps in the first steps of a region: that is where the first fight is
                if (th.gate && !gated && x > def.length * 0.45f) { pick = 9; gated = true; }
                switch (pick)
                {
                    case 0:     // crates and barrels: jump them or break them open
                    {
                        int k = 1 + rng.Next(0, 3);
                        for (int i = 0; i < k; i++) Props.Spawn(rng.Next(0, 3) == 0 ? "Barrel" : "Crate", root, x + 0.55f + i * 1.1f, h, 0f, 1f, rng.Next(0, 2) == 0);
                        if (k >= 2 && rng.Next(0, 2) == 0) Props.Spawn("Crate", root, x + 0.55f + 1.1f * (k - 1), h + 1.0f);
                        if (rng.Next(0, 2) == 0) Props.Spawn("Jar", root, x + k * 1.1f + 0.55f, h);
                        w = 1.1f * k + 0.9f;
                        break;
                    }
                    case 1:     // an outcrop of rock to climb over, sometimes in two steps
                    {
                        bool two = rng.Next(0, 2) == 0;
                        w = two ? 4f : 2f + rnd() * 0.8f;
                        LevelBuilder.Rock(root, x, x + w, h + 1.2f, rock, true, h - 0.02f);
                        if (two && rng.Next(0, 2) == 0) LevelBuilder.Rock(root, x + 2f, x + 4f, h + 2.4f, rock, true, h + 1.18f);
                        if (rng.Next(0, 2) == 0) Props.Spawn("Jar", root, x + 1f, h + 1.2f);
                        break;
                    }
                    case 2:     // decks on timber frames: one to jump onto (or climb a ladder to), sometimes a second reached by a lift or a rope
                    {
                        bool ladder = rng.Next(0, 2) == 0;
                        float dh = ladder ? 3.0f : 2.4f + rnd() * 0.4f;
                        Props.Spawn(th.platform, root, x + 1.2f, h + dh); Props.Spawn(th.platform, root, x + 3.56f, h + dh, 0f, 1f, true);
                        Deco.Scaffold(x + 2.38f, 4.4f, h + dh - 0.42f, h, wc);
                        if (ladder) Props.Spawn("Ladder", root, x + 0.45f, h, 0.35f);
                        Props.Spawn(rng.Next(0, 2) == 0 ? "Jar" : "Crate", root, x + 3.5f, h + dh);
                        w = 4.8f;
                        int more = rng.Next(0, 4);
                        if (more == 0)
                        {
                            var lift = Props.Spawn("MovingPlatform", root, x + 6.5f, h + dh - 1.7f);
                            if (lift != null) { var mp = lift.GetComponent<MovingPlatform>(); mp.travel = new Vector2(0f, 3.5f); mp.speed = 1.7f; }
                            w = 7.8f;
                        }
                        else if (more == 1)
                        {
                            Props.Spawn(th.platformHigh ?? th.platform, root, x + 7.0f, h + dh + 1.9f);
                            Props.Spawn("Rope", root, x + 5.55f, h + dh + 1.62f, 0.1f);
                            Props.Spawn("Jar", root, x + 7.2f, h + dh + 1.9f);
                            w = 8.2f;
                        }
                        break;
                    }
                    case 3:     // a trap, in the order this region lists them
                    {
                        switch (th.hazards[trap++ % th.hazards.Length])
                        {
                            case "Spikes": Props.Spawn("Spikes", root, x + 1f, h); w = 2f; break;
                            case "FirePit": Props.Spawn("FirePit", root, x + 0.8f, h); w = 1.6f; break;
                            case "SawTrap": Props.Spawn("SawTrap", root, x + 1.7f, h); w = 3.4f; break;
                            case "SwingBlade": Dress.Gallows(x + 1.8f, h, 3.62f, wc); Props.Spawn("SwingBlade", root, x + 1.8f, h + 3.3f); w = 3.6f; break;
                            case "ArrowTrap":
                                LevelBuilder.Rock(root, x - 0.1f, x + 1.1f, h + 0.25f, rock, false, h - 0.02f);
                                Props.Spawn("ArrowTrap", root, x + 0.5f, h + 0.25f, 0f, 1f, true);          // looks back along the road, at whoever is coming
                                w = 1.2f; break;
                            case "FallingRock": Props.Spawn("FallingRock", root, x + 1.5f, h); w = 3f; break;
                        }
                        break;
                    }
                    case 9:     // the fort gate across the road, opened by striking its lever
                    {
                        var lever = Props.Spawn("Lever", root, x + 1f, h);
                        var gateGo = Props.Spawn("FortGate", root, x + 6.5f, h, 0.45f, 0.86f);
                        if (lever != null && gateGo != null) lever.GetComponent<Lever>().targets = new MonoBehaviour[] { gateGo.GetComponent<Gate>() };
                        w = 11f;
                        break;
                    }
                }
                if (pick != 0 && pick != 4) Dress.Block(x - 0.5f, x + w + 0.5f);        // nothing stands behind what is built here
                if (x - 1f - prev > 4f) open.Add(new Vector3(prev, x - 1f, h));
                prev = x + w + 1f;
                float next = x + w + 7f + rnd() * 4.5f;

                // between this and the next, the ground itself changes: a step, a cliff with a ladder, or a drop to cross
                if (next < end - 2f && rng.Next(0, 100) < def.gapChance)
                {
                    float xt = x + w + 2.4f + rnd();
                    int kind = rng.Next(0, 5);
                    if (kind == 2 || kind == 3)
                    {
                        string d = th.drops[drop++ % th.drops.Length];
                        float gw = d == "Raft" ? 5.6f : d == "Bridge" ? 3.2f : 2.8f + rnd() * 0.8f;
                        float lead = d == "Bridge" ? 2.6f : 0f;              // a bridge rests on the ground either side
                        xt += lead;
                        float xe = xt + gw, fy = h - 2.4f;
                        if (xt - lead - 1f - prev > 4f) open.Add(new Vector3(prev, xt - lead - 1f, h));
                        terraces.Add(new Terrace { x0 = tStart, x1 = xt, y = h });
                        LevelBuilder.Rock(root, xt, xe, fy, rock, false);
                        int n = Mathf.Max(1, Mathf.RoundToInt(gw / 2f));
                        for (int i = 0; i < n; i++)
                        {
                            var sp = Props.Spawn("Spikes", root, xt + gw * (i + 0.5f) / n, fy);
                            if (sp != null) sp.transform.localScale = new Vector3(gw / n / 2f * 0.98f, 1f, 1f);
                        }
                        switch (d)
                        {
                            case "Slab":
                                var slab = Props.Spawn("BreakableFloor", root, xt + gw * 0.5f, h);
                                if (slab != null) slab.transform.localScale = new Vector3(gw / 2f, 1f, 1f);
                                break;
                            case "Bridge": Props.Spawn("Bridge", root, xt + gw * 0.5f, h); break;
                            case "Raft":
                                var raft = Props.Spawn("MovingPlatform", root, xt + 1.4f, h - 0.02f);
                                if (raft != null) { var mp = raft.GetComponent<MovingPlatform>(); mp.travel = new Vector2(gw - 2.8f, 0f); mp.speed = 1.6f; }
                                break;
                        }
                        tStart = xe; prev = xe + 1f + lead; next = Mathf.Max(next, xe + 3.5f + lead);
                    }
                    else
                    {
                        float dh = h < 0.1f ? 1.4f : h > 2.7f ? -1.4f : (rng.Next(0, 2) == 0 ? 1.4f : -1.4f);
                        if (kind == 4 && h < 0.1f) dh = 2.8f; else if (kind == 4 && h > 2.7f) dh = -2.8f;
                        if (xt - 1f - prev > 4f) open.Add(new Vector3(prev, xt - 1f, h));
                        terraces.Add(new Terrace { x0 = tStart, x1 = xt, y = h });
                        if (Mathf.Abs(dh) > 2f)
                        {
                            // too high to jump: a ladder stands against the cliff
                            var lad = Props.Spawn("Ladder", root, dh > 0f ? xt - 0.55f : xt + 0.55f, Mathf.Min(h, h + dh), 0.3f);
                            if (lad != null) { var cl = lad.GetComponent<Climbable>(); cl.exit = dh > 0f ? 1 : -1; cl.ledge = Mathf.Abs(dh); }
                        }
                        h += dh; tStart = xt; prev = xt + 1f; next = Mathf.Max(next, xt + 3.5f);
                    }
                }
                x = next;
            }
            terraces.Add(new Terrace { x0 = tStart, x1 = x1, y = h });
            foreach (var t in terraces) LevelBuilder.Rock(root, t.x0, t.x1, t.y, rock);
            LevelBuilder.Rock(root, x0 - 1.5f, x0, 22f, rock, false);
            LevelBuilder.Rock(root, x1, x1 + 1.5f, h + 22f, rock, false);
            float last = def.length - (def.boss != null ? 32f : 7f);
            if (last - prev > 3f) open.Add(new Vector3(prev, last, h));

            // enemies: spread evenly along the free ground from the first fight to the gate, never before the first few steps
            float free = 0f;
            foreach (var s in open) free += Mathf.Max(0f, s.y - s.x - 1.6f);
            for (int i = 0; i < def.enemies && free > 0.5f; i++)
            {
                float at = (i + 0.15f + 0.7f * rnd()) / def.enemies * free, ex = -1f, ey = 0f;
                foreach (var s in open)
                {
                    float len = Mathf.Max(0f, s.y - s.x - 1.6f);
                    if (at <= len) { ex = s.x + 0.8f + at; ey = s.z; break; }
                    at -= len;
                }
                if (ex < 0f) { var s = open[open.Count - 1]; ex = s.y - 0.8f; ey = s.z; }
                if (ex < 13f && ey < 0.1f) ex = 13f + i * 1.7f;
                spawns.Add(new Spawn { x = ex, y = ey, kind = def.mix[i % def.mix.Length] });
            }
            if (def.boss != null) spawns.Add(new Spawn { x = def.length - 12f, y = h, kind = def.boss });
            gateX = def.length - 2.5f; gateY = h;
            return new Rect(x0, -3.4f, x1 - x0, 36f);
        }
    }
}

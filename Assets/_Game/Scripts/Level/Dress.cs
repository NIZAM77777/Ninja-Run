using System;
using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>One kind of scenery repeated along a region: roughly every so many metres.</summary>
    public class Scatter
    {
        public string prop;
        public float every, jitter, sMin, sMax, half;      // half: how much room it needs either side
        public bool noFlip;
        public Scatter(string prop, float every, float jitter, float sMin = 1f, float sMax = 1f, float half = 0.7f)
        { this.prop = prop; this.every = every; this.jitter = jitter; this.sMin = sMin; this.sMax = sMax; this.half = half; }
    }

    /// <summary>One piece of scenery at a chosen place. A negative x is measured back from the end of the region.</summary>
    public class Piece
    {
        public string prop; public float x, scale, half; public bool flip;
        public Piece(string prop, float x, float scale = 1f, float half = 1.6f, bool flip = false) { this.prop = prop; this.x = x; this.scale = scale; this.half = half; this.flip = flip; }
    }

    /// <summary>Which of the Blender-built objects each region uses, and where its scenery stands.</summary>
    public static class Dress
    {
        static readonly List<Vector2> Blocked = new List<Vector2>();      // stretches where something is built: no scenery behind it

        public static void Begin() { Blocked.Clear(); }
        public static void Block(float x0, float x1) { Blocked.Add(new Vector2(x0, x1)); }

        public static void Setup(LevelDef d)
        {
            var t = d.theme;
            if (t == null || t.dressed) return;
            t.dressed = true;
            switch (d.number)
            {
                case 1:     // home town: lanterns, banners, the street's own trees
                    t.platform = "Platform_Wood";
                    t.scatter = new[] { new Scatter("LanternPost", 9f, 2.5f) { noFlip = true }, new Scatter("StoneLantern", 14f, 4f, 0.9f, 1f) { noFlip = true }, new Scatter("Banner", 17f, 4f) { noFlip = true },
                                        new Scatter("Tree", 19f, 5f, 0.55f, 0.7f, 1.5f), new Scatter("Barrel", 16f, 6f, 0.9f, 1f) };
                    t.pieces = new[] { new Piece("Shrine", 6.5f, 0.72f, 2.3f), new Piece("Torii", 43f, 0.8f, 2f), new Piece("Statue", -9.5f, 0.9f, 0.9f) };
                    break;
                case 2:     // emerald forest: bamboo among the old stones
                    t.platform = "Platform_Wood"; t.grassEvery = 2.4f; t.hazards = new[] { "Spikes", "FirePit" }; t.drops = new[] { "Open", "Bridge" };
                    t.scatter = new[] { new Scatter("Bamboo", 4.6f, 2.2f, 0.55f, 0.85f, 0.5f), new Scatter("Boulder", 17f, 6f, 0.5f, 0.8f), new Scatter("StoneLantern", 13f, 3f, 0.9f, 1f) { noFlip = true } };
                    t.pieces = new[] { new Piece("Torii", 40f, 0.8f, 2f), new Piece("Shrine", 66f, 0.72f, 2.3f), new Piece("Statue", -8f, 0.9f, 0.9f) };
                    break;
                case 3:     // mountain temple
                    t.platform = "Platform"; t.platformHigh = "Platform_Stone"; t.hazards = new[] { "Spikes", "SwingBlade", "FallingRock" }; t.drops = new[] { "Open", "Slab" };
                    t.scatter = new[] { new Scatter("StoneLantern", 8f, 2f, 0.9f, 1f) { noFlip = true }, new Scatter("Banner", 15f, 4f) { noFlip = true }, new Scatter("Tree", 21f, 6f, 0.55f, 0.72f, 1.5f),
                                        new Scatter("Boulder", 23f, 8f, 0.45f, 0.75f) };
                    t.pieces = new[] { new Piece("Pagoda", 16f, 0.5f, 2.2f), new Piece("Torii", 31f, 0.8f, 2f), new Piece("Shrine", 50f, 0.72f, 2.3f), new Piece("Statue", 62f, 0.9f, 0.9f),
                                       new Piece("Torii", -30f, 0.85f, 2f), new Piece("Statue", -33.5f, 0.9f, 0.9f), new Piece("Statue", -26.5f, 0.9f, 0.9f, true), new Piece("Pagoda", -10f, 0.55f, 2.4f) };
                    break;
                case 4:     // desert ruins
                    t.platform = "Platform_Stone"; t.grassEvery = 4.5f; t.hazards = new[] { "FallingRock", "Spikes", "ArrowTrap" }; t.drops = new[] { "Slab", "Bridge", "Open" };
                    t.scatter = new[] { new Scatter("Boulder", 8f, 4f, 0.5f, 1.05f), new Scatter("Statue", 19f, 6f, 0.8f, 1f, 0.9f), new Scatter("Banner", 23f, 6f) { noFlip = true },
                                        new Scatter("Jar", 11f, 5f, 0.9f, 1.1f, 0.4f) };
                    t.pieces = new[] { new Piece("Watchtower", 27f, 0.66f, 1.6f), new Piece("Watchtower", 72f, 0.7f, 1.6f), new Piece("Shrine", 50f, 0.7f, 2.3f) };
                    break;
                case 5:     // snow mountain
                    t.platform = "Platform_Ice"; t.platformHigh = "Platform_Wood"; t.grassEvery = 5f; t.hazards = new[] { "SawTrap", "Spikes", "ArrowTrap", "FallingRock" }; t.drops = new[] { "Bridge", "Raft", "Open" };
                    t.scatter = new[] { new Scatter("LanternPost", 11f, 3f) { noFlip = true }, new Scatter("Boulder", 10f, 4f, 0.5f, 0.95f), new Scatter("Tree", 24f, 7f, 0.55f, 0.7f, 1.5f),
                                        new Scatter("StoneLantern", 17f, 4f, 0.9f, 1f) { noFlip = true } };
                    t.pieces = new[] { new Piece("Watchtower", 38f, 0.66f, 1.6f), new Piece("Shrine", 74f, 0.72f, 2.3f), new Piece("Torii", 58f, 0.8f, 2f) };
                    break;
                case 6:     // volcano
                    t.platform = "Platform_Stone"; t.gate = true; t.grassEvery = 4f; t.hazards = new[] { "FirePit", "SawTrap", "SwingBlade", "Spikes" }; t.drops = new[] { "Raft", "Open", "Slab" };
                    t.scatter = new[] { new Scatter("Boulder", 9f, 4f, 0.5f, 1f), new Scatter("LanternPost", 13f, 3f) { noFlip = true }, new Scatter("Banner", 17f, 4f) { noFlip = true },
                                        new Scatter("Barrel", 12f, 5f, 0.9f, 1f, 0.5f), new Scatter("Crate", 16f, 6f, 0.9f, 1f, 0.6f) };
                    t.pieces = new[] { new Piece("Watchtower", 21f, 0.7f, 1.6f), new Piece("Watchtower", 82f, 0.7f, 1.6f) };
                    break;
                case 7:     // spirit gate
                    t.platform = "Platform_Stone"; t.platformHigh = "Platform_Ice"; t.hazards = new[] { "SawTrap", "ArrowTrap", "SwingBlade", "Spikes", "FallingRock" }; t.drops = new[] { "Raft", "Bridge", "Open" };
                    t.scatter = new[] { new Scatter("StoneLantern", 9f, 2.5f, 0.9f, 1f) { noFlip = true }, new Scatter("Statue", 27f, 6f, 0.85f, 1f, 0.9f), new Scatter("Banner", 19f, 5f) { noFlip = true },
                                        new Scatter("Boulder", 21f, 7f, 0.45f, 0.8f) };
                    t.pieces = new[] { new Piece("Torii", 18f, 0.85f, 2f), new Piece("Torii", 46f, 0.85f, 2f), new Piece("Shrine", 64f, 0.72f, 2.3f), new Piece("Torii", 84f, 0.85f, 2f) };
                    break;
                case 8:     // shadow castle
                    t.platform = "Platform_Stone"; t.gate = true; t.grassEvery = 4f;
                    t.hazards = new[] { "SwingBlade", "SawTrap", "ArrowTrap", "FirePit", "Spikes", "FallingRock" }; t.drops = new[] { "Slab", "Raft", "Open" };
                    t.scatter = new[] { new Scatter("Banner", 11f, 3f) { noFlip = true }, new Scatter("StoneLantern", 10f, 2f, 0.9f, 1f) { noFlip = true }, new Scatter("LanternPost", 16f, 4f) { noFlip = true },
                                        new Scatter("Statue", 29f, 7f, 0.85f, 1f, 0.9f), new Scatter("Boulder", 25f, 8f, 0.45f, 0.8f) };
                    t.pieces = new[] { new Piece("Pagoda", 26f, 0.5f, 2.2f), new Piece("Watchtower", 60f, 0.7f, 1.6f), new Piece("Torii", -31f, 0.9f, 2.2f), new Piece("Statue", -35f, 1f, 1f),
                                       new Piece("Statue", -27f, 1f, 1f, true), new Piece("Pagoda", -9f, 0.55f, 2.4f) };
                    break;
            }
        }

        /// <summary>The ground under x, if something this wide can stand there: on one terrace, clear of its edges and of anything built.</summary>
        static bool Ground(List<Terrace> terraces, float x, float half, out float y)
        {
            y = 0f;
            foreach (var b in Blocked) if (x + half > b.x && x - half < b.y) return false;
            foreach (var t in terraces)
                if (x - half >= t.x0 + 0.15f && x + half <= t.x1 - 0.15f) { y = t.y; return true; }
            return false;
        }

        /// <summary>Stand the region's scenery along the road, on whatever height the ground has there: the set pieces, what repeats, then grass.</summary>
        public static void Scenery(LevelDef d, System.Random r, Transform root, List<Terrace> terraces)
        {
            var th = d.theme;
            Func<float> R = () => (float)r.NextDouble();
            float y;
            if (th.pieces != null)
                foreach (var p in th.pieces)
                {
                    float px = p.x < 0f ? d.length + p.x : p.x;
                    for (int tries = 0; tries < 7; tries++)        // nudge it along until it has ground to stand on
                    {
                        float x = px + (tries == 0 ? 0f : ((tries + 1) / 2) * 1.5f * ((tries & 1) == 0 ? -1f : 1f));
                        if (!Ground(terraces, x, p.half, out y)) continue;
                        Props.Dummy(p.prop, root, x, y, 1.28f, p.scale, p.flip);
                        Block(x - p.half * 0.8f, x + p.half * 0.8f);
                        break;
                    }
                }
            if (th.scatter != null)
            {
                int k = 0;
                foreach (var s in th.scatter)
                {
                    k++;
                    for (float x = -9f + R() * s.every; x < d.length + 6f; x += Mathf.Max(1.5f, s.every + (R() * 2f - 1f) * s.jitter))
                    {
                        float z = 0.80f + R() * 0.42f + k * 0.011f, sc = Mathf.Lerp(s.sMin, s.sMax, R());
                        bool flip = !s.noFlip && R() < 0.5f;
                        if (Ground(terraces, x, s.half, out y)) Props.Dummy(s.prop, root, x, y, z, sc, flip);
                    }
                }
            }
            if (th.grass != null)
                for (float x = -11f; x < d.length + 7f; x += th.grassEvery * (0.6f + R() * 1.2f))
                {
                    bool front = R() < 0.25f, flip = R() < 0.5f;
                    float z = front ? -0.55f : 0.5f + R() * 0.9f, s = front ? 0.5f + R() * 0.2f : 0.7f + R() * 0.45f;
                    foreach (var t in terraces)
                        if (x >= t.x0 + 0.5f && x <= t.x1 - 0.5f) { Props.Dummy(th.grass, root, x, t.y, z, s, flip); break; }
                }
        }

        /// <summary>A timber frame for a swinging blade to hang from.</summary>
        public static void Gallows(float x, float y, float h, Color wood)
        {
            Color dark = Color.Lerp(wood, Color.black, 0.45f);
            Deco.Box(x - 1.8f, y + h * 0.5f, 0.75f, 0.22f, h, 0.22f, dark); Deco.Box(x + 1.8f, y + h * 0.5f, 0.75f, 0.22f, h, 0.22f, dark);
            Deco.Box(x, y + h + 0.11f, 0.72f, 4.1f, 0.24f, 0.28f, dark);
            Deco.Box(x - 1.45f, y + h - 0.36f, 0.75f, 1.0f, 0.13f, 0.13f, dark, 45f); Deco.Box(x + 1.45f, y + h - 0.36f, 0.75f, 1.0f, 0.13f, 0.13f, dark, -45f);
        }
    }
}

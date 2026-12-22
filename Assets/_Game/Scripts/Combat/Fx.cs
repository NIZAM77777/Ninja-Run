using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>
    /// What a blow looks like when it lands. Blood flies off along the blow in streaks, the drops come down and leave
    /// marks on the ground that stay a while, and some of it runs down the face of the rock. A blade also leaves a red
    /// slash across the body it cut; a heavy blow flashes white. Everything goes through here so the strength stays
    /// consistent, and it is kept cheap: three small particle systems and one mesh for every mark and flash.
    /// </summary>
    public static class Fx
    {
        static ParticleSystem _drops, _sparks, _puffs;
        static Marks _marks;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _drops = null; _sparks = null; _puffs = null; _marks = null; }

        /// <summary>Red, or dark ink when blood is switched off in the settings.</summary>
        public static Color BloodColor { get { return Settings.Blood ? new Color(0.74f, 0.02f, 0.05f) : new Color(0.06f, 0.05f, 0.11f); } }

        static ParticleSystem System(string name, float gravity, bool streak, int max, int order)
        {
            var go = new GameObject(name);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false; main.playOnAwake = false; main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Marks.Material;
            r.sortingOrder = order;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (streak) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 1.5f; r.cameraVelocityScale = 0f; }
            // the particles use the round dot from the shared picture sheet (bottom right of four)
            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true; sheet.mode = ParticleSystemAnimationMode.Grid; sheet.numTilesX = 2; sheet.numTilesY = 2;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0.8f); sheet.startFrame = new ParticleSystem.MinMaxCurve(0f); sheet.cycleCount = 1;
            return ps;
        }

        static void Ensure()
        {
            if (_drops != null) return;
            _drops = System("Blood", 2.3f, true, 420, 6);
            var size = _drops.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.4f));
            _sparks = System("Sparks", 0.3f, true, 120, 7);
            var ss = _sparks.sizeOverLifetime; ss.enabled = true;
            ss.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.1f));
            _puffs = System("Dust", -0.05f, false, 80, 4);
            var ps = _puffs.sizeOverLifetime; ps.enabled = true;
            ps.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 1.5f));
            var pc = _puffs.colorOverLifetime; pc.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0.55f, 0f), new GradientAlphaKey(0f, 1f) });
            pc.color = g;
            _marks = Marks.Create();
        }

        static void Emit(ParticleSystem ps, Vector3 pos, Vector2 along, int count, float speed, float spread, float size, float life, Color c, float darken)
        {
            var ep = new ParticleSystem.EmitParams();
            float a0 = Mathf.Atan2(along.y, along.x);
            for (int i = 0; i < count; i++)
            {
                float a = a0 + Random.Range(-spread, spread) * Mathf.Deg2Rad, sp = speed * Random.Range(0.3f, 1f);
                ep.position = pos + (Vector3)Random.insideUnitCircle * 0.10f;
                ep.velocity = new Vector3(Mathf.Cos(a) * sp, Mathf.Sin(a) * sp, Random.Range(-0.1f, 0.1f) * sp);
                ep.startSize = size * Random.Range(0.5f, 1.25f);
                ep.startLifetime = life * Random.Range(0.6f, 1.2f);
                float k = 1f - Random.value * darken;
                ep.startColor = new Color(c.r * k, c.g * k, c.b * k, c.a);
                ps.Emit(ep, 1);
            }
        }

        /// <summary>Blood from a wound: drops thrown along a direction, and the marks they leave where they come down.</summary>
        public static void Blood(Vector3 pos, Vector2 along, int count, float speed, float spread = 38f, int stains = 0)
        {
            Ensure();
            Color c = BloodColor;
            Emit(_drops, pos, along, count, speed, spread, 0.085f, 0.55f, c, 0.45f);
            if (stains <= 0) return;
            float dir = along.x >= 0f ? 1f : -1f;
            for (int i = 0; i < stains; i++)
            {
                // where a drop thrown like that comes down
                float reach = dir * Random.Range(0.25f, 0.42f) * speed * Random.Range(0.35f, 1f);
                var hit = Physics2D.Raycast(new Vector2(pos.x + reach, pos.y + 0.4f), Vector2.down, 6f, Layers.SolidMask);
                if (hit.collider == null) continue;
                float fall = Mathf.Sqrt(Mathf.Max(0.05f, pos.y + 0.4f - hit.point.y) * 0.1f) + Random.Range(0.12f, 0.3f);
                _marks.Ground(new Vector3(hit.point.x, hit.point.y, Random.Range(-0.6f, 0.5f)), Random.Range(0.3f, 0.8f), fall, c);
                // the red grass hides a lot of it; where it shows best is on the dark face of the rock, splashed and running down
                if (hit.collider.gameObject.layer != Layers.Ground || hit.collider.name != "Rock") continue;
                if (i % 2 == 0) _marks.Wall(new Vector3(hit.point.x + Random.Range(-0.25f, 0.25f), hit.point.y - Random.Range(0.22f, 0.6f), 0f), Random.Range(0.3f, 0.62f), fall, c);
                if (i < 2 && stains >= 2) _marks.Drip(new Vector3(hit.point.x + Random.Range(-0.3f, 0.3f), hit.point.y, 0f), Random.Range(0.35f, 0.95f), fall + 0.2f, c);
            }
        }

        /// <summary>A blow landed on a living body: blood, a flash, hit-stop, camera shake and sound, all scaled by how hard it was.</summary>
        public static void Impact(Vector3 pos, int dir, int tier, bool cut = false, bool through = false)
        {
            Ensure();
            float up = cut ? 0.55f : 0.38f;
            int n = (tier == 0 ? 6 : tier == 1 ? 10 : 16) + (cut ? 5 : 0);
            Blood(pos, new Vector2(dir, up), n, 6.5f + tier * 1.6f + (cut ? 1.5f : 0f), cut ? 34f : 42f, tier == 0 ? 1 : tier == 1 ? 2 : 4);
            if (through) Blood(pos + new Vector3(dir * 0.28f, 0.05f, 0f), new Vector2(dir, 0.12f), 12, 11f, 14f, 2);       // out the far side
            Emit(_sparks, pos, new Vector2(dir, 0.3f), tier == 0 ? 3 : tier == 1 ? 5 : 8, 9f, 80f, 0.06f, 0.13f, new Color(1f, 0.97f, 0.85f, 1f), 0f);
            if (cut) _marks.Slash(pos, dir, 1.0f + tier * 0.35f, BloodColor);
            if (tier >= 1) _marks.Flash(pos, tier >= 2 ? 1.7f : 1.1f, new Color(1f, 0.98f, 0.92f, tier >= 2 ? 0.85f : 0.6f));
            Feel(tier);
            Sfx.Play("ink_splat_" + Random.Range(1, 3), 0.5f);
        }

        /// <summary>A blow stopped on a raised guard: sparks and a flash, no blood.</summary>
        public static void Block(Vector3 pos, int dir)
        {
            Ensure();
            Emit(_sparks, pos, new Vector2(-dir, 0.6f), 8, 10f, 75f, 0.06f, 0.14f, new Color(1f, 0.97f, 0.85f, 1f), 0f);
            _marks.Flash(pos, 1.0f, new Color(1f, 1f, 1f, 0.75f));
            var g = GameRoot.I;
            if (g != null) { g.cam.AddTrauma(0.14f); g.HitStop(0.03f); }
        }

        /// <summary>A blow landed on wood, pottery or a lever: chips of light and dust, no blood.</summary>
        public static void Thud(Vector3 pos, int dir, int tier = 0)
        {
            Ensure();
            Emit(_sparks, pos, new Vector2(dir, 0.3f), 4, 8f, 80f, 0.06f, 0.13f, new Color(1f, 0.95f, 0.8f, 1f), 0f);
            Emit(_puffs, pos, new Vector2(dir, 0.5f), 2, 1.2f, 60f, 0.5f, 0.35f, new Color(0.75f, 0.72f, 0.70f, 1f), 0.1f);
            Feel(tier);
        }

        static void Feel(int tier)
        {
            var g = GameRoot.I;
            if (g == null) return;
            g.cam.AddTrauma(tier == 0 ? 0.10f : tier == 1 ? 0.26f : 0.52f);
            g.HitStop(tier == 0 ? 0.025f : tier == 1 ? 0.055f : 0.10f);
            Sfx.Play(tier >= 2 ? "hit_heavy_" + Random.Range(1, 3) : "hit_light_" + Random.Range(1, 4));
            if (tier >= 2) Settings.Buzz(26);
        }

        /// <summary>The pool that spreads under a body that will not get up.</summary>
        public static void Pool(Vector3 feet)
        {
            Ensure();
            var hit = Physics2D.Raycast(new Vector2(feet.x, feet.y + 0.5f), Vector2.down, 4f, Layers.SolidMask);
            if (hit.collider == null) return;
            Color c = BloodColor;
            _marks.Ground(new Vector3(hit.point.x, hit.point.y, 0.1f), 1.25f, 0.05f, c, 2.2f);
            _marks.Ground(new Vector3(hit.point.x + Random.Range(-0.5f, 0.5f), hit.point.y, -0.35f), 0.7f, 0.5f, c, 1.6f);
            if (hit.collider.gameObject.layer == Layers.Ground && hit.collider.name == "Rock")
                for (int i = 0; i < 2; i++) _marks.Drip(new Vector3(hit.point.x + Random.Range(-0.6f, 0.6f), hit.point.y, 0f), Random.Range(0.5f, 1.2f), 0.8f + i * 0.5f, c);
        }

        /// <summary>Something came down hard: a ring of dust along the ground and a flash.</summary>
        public static void Slam(Vector3 feet, float size = 1f)
        {
            Ensure();
            var grey = new Color(0.78f, 0.76f, 0.76f, 1f);
            Emit(_puffs, feet + new Vector3(0.3f, 0.15f, 0f), new Vector2(1f, 0.12f), 5, 5.5f * size, 10f, 0.7f * size, 0.42f, grey, 0.1f);
            Emit(_puffs, feet + new Vector3(-0.3f, 0.15f, 0f), new Vector2(-1f, 0.12f), 5, 5.5f * size, 10f, 0.7f * size, 0.42f, grey, 0.1f);
            Emit(_sparks, feet + new Vector3(0f, 0.2f, 0f), Vector2.up, 8, 9f, 85f, 0.07f, 0.16f, new Color(1f, 0.97f, 0.85f, 1f), 0f);
            _marks.Flash(feet + new Vector3(0f, 0.3f, -0.3f), 2.1f * size, new Color(1f, 0.98f, 0.92f, 0.8f));
            if (GameRoot.I != null) GameRoot.I.cam.AddTrauma(0.5f);
            Sfx.Play("land_hard", 1f);
        }

        /// <summary>A puff of dust (a body hitting the ground, a sword driven into it).</summary>
        public static void Dust(Vector3 pos, int n = 3)
        {
            Ensure();
            Emit(_puffs, pos, Vector2.up, n, 1.6f, 80f, 0.55f, 0.4f, new Color(0.78f, 0.76f, 0.76f, 1f), 0.1f);
        }

        public static void Flash(Vector3 pos, float size, Color c) { Ensure(); _marks.Flash(pos, size, c); }

    }

    /// <summary>
    /// Every mark and flash in one mesh: blood on the ground, blood running down the rock, the red slash a blade leaves,
    /// the white flash of a heavy blow. They share one small drawn picture sheet, so the lot costs a single draw.
    /// </summary>
    [DefaultExecutionOrder(300)]
    public class Marks : MonoBehaviour
    {
        const int MaxGround = 44, MaxDrips = 18, MaxQuick = 14, Total = MaxGround + MaxDrips + MaxQuick;
        const float Stay = 10f, Fade = 2.5f;

        struct Mark { public int kind; public Vector3 pos; public float size, len, born, wait, life, turn; public Color color; public int cell; public bool live; }

        static Material _mat;
        readonly Mark[] _m = new Mark[Total];
        int _g, _d, _q;
        Mesh _mesh;
        readonly List<Vector3> _v = new List<Vector3>(Total * 4);
        readonly List<Vector2> _uv = new List<Vector2>(Total * 4);
        readonly List<Color> _c = new List<Color>(Total * 4);
        readonly List<int> _t = new List<int>(Total * 6);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _mat = null; }

        /// <summary>The picture sheet, drawn in code: two splashes (top row), a drip and a soft round dot (bottom row).</summary>
        public static Material Material
        {
            get
            {
                if (_mat != null) return _mat;
                const int n = 128, h = 64;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Marks" };
                var rng = new System.Random(77);
                var px = new Color[n * n];
                for (int cell = 0; cell < 2; cell++)
                {
                    // a splash: one big blot and a scatter of smaller ones flung out from it
                    var blots = new List<Vector3> { new Vector3(32f, 32f, 13f + cell * 3f) };
                    for (int i = 0; i < 16; i++)
                    {
                        double a = rng.NextDouble() * 6.283, r = 8 + rng.NextDouble() * 20;
                        blots.Add(new Vector3(32f + (float)(System.Math.Cos(a) * r), 32f + (float)(System.Math.Sin(a) * r * 0.8), 1.5f + (float)rng.NextDouble() * 5.5f));
                    }
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < h; x++)
                        {
                            float a = 0f;
                            foreach (var b in blots) a = Mathf.Max(a, Mathf.Clamp01(b.z - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(b.x, b.y))));
                            px[(y + h) * n + x + cell * h] = new Color(1f, 1f, 1f, a);
                        }
                }
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < h; x++)
                    {
                        // drip: a line that swells into a bead at the bottom
                        float fy = y + 0.5f, w = fy < 16f ? Mathf.Lerp(0f, 13f, Mathf.Sqrt(Mathf.Clamp01(1f - (16f - fy) * (16f - fy) / 256f))) : Mathf.Lerp(13f, 5f, (fy - 16f) / 48f);
                        px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(w - Mathf.Abs(x + 0.5f - 32f)));
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(32f, 32f)) / 31f;
                        px[y * n + x + h] = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 3.2f));
                    }
                tex.SetPixels(px); tex.Apply();
                _mat = new Material(Mats.Sprite(Color.white)) { mainTexture = tex, name = "Marks" };
                return _mat;
            }
        }

        // where each picture sits on the sheet: x, y, width, height in 0..1 (the dot is kept clear of its neighbours)
        static readonly Rect[] Cells = { new Rect(0f, 0.5f, 0.5f, 0.5f), new Rect(0.5f, 0.5f, 0.5f, 0.5f), new Rect(0.02f, 0f, 0.46f, 0.5f), new Rect(0.52f, 0.02f, 0.46f, 0.46f) };

        public static Marks Create()
        {
            var go = new GameObject("Marks");
            var m = go.AddComponent<Marks>();
            m._mesh = new Mesh { name = "Marks" };
            m._mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = m._mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            mr.sortingOrder = 2;
            return m;
        }

        void Put(int index, Mark k) { k.born = Time.time; k.live = true; _m[index] = k; }

        /// <summary>Blood lying on the ground. It appears when the drops arrive, stays, then fades.</summary>
        public void Ground(Vector3 pos, float size, float wait, Color c, float spread = 1f)
        {
            Put(_g, new Mark { kind = 0, pos = pos + new Vector3(0f, 0.035f, 0f), size = size, len = spread, wait = wait, life = Stay, turn = Random.Range(0f, 360f), color = Shade(c, 0.5f), cell = Random.Range(0, 2) });
            _g = (_g + 1) % MaxGround;
        }

        /// <summary>Blood splashed on the face of the rock, under its top edge.</summary>
        public void Wall(Vector3 pos, float size, float wait, Color c)
        {
            Put(_g, new Mark { kind = 4, pos = new Vector3(pos.x, pos.y, LevelBuilder.RockFront - 0.014f), size = size, wait = wait, life = Stay, turn = Random.Range(0f, 360f), color = Shade(c, 0.9f), cell = Random.Range(0, 2) });
            _g = (_g + 1) % MaxGround;
        }

        /// <summary>Blood running down the face of the rock from its top edge.</summary>
        public void Drip(Vector3 top, float length, float wait, Color c)
        {
            Put(MaxGround + _d, new Mark { kind = 1, pos = new Vector3(top.x, top.y - 0.05f, LevelBuilder.RockFront - 0.012f), size = Random.Range(0.07f, 0.12f), len = length, wait = wait, life = Stay, color = Shade(c, 0.8f), cell = 2 });
            _d = (_d + 1) % MaxDrips;
        }

        /// <summary>The red line a blade leaves across what it cut, with a white core, gone in a moment.</summary>
        public void Slash(Vector3 pos, int dir, float length, Color c)
        {
            float turn = Random.Range(18f, 52f) * (Random.value < 0.3f ? -1f : 1f) * dir;
            Quick(new Mark { kind = 2, pos = pos, size = 0.20f, len = length * 1.25f, life = 0.13f, turn = turn, color = c, cell = 3 });
            Quick(new Mark { kind = 2, pos = pos + new Vector3(0f, 0f, -0.02f), size = 0.07f, len = length, life = 0.10f, turn = turn, color = new Color(1f, 0.96f, 0.92f, 1f), cell = 3 });
        }

        /// <summary>A burst of light that swells and is gone.</summary>
        public void Flash(Vector3 pos, float size, Color c)
        {
            Quick(new Mark { kind = 3, pos = pos, size = size, life = 0.10f, color = c, cell = 3 });
        }

        void Quick(Mark k) { Put(MaxGround + MaxDrips + _q, k); _q = (_q + 1) % MaxQuick; }

        static Color Shade(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, 1f); }

        void Quad(Vector3 centre, Vector3 right, Vector3 up, Rect uv, Color col)
        {
            int b = _v.Count;
            _v.Add(centre - right - up); _v.Add(centre + right - up); _v.Add(centre - right + up); _v.Add(centre + right + up);
            _uv.Add(new Vector2(uv.xMin, uv.yMin)); _uv.Add(new Vector2(uv.xMax, uv.yMin)); _uv.Add(new Vector2(uv.xMin, uv.yMax)); _uv.Add(new Vector2(uv.xMax, uv.yMax));
            col = new Color(Mathf.GammaToLinearSpace(col.r), Mathf.GammaToLinearSpace(col.g), Mathf.GammaToLinearSpace(col.b), col.a);      // mesh colours are read as linear light
            _c.Add(col); _c.Add(col); _c.Add(col); _c.Add(col);
            _t.Add(b); _t.Add(b + 2); _t.Add(b + 1); _t.Add(b + 1); _t.Add(b + 2); _t.Add(b + 3);
        }

        void LateUpdate()
        {
            _v.Clear(); _uv.Clear(); _c.Clear(); _t.Clear();
            float now = Time.time;
            for (int i = 0; i < Total; i++)
            {
                if (!_m[i].live) continue;
                var k = _m[i];
                float age = now - k.born - k.wait;
                if (age < 0f) continue;
                if (age > k.life + (k.kind < 2 || k.kind == 4 ? Fade : 0f)) { _m[i].live = false; continue; }
                Color col = k.color;
                switch (k.kind)
                {
                    case 0:     // on the ground: lands small and spreads a little, lying flat
                    {
                        float grow = 1f - Mathf.Exp(-age * (k.len > 1.5f ? 1.6f : 9f));
                        col.a = 0.92f * Mathf.Clamp01((k.life + Fade - age) / Fade);
                        float s = k.size * (0.45f + 0.55f * grow) * 0.5f;
                        var rot = Quaternion.Euler(0f, k.turn, 0f);
                        Quad(k.pos, rot * new Vector3(s * 1.5f, 0f, 0f), rot * new Vector3(0f, 0f, s), Cells[k.cell], col);
                        break;
                    }
                    case 1:     // down the rock: grows from the lip, the bead leading
                    {
                        float len = k.len * (1f - Mathf.Exp(-age * 1.1f));
                        col.a = 0.9f * Mathf.Clamp01((k.life + Fade - age) / Fade);
                        Quad(k.pos + new Vector3(0f, -len * 0.5f, 0f), new Vector3(k.size * 0.5f, 0f, 0f), new Vector3(0f, len * 0.5f, 0f), Cells[2], col);
                        break;
                    }
                    case 4:     // splashed on the rock face
                    {
                        float grow = 1f - Mathf.Exp(-age * 12f);
                        col.a = 0.9f * Mathf.Clamp01((k.life + Fade - age) / Fade);
                        float s = k.size * (0.5f + 0.5f * grow) * 0.5f;
                        var rot = Quaternion.Euler(0f, 0f, k.turn);
                        Quad(k.pos, rot * new Vector3(s, 0f, 0f), rot * new Vector3(0f, s, 0f), Cells[k.cell], col);
                        break;
                    }
                    case 2:     // slash: full length at once, thinning to nothing
                    {
                        float u = age / k.life;
                        col.a = 1f - u * u;
                        var rot = Quaternion.Euler(0f, 0f, k.turn);
                        Quad(k.pos, rot * new Vector3(k.len * 0.5f * (0.7f + 0.5f * u), 0f, 0f), rot * new Vector3(0f, k.size * 0.5f * (1f - u * 0.7f), 0f), Cells[3], col);
                        break;
                    }
                    default:    // flash
                    {
                        float u = age / k.life, s = k.size * (0.35f + 0.65f * u) * 0.5f;
                        col.a *= 1f - u;
                        Quad(k.pos, new Vector3(s, 0f, 0f), new Vector3(0f, s, 0f), Cells[3], col);
                        break;
                    }
                }
            }
            _mesh.Clear();
            if (_v.Count == 0) return;
            _mesh.SetVertices(_v); _mesh.SetUVs(0, _uv); _mesh.SetColors(_c); _mesh.SetTriangles(_t, 0);
            _mesh.RecalculateBounds();
        }
    }
}

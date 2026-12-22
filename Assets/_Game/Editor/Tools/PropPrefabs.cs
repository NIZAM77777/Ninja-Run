using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LittleNinja.EditorTools
{
    /// <summary>
    /// Turns what Blender produced (3D models, rendered pictures, and props.json describing them) into ready-to-use
    /// prefabs: Resources/Props/*.prefab and Resources/Weapons/*.prefab, with their colliders and behaviours attached.
    /// Run again after any Blender rebuild; existing prefabs, meshes and materials are updated in place.
    /// </summary>
    public static class PropPrefabs
    {
        const string MetaPath = "Assets/_Game/Art/Sprites/props.json", SpriteDir = "Assets/_Game/Art/Sprites";
        const string PropDir = "Assets/_Game/Resources/Props", WeaponDir = "Assets/_Game/Resources/Weapons";
        const string CardDir = "Assets/_Game/Models/Cards", MatDir = "Assets/_Game/Materials", CastDir = "Assets/_Game/Prefabs/Characters";

        [System.Serializable] class GlowJ { public string part; public float x, y, z, r; public string c; }
        [System.Serializable] class SpriteJ { public string part, file; public float w, h, px, py, ox, oy, oz; public GlowJ[] glows; }
        [System.Serializable] class PropJ { public string prop, kind, folder; public SpriteJ[] sprites; public GlowJ[] glows; }
        [System.Serializable] class FileJ { public PropJ[] props; }

        static Material _painted, _glow;
        static Mesh _quad;

        [MenuItem("Little Ninja/Props/Build Prefabs")]
        public static void BuildMenu() { Debug.Log("[Props] " + Build()); }

        public static string Build()
        {
            if (!File.Exists(MetaPath)) return "props.json missing: run the Blender build first";
            var data = JsonUtility.FromJson<FileJ>(File.ReadAllText(MetaPath));
            foreach (string d in new[] { PropDir, WeaponDir, CardDir, MatDir, MatDir + "/Cards", CastDir }) Directory.CreateDirectory(d);
            AssetDatabase.Refresh();
            _painted = Mat(MatDir + "/Painted.mat", "LittleNinja/Painted");
            _glow = Mat(MatDir + "/Glow.mat", "LittleNinja/Glow");
            if (_painted == null || _glow == null) return "shaders missing";
            _glow.SetColor("_Color", new Color(0.42f, 0.31f, 0.13f));      // how a light looks in the editor; in play each GlowHalo sets its own
            EditorUtility.SetDirty(_glow);
            _quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            int n = 0; var problems = new List<string>();
            foreach (var p in data.props)
            {
                try { if (One(p)) n++; else problems.Add(p.prop); }
                catch (System.Exception e) { problems.Add(p.prop + ": " + e.Message); }
            }
            int cast = Characters();
            AssetDatabase.SaveAssets();
            return "built " + n + " prefabs and " + cast + " characters" + (problems.Count > 0 ? "; problems: " + string.Join(" | ", problems) : "");
        }

        /// <summary>The cast as prefabs: the hero in each of his colours and with each sword, his friend, and every kind of enemy.</summary>
        static int Characters()
        {
            int n = 0;
            for (int i = 0; i < Skins.All.Length; i++)
            {
                string name = Skins.All[i].name;
                n += Stand("Hero_" + name.Substring(0, 1) + name.Substring(1).ToLowerInvariant(), Cast.Hero, i, "", "idle");
            }
            n += Stand("Hero_TrainingSword", Cast.Hero, 0, "Sword_Training", "idle");
            n += Stand("Hero_ShadowSword", Cast.Hero, 0, "Sword_Shadow", "idle");
            n += Stand("Friend", Cast.Friend, 0, "", "idle");
            n += Stand("Enemy_Grunt", Cast.Grunt, 0, "", "idle");
            n += Stand("Enemy_Swordsman", Cast.Swordsman, 0, "Sword_Iron", "idle");
            n += Stand("Enemy_Brute", Cast.Brute, 0, "", "idle");
            n += Stand("Enemy_Assassin", Cast.Assassin, 0, "", "idle");
            n += Stand("Enemy_Guardian", Cast.Guardian, 0, "", "idle");
            n += Stand("Enemy_Masked", Cast.Masked, 0, "Sword_Crimson", "idle");
            return n;
        }

        static int Stand(string name, Cast who, int skin, string sword, string clip)
        {
            var go = new GameObject(name);
            var cs = go.AddComponent<CharacterStand>();
            cs.who = who; cs.skin = skin; cs.sword = sword; cs.clip = clip;
            cs.Clear();                       // only the settings are saved; the model is rebuilt wherever the prefab is used
            PrefabUtility.SaveAsPrefabAsset(go, CastDir + "/" + name + ".prefab");
            Object.DestroyImmediate(go);
            return 1;
        }

        static Material Mat(string path, string shader)
        {
            var sh = Shader.Find(shader);
            if (sh == null) return null;
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            else if (m.shader != sh) { m.shader = sh; EditorUtility.SetDirty(m); }
            return m;
        }

        static void Quiet(MeshRenderer mr) { mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false; }

        static bool One(PropJ p)
        {
            bool weapon = p.folder == "Weapons";
            var root = new GameObject(p.prop);
            GameObject model = null;
            var cards = new Dictionary<string, Transform>();
            if (p.kind == "mesh")
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Models/" + p.folder + "/" + p.prop + ".fbx");
                if (asset == null) { Object.DestroyImmediate(root); return false; }
                model = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
                model.name = "Model";
                foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true)) { mr.sharedMaterial = _painted; Quiet(mr); }
            }
            else
            {
                foreach (var s in p.sprites)
                {
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(SpriteDir + "/" + s.file);
                    if (tex == null) { Object.DestroyImmediate(root); return false; }
                    string key = Path.GetFileNameWithoutExtension(s.file);
                    var go = new GameObject(s.part);
                    go.transform.SetParent(root.transform, false);
                    go.transform.localPosition = new Vector3(s.ox, s.oy, s.oz);
                    go.AddComponent<MeshFilter>().sharedMesh = CardMesh(s, key);
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = CardMat(key, tex, SwayOf(p.prop));
                    Quiet(mr);
                    go.AddComponent<Card>();
                    cards[s.part] = go.transform;
                    if (s.glows != null) foreach (var g in s.glows) Halo(go.transform, new Vector3(g.x, g.y, -0.03f), g);
                }
            }
            if (p.glows != null && model != null)
                foreach (var g in p.glows)
                {
                    var h = Halo(root.transform, new Vector3(g.x, g.y, g.z - 0.12f), g);
                    h.transform.SetParent(Part(model, g.part), true);
                }
            if (weapon)
            {
                var tip = new GameObject("Tip");
                tip.transform.SetParent(root.transform, false);
                tip.transform.localPosition = new Vector3(0f, 0.674f, 0f);
            }
            else Recipe(p.prop, root, model, cards);
            PrefabUtility.SaveAsPrefabAsset(root, (weapon ? WeaponDir : PropDir) + "/" + p.prop + ".prefab");
            Object.DestroyImmediate(root);
            return true;
        }

        static float SwayOf(string prop)
        {
            switch (prop) { case "Tree": return 0.09f; case "Bamboo": return 0.16f; case "Grass": return 0.05f; default: return 0f; }
        }

        static Mesh CardMesh(SpriteJ s, string name)
        {
            string path = CardDir + "/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh = mesh == null;
            if (fresh) mesh = new Mesh(); else mesh.Clear();
            const int rows = 6;      // a few rows so a swaying plant bends instead of shearing
            var v = new Vector3[(rows + 1) * 2]; var uv = new Vector2[v.Length]; var tri = new int[rows * 6];
            for (int i = 0; i <= rows; i++)
            {
                float t = i / (float)rows;
                v[i * 2] = new Vector3(-s.px, t * s.h - s.py, 0f); v[i * 2 + 1] = new Vector3(s.w - s.px, t * s.h - s.py, 0f);
                uv[i * 2] = new Vector2(0f, t); uv[i * 2 + 1] = new Vector2(1f, t);
            }
            for (int i = 0; i < rows; i++)
            {
                int a = i * 2, k = i * 6;
                tri[k] = a; tri[k + 1] = a + 2; tri[k + 2] = a + 1; tri[k + 3] = a + 1; tri[k + 4] = a + 2; tri[k + 5] = a + 3;
            }
            mesh.vertices = v; mesh.uv = uv; mesh.triangles = tri; mesh.RecalculateBounds(); mesh.name = name;
            if (fresh) AssetDatabase.CreateAsset(mesh, path); else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        static Material CardMat(string name, Texture2D tex, float sway)
        {
            var m = Mat(MatDir + "/Cards/" + name + ".mat", "LittleNinja/Card");
            m.SetTexture("_MainTex", tex); m.SetFloat("_Sway", sway); m.SetFloat("_SwaySpeed", 1.3f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static GlowHalo Halo(Transform parent, Vector3 local, GlowJ g)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = new Vector3(g.r * 2f, g.r * 2f, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = _quad;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _glow; Quiet(mr);
            var h = go.AddComponent<GlowHalo>();
            Color c;
            if (ColorUtility.TryParseHtmlString(g.c, out c)) h.color = c;
            return h;
        }

        static Transform Part(GameObject model, string name)
        {
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return model.transform;
        }

        static BoxCollider2D Box(GameObject root, int layer, Vector2 size, Vector2 offset)
        {
            root.layer = layer;
            var b = root.AddComponent<BoxCollider2D>();
            b.size = size; b.offset = offset;
            return b;
        }

        static void OneWay(GameObject root, Vector2 size, Vector2 offset)
        {
            var b = Box(root, Layers.OneWay, size, offset);
            b.usedByEffector = true;
            var pe = root.AddComponent<PlatformEffector2D>();
            pe.useOneWay = true; pe.surfaceArc = 170f; pe.useSideFriction = false; pe.useSideBounce = false; pe.useColliderMask = false;
        }

        static void Breaks(GameObject root, GameObject model, int layer, float hp, int coins, float heart, Color a, Color b, float shrink = 0.94f)
        {
            var rends = root.GetComponentsInChildren<Renderer>();
            Bounds bd = rends[0].bounds;
            foreach (var r in rends) bd.Encapsulate(r.bounds);
            var size = new Vector2(bd.size.x * shrink, bd.size.y * 0.98f);
            Box(root, layer, size, new Vector2(bd.center.x, bd.center.y));
            var br = root.AddComponent<Breakable>();
            br.hp = hp; br.coins = coins; br.heartChance = heart; br.chipA = a; br.chipB = b; br.size = size; br.visual = model.transform;
        }

        static Sway AddSway(Transform t, float degrees, float speed)
        {
            var s = t.gameObject.AddComponent<Sway>();
            s.degrees = degrees; s.speed = speed;
            return s;
        }

        static void Bias(Transform card, int n)
        {
            card.GetComponent<Card>().bias = n;
            card.GetComponent<Renderer>().sortingOrder = n;
        }

        static void Recipe(string name, GameObject root, GameObject model, Dictionary<string, Transform> cards)
        {
            Color wood = new Color(0.58f, 0.34f, 0.17f), woodD = new Color(0.36f, 0.20f, 0.11f), iron = new Color(0.21f, 0.21f, 0.26f);
            switch (name)
            {
                case "Crate": Breaks(root, model, Layers.Ground, 22f, 2, 0.10f, wood, woodD); break;
                case "Barrel": Breaks(root, model, Layers.Ground, 30f, 3, 0.30f, wood, iron); break;
                case "Jar": Breaks(root, model, Layers.Trigger, 6f, 3, 0.25f, new Color(0.16f, 0.15f, 0.22f), new Color(0.74f, 0.14f, 0.11f), 0.8f); break;
                case "LanternPost": AddSway(Part(model, "Lantern"), 3.5f, 1.1f); break;
                case "Banner": AddSway(Part(model, "Cloth"), 4f, 1.5f); break;
                case "Lever":
                    Box(root, Layers.Trigger, new Vector2(0.8f, 1.0f), new Vector2(0f, 0.5f));
                    root.AddComponent<Lever>().handle = Part(model, "Handle");
                    break;
                case "Platform": case "Platform_Wood": case "Platform_Stone": case "Platform_Ice":
                    OneWay(root, new Vector2(2.36f, 0.28f), new Vector2(0f, -0.14f));
                    break;
                case "BreakableFloor":
                {
                    Box(root, Layers.Ground, new Vector2(2f, 0.5f), new Vector2(0f, -0.25f));
                    var f = root.AddComponent<BreakableFloor>();
                    f.halfL = Part(model, "HalfL"); f.halfR = Part(model, "HalfR"); f.glow = root.GetComponentInChildren<GlowHalo>();
                    break;
                }
                case "MovingPlatform":
                {
                    OneWay(root, new Vector2(2.4f, 0.2f), new Vector2(0f, -0.1f));
                    var rb = root.AddComponent<Rigidbody2D>();
                    rb.bodyType = RigidbodyType2D.Kinematic; rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                    root.AddComponent<MovingPlatform>();
                    break;
                }
                case "Ladder":
                {
                    var c = root.AddComponent<Climbable>();
                    c.bottom = 0f; c.top = 2.65f; c.hopAtTop = true;
                    break;
                }
                case "Rope":
                {
                    var c = root.AddComponent<Climbable>();
                    c.bottom = -3.75f; c.top = -1.35f; c.hopAtTop = false; c.reach = 0.55f;
                    c.swing = AddSway(model.transform, 4f, 0.9f);
                    break;
                }
                case "Bridge":
                {
                    root.layer = Layers.Ground;
                    var pts = new List<Vector2>();
                    for (int i = 0; i <= 16; i++) { float x = -4f + 8f * i / 16f; pts.Add(new Vector2(x, 0.75f * (1f - (x / 4f) * (x / 4f)))); }
                    pts.Add(new Vector2(4f, -0.55f)); pts.Add(new Vector2(-4f, -0.55f));
                    root.AddComponent<PolygonCollider2D>().points = pts.ToArray();
                    break;
                }
                case "Spikes": root.AddComponent<Spikes>().damage = 10f; break;
                case "ArrowTrap":
                {
                    Box(root, Layers.Ground, new Vector2(0.8f, 1.2f), new Vector2(0f, 0.6f));
                    var t = root.AddComponent<ArrowTrap>();
                    t.damage = 10f; t.eyes = root.GetComponentInChildren<GlowHalo>();
                    break;
                }
                case "FallingRock":
                {
                    var f = root.AddComponent<FallingRock>();
                    f.rock = model.transform; f.damage = 16f;
                    break;
                }
                case "FirePit":
                {
                    var f = root.AddComponent<FirePit>();
                    f.damage = 10f; f.flame = Part(model, "Flame").gameObject.AddComponent<FlameFlicker>(); f.glow = root.GetComponentInChildren<GlowHalo>();
                    break;
                }
                case "SawTrap":
                {
                    var s = root.AddComponent<SawTrap>();
                    s.damage = 14f; s.blade = cards["Blade"];
                    cards["Blade"].localPosition = new Vector3(0f, 0.2f, 0.22f);     // behind its rail and half sunk into the ground
                    Bias(cards["Blade"], -2); Bias(cards["Rail"], 2);
                    break;
                }
                case "SwingBlade":
                {
                    var s = root.AddComponent<SwingBlade>();
                    s.damage = 16f; s.arm = cards["Arm"];
                    Bias(cards["Arm"], 2);
                    break;
                }
                case "FortGate":
                {
                    Box(root, Layers.Ground, new Vector2(0.7f, 12f), new Vector2(0f, 6f));
                    root.AddComponent<Gate>().doors = cards["Doors"];
                    cards["Doors"].localPosition += new Vector3(0f, 0f, 0.05f);        // the doors run up behind the gatehouse
                    Bias(cards["Doors"], -2);
                    break;
                }
            }
        }
    }
}

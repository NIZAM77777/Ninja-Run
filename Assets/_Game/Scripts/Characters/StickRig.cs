using UnityEngine;

namespace LittleNinja
{
    /// <summary>Proportions and colours of one stick character. Scale 1 is the child hero (about 1.25 m tall).</summary>
    [System.Serializable]
    public class RigSpec
    {
        public float scale = 1f;
        public float hipHeight = 0.535f, torso = 0.32f, neck = 0.165f, headR = 0.21f;
        public float upperArm = 0.19f, lowerArm = 0.19f, upperLeg = 0.25f, lowerLeg = 0.25f;
        public float shoulderHalf = 0.125f, hipHalf = 0.07f, limbR = 0.060f, torsoR = 0.112f, footLen = 0.14f;
        public Color body = new Color(0.035f, 0.035f, 0.045f);
        public Color farSide = new Color(0.10f, 0.10f, 0.13f);
        public Color accent = new Color(0.86f, 0.09f, 0.12f);
        public Color eye = Color.white;
        public Color rim = new Color(0.42f, 0.50f, 0.70f);   // glow along the body's edges
        public bool headband = true, scarf = true, sash = true, hair = true, tails = true;
        public float bulk = 1f;   // limb/torso thickness multiplier (brutes)
        public float ankle = 0.065f;
        public string model;      // Resources path of a Blender-made FBX whose parts are named Joint__piece__Material

        /// <summary>The stick ninja modelled in Blender (Tools/Blender/make_ninja.py). Numbers must match that script.</summary>
        public static RigSpec StickNinja()
        {
            return new RigSpec
            {
                hipHeight = 0.56f, torso = 0.30f, neck = 0.185f, headR = 0.14f,
                upperArm = 0.20f, lowerArm = 0.21f, upperLeg = 0.265f, lowerLeg = 0.295f,
                shoulderHalf = 0.105f, hipHalf = 0.05f, ankle = 0.065f,
                model = "Models/StickNinja", hair = false, headband = false, sash = false, scarf = true, tails = true,
            };
        }

        public static RigSpec Hero() { return StickNinja(); }

        /// <summary>The kidnapped friend: same build, a little smaller, blue scarf.</summary>
        public static RigSpec Friend()
        {
            var s = StickNinja(); s.scale = 0.92f; s.accent = new Color(0.18f, 0.60f, 0.98f); return s;
        }

        /// <summary>Street thug: taller than the hero, brown body so he never reads as the hero, tan scarf.</summary>
        public static RigSpec Grunt()
        {
            var s = StickNinja(); s.scale = 1.18f; s.body = new Color(0.20f, 0.12f, 0.08f); s.accent = new Color(0.88f, 0.68f, 0.36f); return s;
        }

        /// <summary>The masked kidnapper: much taller, purple scarf, red eyes.</summary>
        public static RigSpec Kidnapper()
        {
            var s = StickNinja(); s.scale = 1.55f; s.accent = new Color(0.46f, 0.12f, 0.58f); s.eye = new Color(1f, 0.22f, 0.18f); return s;
        }
    }

    /// <summary>
    /// The jointed stick figure. Limbs are rigid capsules parented to joints; with flat shading the
    /// overlaps read as one clean silhouette. Built entirely in code so it also works with no art imported.
    /// </summary>
    public class StickRig : MonoBehaviour
    {
        public RigSpec spec;
        public Transform model;                       // yaw = facing, child of the actor root (feet)
        public readonly Transform[] joints = new Transform[(int)J.Count];
        public Transform handL, handR, headTop, back;

        Vector3 _hipsRest;

        public static StickRig Create(Transform parent, RigSpec spec)
        {
            var go = new GameObject("Rig");
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<StickRig>();
            rig.spec = spec;
            rig.Build();
            BlobShadow.Attach(parent);
            return rig;
        }

        Transform Joint(J j, Transform parent, Vector3 pos)
        {
            var t = new GameObject(j.ToString()).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            joints[(int)j] = t;
            return t;
        }

        static Transform Part(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 scale, Quaternion rot)
        {
            var go = new GameObject(name);
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = pos; t.localRotation = rot; t.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return t;
        }

        static Transform Limb(string name, Transform parent, float radius, float length, Material mat)
        {
            return Part(name, parent, MeshGen.Capsule(radius, length), mat, Vector3.zero, Vector3.one, Quaternion.identity);
        }

        void Build()
        {
            var s = spec;
            Material body = Mats.Unlit(s.body), far = Mats.Unlit(s.farSide), accent = Mats.Unlit(s.accent), eye = Mats.Unlit(s.eye);
            float lr = s.limbR * s.bulk;

            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            model.localScale = Vector3.one * s.scale;

            // ---- joints
            _hipsRest = new Vector3(0f, s.hipHeight, 0f);
            var hips = Joint(J.Hips, model, _hipsRest);
            var spine = Joint(J.Spine, hips, Vector3.zero);
            var head = Joint(J.Head, spine, new Vector3(0f, s.torso + s.neck, 0f));
            float shoulderY = s.torso - 0.035f;
            var aul = Joint(J.ArmUL, spine, new Vector3(-s.shoulderHalf, shoulderY, 0f));
            var all = Joint(J.ArmLL, aul, new Vector3(0f, -s.upperArm, 0f));
            var aur = Joint(J.ArmUR, spine, new Vector3(s.shoulderHalf, shoulderY, 0f));
            var alr = Joint(J.ArmLR, aur, new Vector3(0f, -s.upperArm, 0f));
            var lul = Joint(J.LegUL, hips, new Vector3(-s.hipHalf, 0f, 0f));
            var lll = Joint(J.LegLL, lul, new Vector3(0f, -s.upperLeg, 0f));
            GameObject prefab = string.IsNullOrEmpty(s.model) ? null : Resources.Load<GameObject>(s.model);
            float ankle = prefab != null ? s.ankle : lr;
            var fl = Joint(J.FootL, lll, new Vector3(0f, -s.lowerLeg + ankle, 0f));
            var lur = Joint(J.LegUR, hips, new Vector3(s.hipHalf, 0f, 0f));
            var llr = Joint(J.LegLR, lur, new Vector3(0f, -s.upperLeg, 0f));
            var fr = Joint(J.FootR, llr, new Vector3(0f, -s.lowerLeg + ankle, 0f));
            if (prefab != null) { AttachModel(prefab); return; }

            // ---- torso and head
            float tr = s.torsoR * s.bulk;
            Part("Torso", spine, MeshGen.Capsule(tr, s.torso - tr * 0.6f), body, new Vector3(0f, s.torso - tr * 0.3f, 0f), new Vector3(1.05f, 1f, 0.8f), Quaternion.identity);
            Part("Pelvis", hips, MeshGen.Sphere, body, Vector3.zero, new Vector3(tr * 2.1f, tr * 1.7f, tr * 1.7f), Quaternion.identity);
            Part("Skull", head, MeshGen.Sphere, body, Vector3.zero, Vector3.one * (s.headR * 2f), Quaternion.identity);
            headTop = new GameObject("HeadTop").transform; headTop.SetParent(head, false); headTop.localPosition = new Vector3(0f, s.headR, 0f);
            back = new GameObject("Back").transform; back.SetParent(spine, false); back.localPosition = new Vector3(0f, s.torso * 0.6f, -tr);

            // eyes: angry almond shapes on the front quarters so one always reads in side view
            for (int side = -1; side <= 1; side += 2)
            {
                var dir = Quaternion.Euler(-4f, side * 34f, 0f) * Vector3.forward;
                var rot = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(0f, 0f, side * -22f);
                Part(side < 0 ? "EyeL" : "EyeR", head, MeshGen.Sphere, eye, dir * (s.headR * 0.985f) + new Vector3(0f, s.headR * 0.02f, 0f),
                    new Vector3(s.headR * 0.74f, s.headR * 0.36f, s.headR * 0.14f), rot);
            }

            if (s.hair)
            {
                // spiky hair: cones fanned over the top and back of the skull
                var spikes = new[]
                {
                    new Vector3(-62f, 0f, 0.80f), new Vector3(-38f, 0f, 1.00f), new Vector3(-12f, 0f, 1.05f), new Vector3(18f, 0f, 0.95f),
                    new Vector3(46f, 0f, 0.85f), new Vector3(-30f, 38f, 0.85f), new Vector3(-30f, -38f, 0.85f), new Vector3(15f, 40f, 0.8f),
                    new Vector3(15f, -40f, 0.8f), new Vector3(70f, 0f, 0.6f), new Vector3(-85f, 0f, 0.55f),
                };
                foreach (var sp in spikes)
                {
                    // x = pitch from straight up (negative = towards the back), y = yaw, z = length factor
                    var rot = Quaternion.Euler(0f, sp.y, 0f) * Quaternion.Euler(sp.x, 0f, 0f);
                    var up = rot * Vector3.up;
                    Part("Hair", head, MeshGen.Cone(s.headR * 0.46f, s.headR * 1.05f * sp.z), body, up * (s.headR * 0.62f), Vector3.one, rot);
                }
            }
            if (s.headband)
            {
                Part("Headband", head, MeshGen.Sphere, accent, new Vector3(0f, s.headR * 0.22f, 0f),
                    new Vector3(s.headR * 2.12f, s.headR * 0.62f, s.headR * 2.12f), Quaternion.identity);
                Part("Knot", head, MeshGen.Sphere, accent, new Vector3(0f, s.headR * 0.22f, -s.headR * 1.02f), Vector3.one * (s.headR * 0.42f), Quaternion.identity);
                if (s.tails)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var anchor = new GameObject("TailAnchor" + i).transform;
                        anchor.SetParent(head, false);
                        anchor.localPosition = new Vector3((i == 0 ? -1f : 1f) * s.headR * 0.12f, s.headR * 0.22f, -s.headR * 1.08f);
                        var rb = anchor.gameObject.AddComponent<Ribbon>();
                        rb.color = s.accent; rb.segments = i == 0 ? 7 : 5; rb.segLength = 0.075f * s.scale; rb.width = 0.075f * s.scale;
                    }
                }
            }
            if (s.scarf)
            {
                Part("Scarf", spine, MeshGen.Sphere, accent, new Vector3(0f, s.torso + 0.02f, 0.012f), new Vector3(0.30f, 0.15f, 0.27f) * s.bulk, Quaternion.identity);
                Part("ScarfFold", spine, MeshGen.Sphere, accent, new Vector3(0f, s.torso - 0.035f, 0.07f), new Vector3(0.20f, 0.13f, 0.13f) * s.bulk, Quaternion.Euler(25f, 0f, 0f));
            }
            if (s.sash)
            {
                Part("Belt", hips, MeshGen.Sphere, accent, new Vector3(0f, 0.035f, 0f), new Vector3(tr * 2.3f, 0.085f, tr * 1.95f), Quaternion.identity);
                Part("Sash", hips, MeshGen.Cube, accent, new Vector3(0.035f, -0.085f, tr * 0.88f), new Vector3(0.085f, 0.25f, 0.024f), Quaternion.Euler(-6f, 0f, 4f));
                Part("SashB", hips, MeshGen.Cube, accent, new Vector3(-0.03f, -0.07f, tr * 0.86f), new Vector3(0.07f, 0.19f, 0.022f), Quaternion.Euler(-6f, 0f, -7f));
            }

            // ---- limbs (character's right side is nearest the camera when facing right)
            Limb("UpperArmL", aul, lr, s.upperArm, far);
            Limb("LowerArmL", all, lr * 0.95f, s.lowerArm, far);
            handL = Part("HandL", all, MeshGen.Sphere, far, new Vector3(0f, -s.lowerArm, 0f), Vector3.one * (lr * 2.9f), Quaternion.identity);
            Limb("UpperArmR", aur, lr, s.upperArm, body);
            Limb("LowerArmR", alr, lr * 0.95f, s.lowerArm, body);
            handR = Part("HandR", alr, MeshGen.Sphere, body, new Vector3(0f, -s.lowerArm, 0f), Vector3.one * (lr * 2.9f), Quaternion.identity);

            Limb("UpperLegL", lul, lr * 1.38f, s.upperLeg, far);
            Limb("LowerLegL", lll, lr * 1.22f, s.lowerLeg - lr, far);
            Limb("UpperLegR", lur, lr * 1.38f, s.upperLeg, body);
            Limb("LowerLegR", llr, lr * 1.22f, s.lowerLeg - lr, body);
            if (s.sash)
            {
                // ankle and wrist wraps in the accent colour
                foreach (var shin in new[] { lll, llr })
                    Part("Wrap", shin, MeshGen.Capsule(lr * 1.30f, 0.03f), accent, new Vector3(0f, -(s.lowerLeg - lr) + 0.075f, 0f), Vector3.one, Quaternion.identity);
                foreach (var fore in new[] { all, alr })
                    Part("Cuff", fore, MeshGen.Capsule(lr * 1.08f, 0.035f), accent, new Vector3(0f, -s.lowerArm + 0.085f, 0f), Vector3.one, Quaternion.identity);
            }
            foreach (var f in new[] { fl, fr })
            {
                var mat = f == fl ? far : body;
                // boot: chunky capsule pointing forward with a pale sole
                Part("Boot", f, MeshGen.Capsule(lr * 1.5f, s.footLen), mat, new Vector3(0f, 0.005f, -lr * 0.35f), Vector3.one, Quaternion.Euler(-90f, 0f, 0f));
                Part("Sole", f, MeshGen.Cube, Mats.Unlit(new Color(0.82f, 0.80f, 0.78f)), new Vector3(0f, -lr * 1.2f, s.footLen * 0.42f),
                    new Vector3(lr * 2.8f, lr * 0.5f, s.footLen + lr * 2.9f), Quaternion.identity);
            }
        }

        /// <summary>Hang each Blender part on its joint. Meshes are authored relative to the joint, so no offsets are needed.</summary>
        void AttachModel(GameObject prefab)
        {
            var s = spec;
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                string[] n = mf.name.Split(new[] { "__" }, System.StringSplitOptions.None);
                if (n.Length < 3 || !System.Enum.TryParse(n[0], out J joint) || joint == J.Count) continue;
                Material mat = n[2] == "Scarf" ? Mats.Unlit(s.accent) : n[2] == "Eye" ? Mats.Unlit(s.eye) : Mats.Rim(s.body, s.rim);
                if (n[2] == "Eye") mat.SetFloat("_Cull", 0f);   // eyes are thin sheets: draw both sides
                // keep the importer's own axis/scale fix-up for the part, drop only its position (the joint supplies that)
                // The FBX arrives facing -Z, so turn every part half a circle to face the rig's forward (+Z).
                Part(n[1], joints[(int)joint], mf.sharedMesh, mat, Vector3.zero, mf.transform.localScale, Quaternion.Euler(0f, 180f, 0f) * mf.transform.localRotation);
            }
            var spine = joints[(int)J.Spine];
            headTop = new GameObject("HeadTop").transform; headTop.SetParent(joints[(int)J.Head], false); headTop.localPosition = new Vector3(0f, s.headR, 0f);
            back = new GameObject("Back").transform; back.SetParent(spine, false); back.localPosition = new Vector3(0f, s.torso * 0.6f, -0.06f);
            handL = new GameObject("HandL").transform; handL.SetParent(joints[(int)J.ArmLL], false); handL.localPosition = new Vector3(0f, -s.lowerArm + 0.03f, 0f);
            handR = new GameObject("HandR").transform; handR.SetParent(joints[(int)J.ArmLR], false); handR.localPosition = new Vector3(0f, -s.lowerArm + 0.03f, 0f);
            if (s.tails)
            {
                for (int i = 0; i < 2; i++)
                {
                    var anchor = new GameObject("ScarfTail" + i).transform;
                    anchor.SetParent(spine, false);
                    anchor.localPosition = new Vector3(i == 0 ? 0.02f : -0.015f, s.torso + (i == 0 ? 0.02f : -0.005f), -0.075f);
                    var rb = anchor.gameObject.AddComponent<Ribbon>();
                    rb.color = s.accent; rb.segments = i == 0 ? 10 : 8; rb.segLength = 0.062f * s.scale; rb.width = 0.085f * s.scale;
                }
            }
        }

        public void Apply(Pose p)
        {
            var hips = joints[(int)J.Hips];
            hips.localPosition = _hipsRest + p.hips;
            hips.localRotation = Quaternion.Euler(p.pitch, 0f, 0f) * p.r[(int)J.Hips];
            for (int i = 1; i < joints.Length; i++) joints[i].localRotation = p.r[i];
        }

    }

    /// <summary>Cloth strip that trails behind an anchor (headband tails, scarf ends). Cheap verlet chain drawn as a line.</summary>
    [DefaultExecutionOrder(200)]
    public class Ribbon : MonoBehaviour
    {
        public Color color = Color.red;
        public int segments = 6;
        public float segLength = 0.075f, width = 0.07f, gravity = 3.2f, drag = 0.90f;

        Vector3[] _p, _prev;
        LineRenderer _lr;

        void Start()
        {
            _p = new Vector3[segments]; _prev = new Vector3[segments];
            for (int i = 0; i < segments; i++) { _p[i] = transform.position + Vector3.down * (segLength * i); _prev[i] = _p[i]; }
            _lr = gameObject.AddComponent<LineRenderer>();
            _lr.sharedMaterial = Mats.Sprite(Color.white);
            _lr.startColor = _lr.endColor = color;
            _lr.positionCount = segments;
            _lr.useWorldSpace = true;
            _lr.numCapVertices = 2;
            _lr.widthCurve = new AnimationCurve(new Keyframe(0f, width), new Keyframe(0.8f, width * 0.8f), new Keyframe(1f, width * 0.25f));
            _lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _lr.receiveShadows = false;
        }

        void LateUpdate()
        {
            if (_p == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            if (dt <= 0f) { _lr.SetPositions(_p); return; }
            _p[0] = transform.position;
            float flutter = Mathf.Sin(Time.time * 9f + transform.position.x) * 0.6f;
            for (int i = 1; i < segments; i++)
            {
                Vector3 vel = (_p[i] - _prev[i]) * drag;
                _prev[i] = _p[i];
                _p[i] += vel + new Vector3(0f, -gravity + flutter * i * 0.25f, 0f) * (dt * dt);
            }
            for (int iter = 0; iter < 3; iter++)
            {
                for (int i = 1; i < segments; i++)
                {
                    Vector3 d = _p[i] - _p[i - 1];
                    float len = d.magnitude;
                    if (len > 1e-5f) _p[i] = _p[i - 1] + d * (segLength / len);
                }
            }
            _lr.SetPositions(_p);
        }
    }
}

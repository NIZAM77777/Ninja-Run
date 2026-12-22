using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>Which part of the body does the damage. A blade is checked along its whole length.</summary>
    public enum Limb { HandL, HandR, FootL, FootR, Blade }

    /// <summary>
    /// One attack. The blow lands when the moving limb actually reaches someone, at any point between hitFrom and
    /// hitTo of the clip, so a kick connects as the foot arrives rather than because the fighters are roughly close.
    /// </summary>
    public class Move
    {
        public string clip, whoosh, land;
        public float dur, hitFrom, hitTo, lunge, dmg, knock;
        public float radius = 0.20f;      // how thick the limb is for the purpose of touching someone
        public Limb limb = Limb.HandR;
        public int tier;      // 0 small, 1 medium, 2 large: drives hit-stop, shake and how much blood
        public float launch;  // lifts whoever it hits off the ground at this speed
        public bool spike;    // drives a victim who is in the air back down
        public bool air;      // made off the ground
        public bool dive;     // falls until it lands, then the ground shakes ("land" is the clip played there)
        public bool point;    // the sword is held point-first (thrust, plunge, whirl) instead of edge-first
        public bool whirl;    // the whole body turns once and the blow lands on both sides
    }

    /// <summary>
    /// Sweeps a limb through the world between one frame and the next and reports whatever it brushed. A fist or a
    /// foot is a moving circle; a blade is the whole line from hilt to tip. Because the shape is taken from the
    /// animation itself, the moment of contact on screen is the moment damage is dealt.
    /// </summary>
    public class Swing
    {
        public Transform near, far;       // far is null for a fist or a foot; a blade passes hilt and tip
        public float radius = 0.20f;

        Vector2 _a, _b;
        bool _has;

        public void Reset() { _has = false; }

        public void Set(Transform limb, Transform tip, float r) { near = limb; far = tip; radius = r; _has = false; }

        /// <summary>How far forward the limb reaches right now, measured from the fighter's own position.</summary>
        public float Reach(Vector3 origin, int facing)
        {
            if (near == null) return 0f;
            float e = (near.position.x - origin.x) * facing;
            if (far != null) e = Mathf.Max(e, (far.position.x - origin.x) * facing);
            return e + radius;
        }

        /// <summary>Advance one frame; calls hit(collider, contact point) for everything the limb passed through.</summary>
        public void Step(int mask, System.Action<Collider2D, Vector2> hit)
        {
            if (near == null) return;
            Vector2 a = near.position, b = far != null ? (Vector2)far.position : a;
            if (!_has) { _a = a; _b = b; _has = true; }
            const int steps = 3;              // a fast limb crosses a body in one frame: check a few points on the way
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                Vector2 p = Vector2.Lerp(_a, a, t), q = Vector2.Lerp(_b, b, t);
                Vector2 d = q - p, mid = (p + q) * 0.5f;
                var found = d.sqrMagnitude < 1e-4f
                    ? Physics2D.OverlapCircleAll(mid, radius, mask)
                    : Physics2D.OverlapCapsuleAll(mid, new Vector2(radius * 2f, d.magnitude + radius * 2f), CapsuleDirection2D.Vertical, Vector2.SignedAngle(Vector2.up, d), mask);
                for (int k = 0; k < found.Length; k++) hit(found[k], found[k].ClosestPoint(mid));
            }
            _a = a; _b = b;
        }
    }

    /// <summary>How the sword sits in the hand: carried back along the forearm, edge forward to cut, or point forward to thrust.</summary>
    public enum Grip { Carry, Cut, Point }

    public class SwordHold : MonoBehaviour
    {
        public Grip grip;
        public bool striking { get { return grip != Grip.Carry; } set { grip = value ? Grip.Cut : Grip.Carry; } }
        static readonly Quaternion Carry = Quaternion.Euler(-24f, 0f, 0f), Cut = Quaternion.Euler(118f, 0f, 0f), Point = Quaternion.Euler(180f, 0f, 0f);
        void Update()
        {
            var want = grip == Grip.Cut ? Cut : grip == Grip.Point ? Point : Carry;
            transform.localRotation = Quaternion.Slerp(transform.localRotation, want, 1f - Mathf.Exp(-30f * Time.deltaTime));
        }
    }

    public static class Weapons
    {
        /// <summary>
        /// One of the Blender swords (Resources/Weapons) in a hand. A child called Tip marks the point of the blade.
        /// The scabbard is handed back separately so it can be slung on the back.
        /// </summary>
        public static Transform Sword(Transform hand, string model, Color fallbackBlade, out Transform scabbard)
        {
            scabbard = null;
            var prefab = Resources.Load<GameObject>("Weapons/" + model);
            Transform root;
            if (prefab == null)
            {
                // no prefab (should not happen): a plain blade so the fight still works
                root = new GameObject("Katana").transform;
                root.SetParent(hand, false);
                var blade = new GameObject("Blade").transform;
                blade.SetParent(root, false); blade.localPosition = new Vector3(0f, 0.34f, 0f); blade.localScale = new Vector3(0.012f, 0.62f, 0.045f);
                blade.gameObject.AddComponent<MeshFilter>().sharedMesh = MeshGen.Cube;
                blade.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Mats.Unlit(fallbackBlade);
                var tip = new GameObject("Tip").transform;
                tip.SetParent(root, false); tip.localPosition = new Vector3(0f, 0.62f, 0f);
            }
            else root = Object.Instantiate(prefab, hand).transform;
            root.name = "Katana";
            root.localPosition = Vector3.zero; root.localRotation = Quaternion.Euler(-24f, 0f, 0f); root.localScale = Vector3.one;
            var m = root.Find("Model");
            if (m != null)
            {
                m.localRotation = Quaternion.Euler(0f, 180f, 0f) * m.localRotation;
                scabbard = m.Find("Scabbard");
            }
            return root;
        }

        /// <summary>Sling an empty scabbard across the back, mouth at the right shoulder.</summary>
        public static void Sheathe(Transform scabbard, Transform spine, float torso)
        {
            var holder = new GameObject("Sheath").transform;
            holder.SetParent(spine, false);
            holder.localPosition = new Vector3(0.13f, torso * 0.95f, -0.115f);
            holder.localRotation = Quaternion.Euler(0f, 0f, 146f);
            var keep = scabbard.localRotation; var size = scabbard.localScale;
            scabbard.SetParent(holder, false);
            scabbard.localPosition = Vector3.zero; scabbard.localRotation = Quaternion.Euler(0f, 90f, 0f) * keep; scabbard.localScale = size;
        }

        public static TrailRenderer Trail(Transform on, float width, float time)
        {
            var tr = on.gameObject.AddComponent<TrailRenderer>();
            tr.time = time; tr.startWidth = width; tr.endWidth = 0f; tr.minVertexDistance = 0.03f;
            tr.sharedMaterial = Mats.Sprite(Color.white);
            tr.startColor = new Color(1f, 1f, 1f, 0.95f); tr.endColor = new Color(1f, 1f, 1f, 0f);
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.emitting = false;
            return tr;
        }
    }

    /// <summary>
    /// The hero's fighting.
    /// Fists: a four-blow chain ending in an uppercut that lifts the enemy off his feet, a kick, a flying kick and a
    /// kick straight down in the air, a punch out of a dash, and taking hold of an enemy to hurl him at the others.
    /// Sword: three cuts and a rising cut that launches, a thrust that runs through everyone in line, a cut and a
    /// plunge in the air, a cut on the way through a dash, and throwing the sword. Thrown, it stays in whatever it hit
    /// and he fights bare-handed until he calls it back or walks up and pulls it out.
    /// A tap after a launching blow leaps after the enemy. How hard he hits, and how soon he can throw again, is trained in the dojo.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class PlayerCombat : MonoBehaviour
    {
        public static bool LogHits;        // editor play-tests: report where each blow landed
        public static bool TrapProof;      // editor play-tests: traps do not kill, so the fighting can be measured on its own

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { LogHits = false; TrapProof = false; }

        public float hp = 100f, maxHp = 100f;
        public bool sword;
        public bool dead { get; private set; }

        static readonly Move[] Fists =
        {
            new Move { clip = "jab",      whoosh = "whoosh_punch_1", dur = 0.24f, hitFrom = 0.03f, hitTo = 0.17f, lunge = 3.5f, dmg = 8f,  knock = 2.0f, tier = 0, limb = Limb.HandR, radius = 0.24f },
            new Move { clip = "cross",    whoosh = "whoosh_punch_2", dur = 0.28f, hitFrom = 0.04f, hitTo = 0.20f, lunge = 4.5f, dmg = 10f, knock = 2.8f, tier = 0, limb = Limb.HandL, radius = 0.24f },
            new Move { clip = "hook",     whoosh = "whoosh_kick",    dur = 0.40f, hitFrom = 0.10f, hitTo = 0.31f, lunge = 6.5f, dmg = 15f, knock = 2.6f, tier = 1, limb = Limb.HandR, radius = 0.27f },
            new Move { clip = "uppercut", whoosh = "whoosh_kick",    dur = 0.42f, hitFrom = 0.05f, hitTo = 0.26f, lunge = 7.5f, dmg = 14f, knock = 2.5f, tier = 1, limb = Limb.HandR, radius = 0.36f, launch = 9.5f },
        };
        static readonly Move Kick = new Move { clip = "kick", whoosh = "whoosh_kick", dur = 0.46f, hitFrom = 0.12f, hitTo = 0.35f, lunge = 5f, dmg = 20f, knock = 7.5f, tier = 2, limb = Limb.FootR, radius = 0.33f };
        static readonly Move AirKick = new Move { clip = "airkick", whoosh = "whoosh_kick", dur = 0.34f, hitFrom = 0.03f, hitTo = 0.28f, lunge = 4f, dmg = 12f, knock = 4f, tier = 1, limb = Limb.FootR, radius = 0.36f, air = true };
        static readonly Move DiveKick = new Move { clip = "divekick", land = "slamland", whoosh = "whoosh_kick", dur = 1.6f, hitFrom = 0.06f, hitTo = 9f, lunge = 4f, dmg = 18f, knock = 5f, tier = 2, limb = Limb.FootR, radius = 0.38f, air = true, dive = true, spike = true };
        static readonly Move DashPunch = new Move { clip = "dashpunch", whoosh = "whoosh_punch_2", dur = 0.36f, hitFrom = 0f, hitTo = 0.25f, lunge = 9f, dmg = 15f, knock = 7f, tier = 1, limb = Limb.HandR, radius = 0.30f };
        static readonly Move Push = new Move { clip = "push", whoosh = "whoosh_punch_1", dur = 0.32f, hitFrom = 0.03f, hitTo = 0.20f, lunge = 4f, dmg = 6f, knock = 8.5f, tier = 1, limb = Limb.HandR, radius = 0.34f };
        static readonly Move Toss = new Move { clip = "toss", whoosh = "whoosh_kick", dur = 0.64f, hitFrom = 9f, hitTo = 0f };
        static readonly Move[] Blade =
        {
            new Move { clip = "slash1", whoosh = "whoosh_sword_1", dur = 0.30f, hitFrom = 0.06f, hitTo = 0.23f, lunge = 4.5f, dmg = 15f, knock = 2.8f, tier = 0, limb = Limb.Blade, radius = 0.14f },
            new Move { clip = "slash2", whoosh = "whoosh_sword_2", dur = 0.32f, hitFrom = 0.07f, hitTo = 0.25f, lunge = 5f,   dmg = 17f, knock = 3.2f, tier = 1, limb = Limb.Blade, radius = 0.14f },
            new Move { clip = "whirl",  whoosh = "whoosh_sword_heavy", dur = 0.48f, hitFrom = 0.04f, hitTo = 0.37f, lunge = 3.5f, dmg = 20f, knock = 2.4f, tier = 1, limb = Limb.Blade, radius = 0.15f, point = true, whirl = true },
            new Move { clip = "slash3", whoosh = "whoosh_sword_3", dur = 0.50f, hitFrom = 0.10f, hitTo = 0.36f, lunge = 8f,   dmg = 26f, knock = 3.0f, tier = 2, limb = Limb.Blade, radius = 0.15f, launch = 9.5f },
        };
        static readonly Move Thrust = new Move { clip = "thrust", whoosh = "whoosh_sword_heavy", dur = 0.52f, hitFrom = 0.13f, hitTo = 0.40f, lunge = 9f, dmg = 32f, knock = 7.5f, tier = 2, limb = Limb.Blade, radius = 0.15f, point = true };
        static readonly Move AirSlash = new Move { clip = "airslash", whoosh = "whoosh_sword_2", dur = 0.32f, hitFrom = 0.04f, hitTo = 0.25f, lunge = 4f, dmg = 16f, knock = 3.5f, tier = 1, limb = Limb.Blade, radius = 0.15f, air = true };
        static readonly Move Plunge = new Move { clip = "plunge", land = "plungeland", whoosh = "whoosh_sword_heavy", dur = 1.6f, hitFrom = 0.10f, hitTo = 9f, lunge = 1.5f, dmg = 30f, knock = 4f, tier = 2, limb = Limb.Blade, radius = 0.18f, air = true, dive = true, spike = true, point = true };
        static readonly Move DashCut = new Move { clip = "dashcut", whoosh = "whoosh_sword_3", dur = 0.38f, hitFrom = 0f, hitTo = 0.27f, lunge = 11f, dmg = 20f, knock = 3f, tier = 1, limb = Limb.Blade, radius = 0.16f };
        static readonly Move SwordThrow = new Move { clip = "swthrow", whoosh = "kunai_throw", dur = 0.42f, hitFrom = 9f, hitTo = 0f, lunge = 2f, point = true };

        PlayerController _pc;
        Move _cur;
        int _chain, _airHits;
        float _t, _hurtT, _throwCd, _throwFull, _dashRecent, _landT;
        bool _hitDone, _queueLight, _queueHeavy, _dashQueued, _hitLanded, _landed;
        readonly List<TrailRenderer> _trails = new List<TrailRenderer>();
        readonly List<Enemy> _struck = new List<Enemy>();
        readonly List<Collider2D> _touched = new List<Collider2D>();
        float _power = 1f, _fist = 1f, _blade = 1f;      // the sword itself; what his training adds to fists and to the blade
        readonly Swing _swing = new Swing();
        float _maxReach;
        BladeSmear _smear;
        SwordHold _hold;
        Transform _bladeTip, _swordRoot;
        string _swordModel;
        ThrownSword _thrown;
        Enemy _held;

        /// <summary>Sword in hand (he has one, and has not thrown it).</summary>
        public bool Armed { get { return sword && _thrown == null; } }
        /// <summary>The sword is out of his hand; SwordReady says whether it can be called back yet.</summary>
        public bool SwordAway { get { return _thrown != null; } }
        public bool SwordReady { get { return _thrown != null && _thrown.CanRecall; } }
        public bool Busy { get { return _cur != null; } }
        /// <summary>1 when he can throw again, less while he is still getting his breath back (the Throw button shows it).</summary>
        public float ThrowReady { get { return _throwCd <= 0f || _throwFull <= 0f ? 1f : 1f - Mathf.Clamp01(_throwCd / _throwFull); } }

        Move[] Light { get { return Armed ? Blade : Fists; } }
        Move Heavy { get { return Armed ? Thrust : Kick; } }
        Move AirLight { get { return Armed ? AirSlash : AirKick; } }
        Move AirHeavy { get { return Armed ? Plunge : DiveKick; } }

        void Start()
        {
            _pc = GetComponent<PlayerController>();
            _fist = Upgrades.FistPower;
            // white swing arcs on hands and feet, as in the reference fights
            foreach (var t in new[] { _pc.rig.handL, _pc.rig.handR, _pc.rig.joints[(int)J.FootL], _pc.rig.joints[(int)J.FootR] })
                _trails.Add(Weapons.Trail(t, 0.13f, 0.085f));
            if (sword)
            {
                bool shadow = GameRoot.Level >= Progress.ShadowFrom;      // the Training Sword first, the Shadow Sword for the last regions
                _swordModel = shadow ? "Sword_Shadow" : "Sword_Training";
                Transform sheath;
                _swordRoot = Weapons.Sword(_pc.rig.handR, _swordModel, new Color(0.90f, 0.94f, 1f), out sheath);
                if (sheath != null) Weapons.Sheathe(sheath, _pc.rig.joints[(int)J.Spine], _pc.rig.spec.torso);
                _hold = _swordRoot.gameObject.AddComponent<SwordHold>();
                _bladeTip = _swordRoot.Find("Tip");
                _smear = BladeSmear.Create(_swordRoot, _bladeTip, shadow ? new Color(0.50f, 0.82f, 1f, 0.95f) : new Color(1f, 1f, 1f, 0.92f));
                if (shadow) _power = 1.25f;
            }
            _blade = _power * Upgrades.SwordPower;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _throwCd -= dt;
            if (dead) return;
            var f = _pc.controlEnabled && GameInput.I != null ? GameInput.I.Frame : default(InputFrame);
            if (_pc.state == MoveState.Dash) { _dashRecent = 0.16f; if (f.lightDown) _dashQueued = true; }
            else _dashRecent -= dt;
            if (_hurtT > 0f)
            {
                _hurtT -= dt;
                if (_hurtT <= 0f) Release();
                return;
            }
            if (_cur == null)
            {
                if (_pc.state != MoveState.Normal) return;
                bool up = !_pc.grounded;
                if ((_dashQueued || f.lightDown) && _dashRecent > 0f && !up) { _dashQueued = false; Begin(Armed ? DashCut : DashPunch, -1); }
                else if (f.throwDown) Throw();
                else if (f.lightDown) Begin(up ? AirLight : Light[0], up ? -1 : 0);
                else if (f.heavyDown) Begin(up ? AirHeavy : Heavy, -1);
                if (_dashRecent <= 0f) _dashQueued = false;
                return;
            }

            _t += dt;
            if (f.lightDown) _queueLight = true;
            if (f.heavyDown) _queueHeavy = true;
            if (_pc.state != MoveState.Normal) { Release(); return; }       // dashing or sliding cancels the attack
            if (_cur == Toss) Carrying();
            if (_cur == SwordThrow && !_hitDone && _t >= 0.13f) { _hitDone = true; LetFly(); }
            if (_cur.dive) { Dive(dt); return; }

            // the lunge bursts forward and eases to a stop just after the blow lands, instead of switching on and off
            float lu = Mathf.Clamp01(_t / (Mathf.Min(_cur.hitFrom, 0.3f) + 0.11f));
            _pc.lockVx = _pc.facing * _cur.lunge * 2.1f * (1f - lu) * (1f - lu);
            if (_cur.whirl)
            {
                float u = Mathf.Clamp01((_t - 0.03f) / 0.31f);
                _pc.spin = u < 1f ? 360f * u * u * (3f - 2f * u) : 0f;
            }

            // he has just knocked someone into the air: the next tap goes up after them
            if (_hitLanded && _cur.launch > 0f && _queueLight && _t >= _cur.dur * 0.5f) { _pc.AirBoost(14.5f); Begin(AirLight, -1); return; }
            if (_cur.air)
            {
                if (_pc.grounded && _t > 0.08f) { Release(); return; }       // came down in the middle of it
                if (_t >= _cur.dur * 0.6f && _queueHeavy) Begin(AirHeavy, -1);
                else if (_t >= _cur.dur * 0.6f && _queueLight) Begin(AirLight, -1);
                else if (_t >= _cur.dur) Release();
                return;
            }
            if (_cur == Toss || _cur == SwordThrow) { if (_t >= _cur.dur) Release(); return; }
            if (_t >= _cur.dur * 0.62f && _queueHeavy) Begin(Heavy, -1);
            else if (_t >= _cur.dur * 0.62f && _queueLight && _chain >= 0 && _chain < Light.Length - 1) Begin(Light[_chain + 1], _chain + 1);
            else if (_t >= _cur.dur) Release();
        }

        void Begin(Move m, int chain)
        {
            bool carryOn = _cur != null && _cur.air && m.air;       // one blow after another in the same leap
            _cur = m; _chain = chain; _t = 0f; _hitDone = false; _queueLight = _queueHeavy = false; _hitLanded = false; _landed = false;
            if (!carryOn) _airHits = 0;
            _struck.Clear(); _touched.Clear(); _maxReach = 0f;
            _pc.spin = 0f; _pc.diving = false;
            var rig = _pc.rig;
            bool blade = m.limb == Limb.Blade && Armed;
            _swing.Set(blade ? rig.handR : m.limb == Limb.HandL ? rig.handL : m.limb == Limb.FootL || m.limb == Limb.FootR ? rig.joints[(int)(m.limb == Limb.FootL ? J.FootL : J.FootR)] : rig.handR,
                       blade ? _bladeTip : null, m.radius * rig.spec.scale);
            float ix = GameInput.I.Frame.move.x;
            if (Mathf.Abs(ix) > 0.25f) _pc.facing = ix > 0f ? 1 : -1;
            else if (m != Toss)
            {
                // no direction held: turn to whoever is nearest, so a blow thrown by feel still goes the right way
                Enemy near = null; float nd = m == SwordThrow ? 11f : 3.0f;
                foreach (var e in Enemy.All)
                {
                    if (e == null || e.dead) continue;
                    Vector2 d = e.transform.position - transform.position;
                    if (Mathf.Abs(d.y) > (m.air ? 3.2f : 1.8f) || Mathf.Abs(d.x) > nd) continue;
                    nd = Mathf.Abs(d.x); near = e;
                }
                if (near != null) _pc.facing = near.transform.position.x >= transform.position.x ? 1 : -1;
            }
            _pc.moveLock = true; _pc.animLocked = true;
            _pc.anim.speed = 1f;
            _pc.anim.Play(m.clip, 0.02f, true);
            if (_hold != null) _hold.grip = !Armed || m == Toss ? Grip.Carry : m.point ? Grip.Point : Grip.Cut;
            if (_smear != null) _smear.emitting = blade;
            foreach (var tr in _trails) tr.emitting = !blade && m != SwordThrow;
            Sfx.Play(m.whoosh, 0.9f);
            if (m.tier > 0) Sfx.Play("effort_" + Random.Range(1, 4), 0.7f);
            if (m.dive) _pc.AirBoost(2.5f);        // a beat of hang before the drop
        }

        void Release()
        {
            if (LogHits && _cur != null) Debug.Log("[Swing] " + _cur.clip + " furthest=" + _maxReach.ToString("F2"));
            _cur = null;
            if (_held != null) { _held.Drop(); _held = null; }
            if (_pc == null) return;
            _pc.moveLock = false; _pc.animLocked = false; _pc.lockVx = 0f; _pc.spin = 0f; _pc.diving = false;
            foreach (var tr in _trails) tr.emitting = false;
            if (_smear != null) _smear.emitting = false;
            if (_hold != null) _hold.grip = Grip.Carry;
        }

        // ------------------------------------------------------------------ plunging attacks
        void Dive(float dt)
        {
            if (!_landed)
            {
                _pc.diving = _t > 0.11f;
                _pc.lockVx = _pc.facing * _cur.lunge;
                if (_pc.grounded && _t > 0.05f)
                {
                    _landed = true; _landT = 0f;
                    _pc.diving = false; _pc.lockVx = 0f;
                    _pc.anim.Play(_cur.land, 0.02f, true);
                    Shock();
                }
                else if (_t > 1.5f) Release();
                return;
            }
            _landT += dt;
            if (_landT > 0.30f) Release();
        }

        /// <summary>He has come down: everyone close by is thrown off their feet.</summary>
        void Shock()
        {
            Vector2 p = transform.position;
            Fx.Slam(new Vector3(p.x, p.y, -0.2f));
            if (Armed && _hitLanded) Sfx.Play("finisher_stinger", 0.5f);
            foreach (var c in Physics2D.OverlapCircleAll(p + new Vector2(0f, 0.4f), 1.9f, Layers.EnemyMask))
            {
                var e = c.GetComponent<Enemy>();
                if (e == null || !e.Hittable || _struck.Contains(e)) continue;
                _struck.Add(e);
                int dir = e.transform.position.x >= p.x ? 1 : -1;
                e.TakeHit(_cur.dmg * 0.5f * (Armed ? _blade : _fist), dir, 4f, 1, 6.5f);
                Fx.Impact(e.Chest, dir, 1, Armed);
            }
        }

        // ------------------------------------------------------------------ throwing
        void Throw()
        {
            // the sword is out there: the same button calls it back, from wherever it is
            if (_thrown != null) { if (_thrown.CanRecall) _thrown.Recall(); return; }
            if (_throwCd > 0f) { if (_throwCd > 0.35f) Sfx.Play("ui_back", 0.5f, 0f); return; }      // not ready yet
            if (Armed) { _throwCd = _throwFull = 0f; Begin(SwordThrow, -1); return; }
            if (!_pc.grounded) return;
            _throwCd = _throwFull = 0.3f;
            // bare hands: take hold of whoever is within reach and hurl him at the rest; nobody there, it is a shove
            float ix = GameInput.I.Frame.move.x;
            Enemy grab = null; float best = 1.35f;
            foreach (var e in Enemy.All)
            {
                if (e == null || !e.Throwable) continue;
                Vector2 d = e.transform.position - transform.position;
                if (Mathf.Abs(d.y) > 0.9f || Mathf.Abs(d.x) > best) continue;
                if (Mathf.Abs(ix) > 0.25f && d.x * ix < 0f) continue;       // he is facing the other way
                best = Mathf.Abs(d.x); grab = e;
            }
            if (grab == null) { Begin(Push, -1); return; }
            if (Mathf.Abs(ix) <= 0.25f) _pc.facing = grab.transform.position.x >= transform.position.x ? 1 : -1;
            Begin(Toss, -1);
            _throwCd = _throwFull = Upgrades.ThrowRecharge * 0.6f;       // a man is lighter work than calling the blade back, but it still takes breath
            _pc.lockVx = 0f;
            _held = grab;
            grab.Hold();
        }

        /// <summary>The enemy in his hands: from in front of him, up over his head, then gone.</summary>
        void Carrying()
        {
            _pc.lockVx = 0f;
            if (_held == null) return;
            if (_held.dead) { _held = null; return; }
            float s = _pc.rig.spec.scale;
            Vector2 hero = transform.position;
            if (_t < 0.36f)
            {
                float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.26f, _t));
                Vector2 front = hero + new Vector2(_pc.facing * 0.6f, 0.05f), over = hero + new Vector2(_pc.facing * 0.05f, 1.32f * s);
                _held.Carry(Vector2.Lerp(front, over, u), u);
                return;
            }
            var e = _held; _held = null; _hitDone = true;
            e.Hurl(new Vector2(_pc.facing * 13.5f, 1.4f), 16f * _fist);          // flat and hard: he goes through whoever stands in the way
            Sfx.Play("whoosh_kick", 1f);
            GameRoot.I.cam.AddTrauma(0.2f);
        }

        /// <summary>The sword leaves his hand.</summary>
        void LetFly()
        {
            if (!Armed) return;
            float s = _pc.rig.spec.scale;
            Vector3 from = new Vector3(transform.position.x + _pc.facing * 0.35f, transform.position.y + 0.92f * s, 0f);
            var trail = _smear != null ? _smear.color : Color.white;
            _thrown = ThrownSword.Launch(this, _swordModel, from, _pc.facing, 30f * _blade, trail);
            _swordRoot.gameObject.SetActive(false);
            if (_smear != null) _smear.emitting = false;
        }

        /// <summary>Called by the sword when it is back in his hand.</summary>
        public void SwordBack()
        {
            _thrown = null;
            if (_swordRoot != null) _swordRoot.gameObject.SetActive(true);
            if (_hold != null) { _hold.grip = Grip.Carry; _swordRoot.localRotation = Quaternion.Euler(-24f, 0f, 0f); }
            Sfx.Play("sword_clash", 0.45f);
            Fx.Flash(_pc.rig.handR.position + new Vector3(0f, 0f, -0.2f), 0.9f, new Color(1f, 1f, 1f, 0.7f));
            _throwCd = _throwFull = Upgrades.ThrowRecharge;              // it is a while before he can throw it again; training shortens the wait
        }

        /// <summary>After the animation has moved for this frame, see what the limb touched on its way.</summary>
        void LateUpdate()
        {
            if (_cur == null || _t < _cur.hitFrom || _t > _cur.hitTo || (_cur.dive && _landed)) return;
            bool blade = _cur.limb == Limb.Blade && Armed;
            _maxReach = Mathf.Max(_maxReach, _swing.Reach(transform.position, _pc.facing));
            _swing.Step(Layers.EnemyMask | Layers.GroundMask | (1 << Layers.Trigger), (col, point) =>
            {
                var e = col.GetComponent<Enemy>();
                if (e == null)
                {
                    // not a fighter: a crate, a jar, a lever... each is struck once per blow
                    if (_touched.Contains(col)) return;
                    _touched.Add(col);
                    var thing = col.GetComponentInParent<IHittable>();
                    if (thing != null && thing.Hit(_cur.dmg * (blade ? _blade : _fist), _pc.facing, point, _cur.tier)) Fx.Thud(new Vector3(point.x, point.y, -0.3f), _pc.facing);
                    return;
                }
                if (!e.Hittable || _struck.Contains(e)) return;
                _struck.Add(e);
                int dir = _cur.whirl ? (e.transform.position.x >= transform.position.x ? 1 : -1) : _pc.facing;
                bool finish = _cur.dive && e.Downed;                         // the point driven into a man on the ground
                bool wasGuarding = e.Guarding;
                e.TakeHit(_cur.dmg * (blade ? _blade : _fist) * (finish ? 1.6f : 1f), dir, _cur.knock, _cur.tier, _cur.launch, _cur.spike);
                if (wasGuarding && e.Guarding)
                {
                    // stopped on his guard: no blood, and the hero's own blow is checked for an instant
                    _hitLanded = false;
                    if (LogHits) Debug.Log("[Blocked] " + _cur.clip);
                    return;
                }
                Fx.Impact(new Vector3(point.x, point.y, -0.3f), dir, finish ? 2 : _cur.tier, blade, blade && _cur.point && !_cur.dive && !_cur.whirl);
                if (finish) Fx.Blood(new Vector3(point.x, point.y, -0.3f), Vector2.up, 14, 8f, 75f, 3);
                _hitLanded = true;
                if (_cur.air && !_cur.dive && !_pc.grounded && _airHits++ < 3) _pc.AirBoost(6.5f);      // a blow that lands keeps him up there
                if (blade && e.kind.sword) Sfx.Play("sword_clash", 0.7f);
                if (LogHits) Debug.Log("[Hit] " + _cur.clip + " contact=" + ((point.x - transform.position.x) * _pc.facing).ToString("F2") + " gap=" + Mathf.Abs(e.transform.position.x - transform.position.x).ToString("F2"));
            });
        }

        /// <summary>Standing over a beaten enemy gets a little breath back, so a long region stays winnable.</summary>
        public void Heal(float amount)
        {
            if (dead) return;
            hp = Mathf.Min(maxHp, hp + amount);
            if (Hud.I != null) Hud.I.SetHealth(hp / maxHp);
        }

        /// <summary>Back on his feet with full health, and a few seconds in which nothing can touch him.</summary>
        public void Revive()
        {
            dead = false; hp = maxHp; _hurtT = 0f;
            Release();
            _pc.anim.Play("idle", 0.12f, true);
            _pc.GrantInvuln(3f);
            if (Hud.I != null) Hud.I.SetHealth(1f);
        }

        /// <summary>A trap, or a fall out of the world: one touch and this try is over, however much health was left.</summary>
        public void Slain(int dir, bool always = false)
        {
            if (dead || (!always && (_pc.Invulnerable || TrapProof))) return;
            hp = 0f; dead = true;
            Release();
            _pc.moveLock = true; _pc.animLocked = true; _pc.lockVx = 0f;
            _pc.anim.Play("death", 0.03f, true);
            _pc.Knock(new Vector2(dir * 3f, 6f));
            Sfx.Play("player_hurt");
            Sfx.Play("hit_heavy_" + Random.Range(1, 3));
            Settings.Buzz(90);
            Fx.Blood(transform.position + new Vector3(0f, 0.7f * _pc.rig.spec.scale, -0.3f), new Vector2(dir * 0.3f, 1f), 22, 9f, 70f, 4);
            GameRoot.I.cam.AddTrauma(0.6f);
            GameRoot.I.HitStop(0.08f);
            if (Hud.I != null) Hud.I.SetHealth(0f);
            GameRoot.I.PlayerDefeated();
        }

        public void TakeHit(float dmg, int dir, float knock = 6f)
        {
            if (dead || _pc.Invulnerable || _hurtT > 0f) return;
            hp -= dmg;
            Release();
            _hurtT = 0.30f;
            _pc.moveLock = true; _pc.animLocked = true; _pc.lockVx = dir * 3f;
            _pc.anim.Play("hit", 0.02f, true);
            _pc.Knock(new Vector2(dir * knock, 5f));
            _pc.GrantInvuln(0.8f);
            Sfx.Play("player_hurt");
            Settings.Buzz(45);
            Sfx.Play("hit_light_" + Random.Range(1, 4));
            Fx.Blood(transform.position + new Vector3(0f, 0.8f * _pc.rig.spec.scale, -0.3f), new Vector2(dir, 0.5f), 7, 6f, 40f, 1);
            GameRoot.I.cam.AddTrauma(0.4f);
            GameRoot.I.HitStop(0.05f);
            if (Hud.I != null) Hud.I.SetHealth(Mathf.Max(0f, hp) / maxHp);
            if (hp <= 0f)
            {
                dead = true;
                _pc.anim.Play("death", 0.03f, true);
                GameRoot.I.PlayerDefeated();
            }
        }
    }
}

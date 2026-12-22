using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>What kind of enemy: numbers and colours. One class drives them all.</summary>
    public class EnemyKind
    {
        public string name = "Grunt", title = "", attackClip = "jab", windClip = "e_wind";
        public float hp = 36f, speed = 3.4f, damage = 12f, reach = 1.00f, windup = 0.42f, strikeDur = 0.18f, hitT = 0.07f, recover = 0.55f, lunge = 5f, scale = 1.18f, detect = 10f;
        public int coins = 15, combo = 1;
        public int poise = 3;                 // how many blows in a row he takes before he does something about it
        public int style;                     // what he does then: 0 raises his guard, 1 guards and parries a heavy blow on a fresh guard, 2 springs back and pounces
        public bool sword, heavy, boss;
        public Color body = new Color(0.20f, 0.12f, 0.08f), scarf = new Color(0.88f, 0.68f, 0.36f), eye = Color.white, rim = new Color(0.42f, 0.50f, 0.70f), blade = new Color(0.80f, 0.84f, 0.92f);

        public static readonly EnemyKind Grunt = new EnemyKind();
        public static readonly EnemyKind Swordsman = new EnemyKind
        {
            name = "Swordsman", hp = 62f, speed = 3.7f, damage = 16f, reach = 1.55f, windup = 0.38f, strikeDur = 0.30f, hitT = 0.10f, lunge = 6f, sword = true,
            attackClip = "slash1", coins = 25, poise = 2, style = 1, body = new Color(0.09f, 0.10f, 0.17f), scarf = new Color(0.20f, 0.45f, 0.88f),
        };
        public static readonly EnemyKind Brute = new EnemyKind
        {
            name = "Brute", hp = 130f, speed = 2.3f, damage = 20f, reach = 1.10f, windup = 0.70f, strikeDur = 0.50f, hitT = 0.08f, recover = 0.9f, lunge = 3f, scale = 1.5f, heavy = true,
            attackClip = "e_slam", windClip = "e_slamwind", coins = 45, body = new Color(0.17f, 0.07f, 0.06f), scarf = new Color(0.58f, 0.08f, 0.08f),
        };
        public static readonly EnemyKind Assassin = new EnemyKind
        {
            name = "Assassin", hp = 46f, speed = 6.2f, damage = 13f, reach = 1.70f, windup = 0.26f, strikeDur = 0.22f, hitT = 0.09f, recover = 0.7f, lunge = 12f, scale = 1.08f,
            attackClip = "cross", coins = 28, poise = 2, style = 2, body = new Color(0.06f, 0.05f, 0.10f), scarf = new Color(0.58f, 0.20f, 0.88f), eye = new Color(1f, 0.45f, 0.9f), rim = new Color(0.6f, 0.3f, 0.9f),
        };
        // ---- the eight bosses, one at the end of each world. Their numbers are final: a boss is not scaled by the stage.
        public static readonly EnemyKind StreetBoss = new EnemyKind
        {
            name = "StreetBoss", title = "THE STREET BOSS", hp = 220f, speed = 2.6f, damage = 14f, reach = 1.15f, windup = 0.66f, strikeDur = 0.50f, hitT = 0.08f, recover = 0.85f, lunge = 3.5f, scale = 1.6f,
            heavy = true, boss = true, combo = 1, attackClip = "e_slam", windClip = "e_slamwind", coins = 200, detect = 14f,
            body = new Color(0.16f, 0.09f, 0.05f), scarf = new Color(0.90f, 0.20f, 0.14f), eye = new Color(1f, 0.85f, 0.5f), rim = new Color(0.9f, 0.45f, 0.25f),
        };
        public static readonly EnemyKind Stalker = new EnemyKind
        {
            name = "Stalker", title = "THE FOREST STALKER", hp = 300f, speed = 6.0f, damage = 13f, reach = 1.70f, windup = 0.28f, strikeDur = 0.22f, hitT = 0.09f, recover = 0.65f, lunge = 12f, scale = 1.35f,
            boss = true, combo = 2, attackClip = "cross", coins = 250, detect = 15f,
            body = new Color(0.03f, 0.08f, 0.05f), scarf = new Color(0.30f, 0.85f, 0.35f), eye = new Color(0.7f, 1f, 0.6f), rim = new Color(0.3f, 0.9f, 0.5f),
        };
        public static readonly EnemyKind Guardian = new EnemyKind
        {
            name = "Guardian", title = "THE TEMPLE GUARDIAN", hp = 420f, speed = 2.8f, damage = 18f, reach = 1.20f, windup = 0.60f, strikeDur = 0.50f, hitT = 0.08f, recover = 0.8f, lunge = 4f, scale = 1.8f,
            heavy = true, boss = true, combo = 2, attackClip = "e_slam", windClip = "e_slamwind", coins = 300, detect = 14f,
            body = new Color(0.12f, 0.11f, 0.13f), scarf = new Color(0.92f, 0.76f, 0.20f), eye = new Color(1f, 0.82f, 0.3f), rim = new Color(0.9f, 0.7f, 0.3f),
        };
        public static readonly EnemyKind SandBlade = new EnemyKind
        {
            name = "SandBlade", title = "THE SAND BLADE", hp = 520f, speed = 4.2f, damage = 18f, reach = 1.75f, windup = 0.34f, strikeDur = 0.30f, hitT = 0.10f, recover = 0.6f, lunge = 7f, scale = 1.45f,
            sword = true, boss = true, combo = 2, attackClip = "slash1", coins = 350, detect = 15f,
            body = new Color(0.14f, 0.10f, 0.05f), scarf = new Color(0.95f, 0.72f, 0.25f), eye = new Color(1f, 0.9f, 0.6f), rim = new Color(1f, 0.75f, 0.35f), blade = new Color(1f, 0.86f, 0.55f),
        };
        public static readonly EnemyKind FrostGiant = new EnemyKind
        {
            name = "FrostGiant", title = "THE FROST GIANT", hp = 680f, speed = 2.6f, damage = 22f, reach = 1.30f, windup = 0.62f, strikeDur = 0.50f, hitT = 0.08f, recover = 0.8f, lunge = 4f, scale = 1.95f,
            heavy = true, boss = true, combo = 2, attackClip = "e_slam", windClip = "e_slamwind", coins = 400, detect = 15f,
            body = new Color(0.62f, 0.72f, 0.84f), scarf = new Color(0.20f, 0.50f, 0.95f), eye = new Color(0.1f, 0.3f, 0.7f), rim = new Color(0.6f, 0.85f, 1f),
        };
        public static readonly EnemyKind ForgeMaster = new EnemyKind
        {
            name = "ForgeMaster", title = "THE FORGE MASTER", hp = 800f, speed = 3.0f, damage = 24f, reach = 1.30f, windup = 0.56f, strikeDur = 0.50f, hitT = 0.08f, recover = 0.7f, lunge = 5f, scale = 1.85f,
            heavy = true, boss = true, combo = 2, attackClip = "e_slam", windClip = "e_slamwind", coins = 450, detect = 15f,
            body = new Color(0.15f, 0.05f, 0.03f), scarf = new Color(1f, 0.45f, 0.08f), eye = new Color(1f, 0.6f, 0.2f), rim = new Color(1f, 0.4f, 0.1f),
        };
        public static readonly EnemyKind SkyWarden = new EnemyKind
        {
            name = "SkyWarden", title = "THE SKY WARDEN", hp = 900f, speed = 5.6f, damage = 20f, reach = 1.80f, windup = 0.32f, strikeDur = 0.30f, hitT = 0.10f, recover = 0.55f, lunge = 9f, scale = 1.5f,
            sword = true, boss = true, combo = 3, attackClip = "slash2", coins = 500, detect = 16f,
            body = new Color(0.05f, 0.05f, 0.14f), scarf = new Color(0.55f, 0.75f, 1f), eye = new Color(0.8f, 0.9f, 1f), rim = new Color(0.5f, 0.6f, 1f), blade = new Color(0.65f, 0.85f, 1f),
        };
        public static readonly EnemyKind Masked = new EnemyKind
        {
            name = "Masked", title = "THE MASKED ONE", hp = 1200f, speed = 5.0f, damage = 22f, reach = 1.85f, windup = 0.34f, strikeDur = 0.30f, hitT = 0.10f, recover = 0.6f, lunge = 8f, scale = 1.55f,
            sword = true, boss = true, combo = 3, attackClip = "slash2", coins = 1000, detect = 16f,
            body = new Color(0.035f, 0.035f, 0.045f), scarf = new Color(0.46f, 0.12f, 0.58f), eye = new Color(1f, 0.22f, 0.18f), rim = new Color(0.7f, 0.2f, 0.9f), blade = new Color(1f, 0.38f, 0.32f),
        };
    }

    /// <summary>Small bar floating over an enemy's head.</summary>
    public class HealthBar : MonoBehaviour
    {
        Transform _actor, _fill;
        float _height, _width, _shown = 1f, _target = 1f;

        public static HealthBar Create(Transform actor, float height, float width)
        {
            var go = new GameObject("HealthBar");
            go.transform.SetParent(actor, false);
            var hb = go.AddComponent<HealthBar>();
            hb._actor = actor; hb._height = height; hb._width = width;
            Quad(go.transform, new Color(0f, 0f, 0f, 0.78f), new Vector3(width + 0.07f, 0.15f, 1f), 0);
            hb._fill = Quad(go.transform, new Color(0.95f, 0.16f, 0.13f), new Vector3(width, 0.085f, 1f), 1);
            hb.LateUpdate();
            return hb;
        }

        static Transform Quad(Transform parent, Color c, Vector3 scale, int order)
        {
            var go = new GameObject("Bar");
            go.transform.SetParent(parent, false);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = MeshGen.Quad;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mats.Sprite(c);
            mr.sortingOrder = 20 + order;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        public void Set(float fraction) { _target = Mathf.Clamp01(fraction); }
        public void Hide() { gameObject.SetActive(false); }

        void LateUpdate()
        {
            if (_actor == null) return;
            _shown = Mathf.Lerp(_shown, _target, 1f - Mathf.Exp(-14f * Time.deltaTime));
            transform.position = _actor.position + new Vector3(0f, _height, -0.4f);
            transform.rotation = Quaternion.identity;
            _fill.localScale = new Vector3(Mathf.Max(0.001f, _width * _shown), 0.085f, 1f);
            _fill.localPosition = new Vector3(-_width * (1f - _shown) * 0.5f, 0f, -0.01f);
        }
    }

    /// <summary>
    /// Every enemy. On his feet he walks up, telegraphs, strikes (once or in a combo) and recovers. Hit, he staggers;
    /// hit hard he is knocked off his feet, hit by a launching blow he goes up turning over and can be struck again in
    /// the air. He lands on his back, lies there a moment (only a blow aimed at the ground reaches him), and gets up.
    /// He can be picked up and thrown at the others, and run through with a thrown sword. Big ones and bosses are too
    /// heavy for any of that: they only give ground. Beaten, he falls where he stands or wherever the last blow sent him.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class Enemy : MonoBehaviour
    {
        public static readonly List<Enemy> All = new List<Enemy>();
        /// <summary>How strong the enemies of the stage being played are; set before they are spawned.</summary>
        public static Might Tune = Might.Base;
        public EnemyKind kind;
        public float hp, maxHp;
        public bool dead { get; private set; }
        public bool engaged { get; private set; }

        enum S { Idle, Chase, Windup, Strike, Recover, Hurt, Guard, Evade, Air, Down, Rise, Held, Dead }
        S _s = S.Idle;
        Rigidbody2D _rb;
        CapsuleCollider2D _col;
        StickRig _rig;
        PoseAnimator _anim;
        HealthBar _bar;
        SwordHold _hold;
        BladeSmear _smear;
        int _facing = -1, _combo, _juggle;
        float _t, _airT, _landDmg, _homeY, _poolT = -1f;
        bool _hitDone, _struckPlayer, _hurled, _deadAir, _impaled;
        // strength for this stage, and what he does about being hit again and again
        float _dmg = 1f, _tempo, _guardChance, _lastHit = -9f, _noGuard, _steady, _counterT;
        int _chain, _guard;
        float _landDmgBase = 16f;
        bool _guardNext, _armored, _pounce;
        Vector2 _standSize, _standOffset;
        readonly Swing _swing = new Swing();
        readonly List<Enemy> _others = new List<Enemy>();
        Transform _bladeTip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); Tune = Might.Base; }

        /// <summary>Can a blow land on him right now?</summary>
        public bool Hittable { get { return !dead && _s != S.Held && _s != S.Evade; } }
        public bool Downed { get { return _s == S.Down; } }
        /// <summary>Light enough, and on his feet or on the ground, to be picked up.</summary>
        public bool Throwable { get { return !dead && !kind.heavy && !kind.boss && _s != S.Held && _s != S.Air; } }
        public Vector3 Chest { get { return transform.position + new Vector3(0f, (_s == S.Down ? 0.25f : 0.8f) * kind.scale, -0.3f); } }
        /// <summary>His guard is up: light blows from the front do next to nothing.</summary>
        public bool Guarding { get { return _s == S.Guard; } }
        /// <summary>In the middle of a blow that light hits will not stop (the answer out of a guard).</summary>
        public bool Armored { get { return _armored && (_s == S.Windup || _s == S.Strike); } }
        /// <summary>The middle of his body, which a thrown sword stays in and moves with.</summary>
        public Transform Belly { get { return _rig.joints[(int)J.Hips]; } }
        public int Facing { get { return _facing; } }

        public static Enemy Spawn(Vector2 pos, EnemyKind kind)
        {
            var go = new GameObject(kind.name) { layer = Layers.Enemy };
            go.transform.position = pos;
            var e = go.AddComponent<Enemy>();
            e.kind = kind; e._homeY = pos.y;
            // bosses keep their own numbers; everyone else is as strong as the stage says
            e.maxHp = e.hp = kind.hp * (kind.boss ? 1f : Tune.hp);
            e._dmg = kind.boss ? 1f : Tune.damage;
            e._tempo = Tune.tempo;
            e._guardChance = kind.heavy || kind.boss ? 0f : (kind.sword ? 0.55f : kind.poise <= 2 ? 0.45f : 0.25f) + 0.42f * Tune.tempo;
            e._rb = go.AddComponent<Rigidbody2D>();
            e._rb.gravityScale = 5f; e._rb.freezeRotation = true;
            e._rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            e._rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = go.AddComponent<CapsuleCollider2D>();
            col.size = e._standSize = new Vector2(0.55f * Mathf.Max(1f, kind.scale / 1.18f), 1.2f * kind.scale);
            col.offset = e._standOffset = new Vector2(0f, 0.6f * kind.scale);
            col.sharedMaterial = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
            e._col = col;
            var spec = RigSpec.StickNinja();
            spec.scale = kind.scale; spec.body = kind.body; spec.accent = kind.scarf; spec.eye = kind.eye; spec.rim = kind.rim;
            e._rig = StickRig.Create(go.transform, spec);
            e._anim = e._rig.gameObject.AddComponent<PoseAnimator>();
            e._anim.rig = e._rig; e._anim.clips = PoseLibrary.Hero;
            e._anim.Play("idle");
            if (kind.sword)
            {
                Transform sheath;
                var katana = Weapons.Sword(e._rig.handR, kind.boss ? "Sword_Crimson" : "Sword_Iron", kind.blade, out sheath);
                if (sheath != null) Destroy(sheath.gameObject);
                e._hold = katana.gameObject.AddComponent<SwordHold>();
                e._bladeTip = katana.Find("Tip");
                e._smear = BladeSmear.Create(katana, e._bladeTip, new Color(kind.blade.r, kind.blade.g, kind.blade.b, 0.75f));
            }
            e._bar = HealthBar.Create(go.transform, 1.30f * kind.scale + 0.2f, kind.boss ? 1.6f : 0.9f);
            All.Add(e);
            return e;
        }

        void OnDestroy() { if (_smear != null) Destroy(_smear.gameObject); }

        /// <summary>Lying down he is a low, long shape; standing, a tall one.</summary>
        void Lying(bool lying)
        {
            _col.direction = lying ? CapsuleDirection2D.Horizontal : CapsuleDirection2D.Vertical;
            _col.size = lying ? new Vector2(1.05f * kind.scale, 0.42f * kind.scale) : _standSize;
            _col.offset = lying ? new Vector2(0f, 0.21f * kind.scale) : _standOffset;
        }

        void Sword(bool cutting)
        {
            if (_hold != null) _hold.striking = cutting;
            if (_smear != null) _smear.emitting = cutting && _s == S.Strike;
        }

        bool OnGround() { return Physics2D.Raycast(_rb.position + new Vector2(0f, 0.25f), Vector2.down, 0.37f, Layers.SolidMask); }

        /// <summary>How many of the others who are also waiting stand between him and the hero, on his side.</summary>
        int Ahead(float adx, float dx)
        {
            int n = 0;
            float px = _rb.position.x - dx;
            for (int i = 0; i < All.Count; i++)
            {
                var e = All[i];
                if (e == null || e == this || e.dead || (e._s != S.Chase && e._s != S.Idle && e._s != S.Recover && e._s != S.Guard)) continue;
                float ex = e._rb.position.x - px;
                if (ex * -dx > 0f && Mathf.Abs(ex) < adx && Mathf.Abs(e._rb.position.y - _rb.position.y) < 1.5f) n++;
            }
            return Mathf.Min(n, 4);
        }

        /// <summary>A hop back out of the hero's reach, when he has been hit too often to stand there and cannot guard.</summary>
        bool TryEvade(int dir)
        {
            if (!Physics2D.Raycast(_rb.position + new Vector2(dir * 2.4f, 0.4f), Vector2.down, 1.6f, Layers.GroundMask)) return false;      // nothing to land on back there
            if (Physics2D.Raycast(_rb.position + new Vector2(0f, 0.6f * kind.scale), new Vector2(dir, 0f), 2.2f, Layers.GroundMask)) return false;   // a wall behind him
            _s = S.Evade; _t = 0.22f; _chain = 0; _guardNext = false; _armored = false; _impaled = false;
            _facing = -dir;
            _rb.linearVelocity = new Vector2(dir * 10f, 3.4f);
            _anim.speed = 1f; _anim.Play("fall", 0.05f, true);
            Fx.Dust(transform.position + new Vector3(0f, 0.1f, -0.2f), 2);
            Sfx.Play("dash", 0.6f);
            return true;
        }

        /// <summary>How many of the others are winding up or striking right now.</summary>
        int Striking()
        {
            int n = 0;
            for (int i = 0; i < All.Count; i++) { var e = All[i]; if (e != null && e != this && !e.kind.boss && (e._s == S.Windup || e._s == S.Strike)) n++; }
            return n;
        }

        void BeginWindup(bool first)
        {
            _s = S.Windup;
            if (first) _combo = 0;
            _t = (first ? kind.windup : kind.windup * 0.45f) * Mathf.Lerp(1f, 0.72f, _tempo);
            _anim.speed = 1f;
            _anim.Play(kind.windClip, 0.06f, true);                    // telegraph the blow
            Sword(true);
            // on later stages some blows are thrown with his whole weight: a red flash, and light hits will not stop it
            if (first && !kind.heavy && !kind.boss && !_armored && Random.value < _tempo * 0.8f)
            {
                _armored = true;
                Fx.Flash(Chest, 1.5f, new Color(1f, 0.25f, 0.2f, 0.85f));
                Sfx.Play("effort_" + Random.Range(1, 4), 0.6f);
            }
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Vector2 v = _rb.linearVelocity;
            if (_s == S.Dead)
            {
                // a body: it comes down wherever the last blow sent it, and blood spreads under it
                if (_deadAir)
                {
                    _airT += dt;
                    if (_airT > 0.10f && v.y <= 0.5f && OnGround())
                    {
                        _deadAir = false;
                        _rb.gravityScale = 5f;
                        _anim.speed = 1f; _anim.Play("down", 0.08f, true);
                        Fx.Dust(transform.position + new Vector3(0f, 0.1f, -0.2f));
                        Fx.Pool(transform.position);
                        Sfx.Play("land_soft", 0.7f);
                    }
                }
                else
                {
                    v.x = Mathf.MoveTowards(v.x, 0f, 24f * dt); _rb.linearVelocity = v;
                    if (_poolT > 0f) { _poolT -= dt; if (_poolT <= 0f) Fx.Pool(transform.position); }
                }
                return;
            }
            if (_s == S.Held) return;
            if (_rb.position.y < -12f) { All.Remove(this); Destroy(gameObject); return; }      // fell off the world
            var g = GameRoot.I;
            var player = g.player;
            float dx = player.transform.position.x - _rb.position.x, dy = player.transform.position.y - _rb.position.y;
            float adx = Mathf.Abs(dx);
            bool target = player.controlEnabled && !g.combat.dead;
            bool rage = kind.boss && hp < maxHp * 0.5f;                                      // bosses speed up at half health
            _t -= dt; _noGuard -= dt; _steady -= dt;
            switch (_s)
            {
                case S.Idle:
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * dt);
                    if (target && adx < kind.detect && Mathf.Abs(dy) < 3.5f)
                    {
                        _s = S.Chase;
                        if (!engaged) { engaged = true; if (kind.boss) g.BossEngaged(this); }
                    }
                    break;
                case S.Chase:
                {
                    if (!target) { _s = S.Idle; _anim.speed = 1f; _anim.Play("idle", 0.2f); break; }
                    _facing = dx >= 0f ? 1 : -1;
                    // One or two go in at a time; the rest stand off in a loose line and wait for an opening, so the
                    // hero faces men, not a heap of them standing in one spot.
                    bool level = Mathf.Abs(dy) < 1.6f;          // near enough his own height to be struck at
                    bool turn = level && (kind.boss || Striking() < (_tempo > 0.45f ? 2 : 1));
                    float want = turn ? kind.reach : kind.reach + 1.3f + 0.85f * Ahead(adx, dx);
                    float sp = kind.speed * (rage ? 1.25f : 1f) * Mathf.Lerp(1f, 1.15f, _tempo);
                    bool ground = OnGround();
                    if (ground) _homeY = _rb.position.y;        // "his own ground" is wherever he last stood
                    if (adx > want + (turn ? 0f : 0.3f))
                    {
                        // he follows down a step but not into a pit or off a cliff, and jumps up onto a ledge no higher than himself
                        bool floor = !ground || Physics2D.Raycast(_rb.position + new Vector2(_facing * 0.7f, 0.3f), Vector2.down, 2.1f, Layers.GroundMask);
                        if (floor)
                        {
                            v.x = Mathf.MoveTowards(v.x, _facing * sp, 26f * dt); _anim.speed = Mathf.Clamp(sp / 5.6f, 0.5f, 1.25f); _anim.Play(ground ? "run" : "fall", 0.14f);
                            if (ground && !kind.heavy && Physics2D.Raycast(_rb.position + new Vector2(0f, 0.35f), new Vector2(_facing, 0f), 0.75f, Layers.GroundMask))
                            {
                                var top = Physics2D.Raycast(_rb.position + new Vector2(_facing * 1.0f, 1.95f), Vector2.down, 1.9f, Layers.GroundMask);
                                bool head = Physics2D.Raycast(_rb.position + new Vector2(0f, 2.0f), new Vector2(_facing, 0f), 1.2f, Layers.GroundMask);
                                if (top.collider != null && top.distance > 0.2f && !head) { v.y = Mathf.Sqrt(2f * 49f * (2.25f - top.distance)); v.x = _facing * sp; }
                            }
                        }
                        else { v.x = 0f; _anim.speed = 1f; _anim.Play("idle", 0.2f); }       // will not walk off an edge
                    }
                    else if (turn) BeginWindup(true);
                    else if (adx < want - 0.6f && Physics2D.Raycast(_rb.position + new Vector2(-_facing * 0.7f, 0.3f), Vector2.down, 1.5f, Layers.GroundMask))
                    {
                        // too close for someone who is only waiting: give ground, still facing him
                        v.x = Mathf.MoveTowards(v.x, -_facing * sp * 0.55f, 20f * dt);
                        _anim.speed = 0.8f; _anim.Play("run", 0.14f);
                    }
                    else
                    {
                        v.x = Mathf.MoveTowards(v.x, 0f, 30f * dt);
                        _anim.speed = 1f; _anim.Play("idle", 0.2f);
                    }
                    break;
                }
                case S.Windup:
                    v.x = Mathf.MoveTowards(v.x, 0f, 40f * dt);
                    if (_t <= 0f)
                    {
                        _s = S.Strike; _t = kind.strikeDur; _hitDone = false; _struckPlayer = false; v.x = _facing * kind.lunge * (_pounce ? 2.1f : 1f);
                        _pounce = false;
                        _swing.Set(_rig.handR, kind.sword ? _bladeTip : null, (kind.sword ? 0.12f : kind.heavy ? 0.30f : 0.21f) * kind.scale);
                        _anim.Play(kind.attackClip, 0.02f, true);
                        Sword(true);
                        Sfx.Play(kind.sword ? "whoosh_sword_" + Random.Range(1, 4) : kind.heavy ? "whoosh_kick" : "whoosh_punch_1", 0.8f);
                    }
                    break;
                case S.Strike:
                    v.x = Mathf.MoveTowards(v.x, 0f, kind.lunge * 3.2f * dt);
                    if (!_hitDone && _t <= kind.strikeDur - kind.hitT)
                    {
                        _hitDone = true;
                        if (kind.heavy) { g.cam.AddTrauma(0.22f); Sfx.Play("boss_slam", 0.7f); }
                    }
                    if (_t <= 0f)
                    {
                        if (++_combo < kind.combo + (rage ? 1 : 0) && target && adx < kind.reach + 1.8f) { _facing = dx >= 0f ? 1 : -1; BeginWindup(false); }
                        else
                        {
                            _s = S.Recover; _t = kind.recover * (rage ? 0.7f : 1f) * Mathf.Lerp(1f, 0.6f, _tempo);
                            _armored = false;
                            _anim.Play("idle", 0.2f);
                            Sword(false);
                        }
                    }
                    break;
                case S.Recover:
                    v.x = Mathf.MoveTowards(v.x, 0f, 40f * dt);
                    if (_t <= 0f) _s = S.Chase;
                    break;
                case S.Hurt:
                    v.x = Mathf.MoveTowards(v.x, 0f, 14f * dt);
                    if (_t <= 0f)
                    {
                        _impaled = false;
                        if (_guardNext && target) BeginGuard(); else _s = S.Chase;
                        _guardNext = false;
                    }
                    break;
                case S.Evade:
                    // a hop back out of reach; he cannot be touched until he lands, and then he comes straight back in
                    if (_t <= 0f && OnGround())
                    {
                        if (target && adx < 4.2f && Mathf.Abs(dy) < 1.6f) { _facing = dx >= 0f ? 1 : -1; BeginCounter(); _pounce = true; }
                        else _s = S.Chase;
                    }
                    break;
                case S.Guard:
                    // guard up, eyes on the hero; after a breath he answers with a quick blow of his own
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * dt);
                    if (target) _facing = dx >= 0f ? 1 : -1;
                    _counterT -= dt;
                    if (_counterT <= 0f && target && adx < kind.reach + 1.3f && Mathf.Abs(dy) < 1.6f) BeginCounter();
                    else if (_t <= 0f) { _s = S.Chase; Sword(false); }
                    break;
                case S.Air:
                    _airT += dt;
                    if (_hurled) Bowl(v);
                    if (_airT > 0.10f && v.y <= 0.5f && OnGround()) { Land(); v = _rb.linearVelocity; }
                    break;
                case S.Down:
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * dt);
                    if (_t <= 0f)
                    {
                        _s = S.Rise; _t = 0.48f;
                        Lying(false);
                        _anim.speed = 1f; _anim.Play("getup", 0.05f, true);
                    }
                    break;
                case S.Rise:
                    v.x = Mathf.MoveTowards(v.x, 0f, 30f * dt);
                    if (_t <= 0f)
                    {
                        // back on his feet he is wary: often the guard comes up before anything else
                        _steady = 2.2f;         // and for a moment he cannot be put straight back on the floor
                        if (target && adx < 3.5f && _noGuard <= 0f && Random.value < _guardChance * 0.8f) BeginGuard(); else _s = S.Chase;
                    }
                    break;
            }
            if (_s != S.Dead) _rb.linearVelocity = v;
        }

        /// <summary>The enemy's fist, club or blade reaching the hero is what hurts him.</summary>
        void LateUpdate()
        {
            if (_s != S.Strike || _struckPlayer || dead) return;
            float elapsed = kind.strikeDur - _t;
            if (elapsed < kind.hitT * 0.5f) return;
            _swing.Step(1 << Layers.Player, (col, point) =>
            {
                if (_struckPlayer) return;
                _struckPlayer = true;
                GameRoot.I.combat.TakeHit(kind.damage * _dmg, _facing, kind.heavy ? 9f : 5.5f);
            });
        }

        void Update()
        {
            if (_s == S.Held) return;
            var target = Quaternion.Euler(0f, _facing > 0 ? 115f : -115f, 0f);
            _rig.model.localRotation = Quaternion.Slerp(_rig.model.localRotation, target, 1f - Mathf.Exp(-18f * Time.deltaTime));
        }

        // ------------------------------------------------------------------ guarding and answering
        void BeginGuard()
        {
            _s = S.Guard; _t = 1.15f; _guard = kind.sword ? 3 : 2; _chain = 0;
            _counterT = Mathf.Lerp(0.55f, 0.30f, _tempo);
            _anim.speed = 1f; _anim.Play("e_guard", 0.07f, true);
            if (_hold != null) _hold.striking = true;
        }

        /// <summary>Out of the guard into a short, fast blow. Light hits do not stop it: step away, or meet it with something heavy.</summary>
        void BeginCounter()
        {
            _armored = true;
            BeginWindup(true);
            _t *= 0.42f;
            Fx.Flash(Chest, 1.3f, new Color(1f, 0.25f, 0.2f, 0.8f));       // red: this one is coming whatever he is hit with, short of a heavy blow
        }

        // ------------------------------------------------------------------ being hit
        /// <summary>
        /// A blow. launch lifts him off the ground at that speed; spike drives him down if he is in the air.
        /// Light blows on a raised guard are stopped; a heavy blow (tier 2), a dive, or wearing the guard down breaks it.
        /// </summary>
        public void TakeHit(float dmg, int dir, float knock, int tier, float launch = 0f, bool spike = false)
        {
            if (!Hittable) return;
            bool big = kind.heavy || kind.boss, broke = false;
            if (_s == S.Guard && dir == -_facing)
            {
                bool heavy = tier >= 2 || spike;
                // a swordsman turns the first heavy blow aside if nothing has yet shaken his guard
                if (heavy && !spike && kind.style == 1 && _guard >= 3) { heavy = false; _counterT = 0f; }
                if (!heavy) _guard -= launch > 0f ? 2 : 1;
                if (!heavy && _guard >= 0)
                {
                    // stopped on the guard: a scratch, a step back, and his answer comes sooner
                    hp -= dmg * 0.12f;
                    _bar.Set(hp / maxHp);
                    if (hp <= 0f) { Die(dir, knock, tier, launch, spike); return; }
                    _rb.linearVelocity = new Vector2(dir * 1.8f, 0f);
                    _counterT = Mathf.Min(_counterT, 0.14f);
                    Fx.Block(Chest + new Vector3(-dir * 0.25f, 0.1f, 0f), dir);
                    Sfx.Play(kind.sword ? "sword_clash" : "block", 0.8f);
                    return;
                }
                // the guard is broken: he reels, wide open, and will not get it up again for a moment
                _noGuard = 2.4f; _chain = 0;
                Fx.Flash(Chest, 1.9f, new Color(1f, 0.92f, 0.55f, 0.9f));
                Sfx.Play("sword_clash", 0.9f);
                dmg *= 1.15f;
                broke = true;
            }
            hp -= dmg;
            _bar.Set(hp / maxHp);
            if (!engaged) { engaged = true; if (kind.boss) GameRoot.I.BossEngaged(this); }
            if (kind.boss && Hud.I != null) Hud.I.Boss(kind.title, Mathf.Max(0f, hp) / maxHp);
            if (hp <= 0f) { Die(dir, knock, tier, launch, spike); return; }
            Sfx.Play("enemy_grunt", 0.7f);
            if (kind.heavy && tier < 2) return;                 // big enemies shrug off light blows
            if (_armored && tier < 2) return;                   // so does anyone in the middle of his answer
            if (big && _steady > 0f) return;                    // and a boss cannot be staggered again straight away
            _anim.speed = 1f;
            Sword(false);
            _armored = false; _guardNext = false;
            _facing = -dir;
            if (big)
            {
                // too heavy to lift: he gives ground and that is all
                _rb.linearVelocity = new Vector2(dir * knock * 0.35f, 1.4f);
                _s = S.Hurt; _t = 0.30f + tier * 0.06f; _impaled = false;
                _steady = 1.5f;
                _anim.Play("hit", 0.02f, true);
                return;
            }
            bool up = _s == S.Air;
            if (_s == S.Down && launch <= 0f && tier < 2)
            {
                // struck while he lies there: it keeps him down a little longer
                _t = Mathf.Max(_t, 0.4f);
                _rb.linearVelocity = new Vector2(dir * 1.2f, 0f);
                return;
            }
            // Off his feet: by a launcher or a heavy blow, or anything at all once he is in the air or down. Not when his
            // guard has just been smashed (he reels instead), and not for a moment after he has got up.
            bool floors = launch > 0f || tier >= 2;
            if (up || _s == S.Down || (floors && !broke && (_steady <= 0f || spike)))
            {
                float vy = spike && up ? -16f : launch > 0f ? launch : up ? Mathf.Max(2.5f, 7f - _juggle * 1.6f) : 5.2f;
                float vx = dir * knock * (launch > 0f ? 0.3f : up ? 0.5f : 1f);
                if (up) _juggle++;
                Fly(new Vector2(vx, vy), launch > 0f);
                return;
            }
            // a stagger. Taken one after another they stop working: he gets his guard up
            if (Time.time - _lastHit > 1.4f) _chain = 0;
            _lastHit = Time.time; _chain++;
            // by the second or third blow in a row (sooner if he is quick) his guard comes up: nobody stands there being hit
            bool guard = _noGuard <= 0f && _guardChance > 0f && (_chain >= kind.poise || Random.value < _guardChance * 0.35f);
            if (guard && !broke && kind.style == 2 && TryEvade(dir)) return;      // the quick ones do not stand and block: they are gone
            if (guard && !broke)
            {
                // the blow lands, and with it his arms come up: the next one meets his guard
                _rb.linearVelocity = new Vector2(dir * 1.5f, 0f);
                _impaled = false;
                BeginGuard();
                _counterT += 0.15f;
                return;
            }
            // hit again and again with no way to guard, he gets out of the way instead
            if (!broke && _noGuard > 0f && _chain > kind.poise && TryEvade(dir)) return;
            _rb.linearVelocity = new Vector2(dir * Mathf.Min(knock, 4.5f), 1.6f);
            // each blow in a row holds him for less time than the one before
            float held = broke ? 0.80f : (0.34f + tier * 0.08f) * Mathf.Max(0.4f, 1f - 0.2f * (_chain - 1));
            _s = S.Hurt; _t = held; _impaled = false;
            _guardNext = false;
            _anim.Play("hit", 0.02f, true);
        }

        /// <summary>Off his feet. The body turns over (a launch) or simply falls back, timed to finish as it lands.</summary>
        void Fly(Vector2 v, bool flip)
        {
            bool already = _s == S.Air || _deadAir;
            if (!already) _juggle = 0;
            Lying(false);
            if (!dead) _s = S.Air;
            _airT = 0f; _impaled = false;
            _rb.gravityScale = 2.3f;
            _rb.linearVelocity = v;
            float g = Mathf.Abs(Physics2D.gravity.y) * 2.3f;
            float time = v.y > 0f ? 2f * v.y / g + 0.06f : 0.3f;
            if (already && (_anim.Current == "tumble" || _anim.Current == "knockdown"))
                _anim.speed = Mathf.Clamp((1.02f - _anim.Time01) / Mathf.Max(0.2f, time), 0.2f, 3.5f);      // keep turning, arrive on time
            else
            {
                _anim.speed = Mathf.Clamp(1f / Mathf.Max(0.25f, time), 0.8f, 3.5f);
                _anim.Play(flip && v.y > 6f ? "tumble" : "knockdown", 0.04f, true);
            }
        }

        void Land()
        {
            _rb.gravityScale = 5f; _anim.speed = 1f; _juggle = 0;
            Fx.Dust(transform.position + new Vector3(0f, 0.1f, -0.2f));
            Sfx.Play("land_soft", 0.7f);
            // knocked off his own ground: a long drop hurts badly, and onto spikes it is the end of him
            bool fell = _rb.position.y < _homeY - 1.9f, spiked = false;
            if (fell)
                foreach (var h in Hazard.All)
                    if (h is Spikes && h.Danger(out Rect area) && _rb.position.x > area.xMin - 0.4f && _rb.position.x < area.xMax + 0.4f && Mathf.Abs(area.center.y - _rb.position.y) < 1.2f) { spiked = true; break; }
            float hurt = _landDmg + (spiked ? 9999f : fell ? maxHp * 0.4f : 0f);
            _homeY = _rb.position.y;
            _landDmg = 0f; _hurled = false;
            if (hurt > 0f)
            {
                hp -= hurt; _bar.Set(hp / maxHp);
                if (hp <= 0f) { _s = S.Down; Die(-_facing, 0f, 0, 0f, false); return; }
            }
            _s = S.Down; _t = 0.75f;
            Lying(true);
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x * 0.3f, 0f);
            _anim.Play("down", 0.08f, true);
        }

        void Die(int dir, float knock, int tier, float launch, bool spike)
        {
            bool up = _s == S.Air, lying = _s == S.Down;
            dead = true;
            gameObject.layer = Layers.Trigger;            // still lands on the ground, no longer a target
            All.Remove(this);
            _bar.Hide();
            Sword(false);
            _anim.speed = 1f;
            if (lying)
            {
                // finished where he lay
                _anim.Play("down", 0.05f);
                Fx.Pool(transform.position);
            }
            else if (!kind.boss && !kind.heavy && (up || launch > 0f || tier >= 2))
            {
                // the last blow carries the body away
                _s = S.Dead; _deadAir = true;
                Fly(new Vector2(dir * Mathf.Max(3.5f, knock) * 0.9f, spike && up ? -14f : Mathf.Max(launch * 0.8f, 5.5f)), launch > 0f || up);
            }
            else
            {
                _rb.linearVelocity = new Vector2(dir * knock * 0.5f, 1.6f);
                _anim.Play("death", 0.03f, true);
                _poolT = 1.05f;
            }
            _s = S.Dead;
            Sfx.Play(kind.boss ? "boss_roar" : "enemy_death");
            GameRoot.I.EnemyDown(this);
            Destroy(gameObject, kind.boss ? 4.2f : 4.6f);
        }

        // ------------------------------------------------------------------ picked up and thrown
        /// <summary>Thrown by the hero, he knocks down whoever he flies into.</summary>
        void Bowl(Vector2 v)
        {
            foreach (var c in Physics2D.OverlapCircleAll(_rb.position + new Vector2(0f, 0.45f * kind.scale), 0.85f, Layers.EnemyMask))
            {
                var o = c.GetComponent<Enemy>();
                if (o == null || o == this || !o.Hittable || _others.Contains(o)) continue;
                _others.Add(o);
                int d = v.x >= 0f ? 1 : -1;
                o.TakeHit(_landDmgBase * 0.875f, d, 6f, 2);
                Fx.Impact(o.Chest, d, 1);
                _landDmg += 4f;
            }
        }

        public void Hold()
        {
            _s = S.Held; _impaled = false;
            _rb.bodyType = RigidbodyType2D.Kinematic; _rb.linearVelocity = Vector2.zero;
            Lying(false);
            Sword(false);
            _anim.speed = 1f; _anim.Play("hit", 0.03f, true);
            Sfx.Play("enemy_grunt", 0.8f);
        }

        /// <summary>Where the hero has him this frame; u runs from 0 (just grabbed) to 1 (held overhead).</summary>
        public void Carry(Vector2 pos, float u)
        {
            if (_s != S.Held) return;
            _rb.position = pos; transform.position = pos;
            if (u > 0.4f) _anim.Play("down", 0.10f);
        }

        public void Hurl(Vector2 v, float landDamage)
        {
            if (_s != S.Held) return;
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _hurled = true; _landDmg = _landDmgBase = landDamage; _others.Clear();
            _facing = v.x >= 0f ? -1 : 1;
            Fly(v, true);
        }

        /// <summary>Let go without being thrown (the hero was hit while holding him).</summary>
        public void Drop()
        {
            if (_s != S.Held) return;
            _rb.bodyType = RigidbodyType2D.Dynamic;
            Fly(new Vector2(0f, 1f), false);
        }

        // ------------------------------------------------------------------ run through by a thrown sword
        /// <summary>The sword has gone into him and stays there: he folds over it for a while. Big ones only grunt.</summary>
        public void Impale()
        {
            if (dead || kind.heavy || kind.boss || _s == S.Air || _s == S.Down || _s == S.Held) return;
            _s = S.Hurt; _t = Mathf.Lerp(2.4f, 1.5f, _tempo); _impaled = true; _guardNext = false; _armored = false;
            Sword(false);
            _anim.speed = 1f; _anim.Play("impaled", 0.08f, true);
        }

        /// <summary>A thrown sword goes through any guard, and through him.</summary>
        public void Pierce(float dmg, int dir)
        {
            if (!Hittable) return;
            if (_s == S.Guard) { _s = S.Chase; _noGuard = 2.2f; }
            _armored = false;
            TakeHit(dmg, dir, 3.5f, 1);
            if (!dead) Impale();
        }

        /// <summary>The sword is out again.</summary>
        public void Freed() { if (_impaled && _s == S.Hurt) _t = Mathf.Min(_t, 0.35f); _impaled = false; }
    }
}

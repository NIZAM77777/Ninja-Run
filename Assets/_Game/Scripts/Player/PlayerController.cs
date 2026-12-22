using System.Collections;
using UnityEngine;

namespace LittleNinja
{
    public enum MoveState { Normal, Dash, Slide, WallRun, LedgeHang, LedgeClimb, Climb }

    /// <summary>
    /// Hero movement on 2D physics: run, variable jump with coyote time and input buffer, double jump,
    /// dash, slide, wall slide / wall jump / wall run, ledge grab and one-way drop-through.
    /// Input is sampled in Update and applied in FixedUpdate. Jump numbers are derived from height and time-to-apex.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        [Header("Run")]
        [SerializeField] float runSpeed = 8.5f;
        [SerializeField] float accelTime = 0.07f, decelTime = 0.06f, airAccelTime = 0.14f, airDecelTime = 0.32f;
        [Header("Jump")]
        [SerializeField] float jumpHeight = 3.0f;
        [SerializeField] float timeToApex = 0.36f, fallGravityMult = 1.8f, maxFallSpeed = 26f;
        [SerializeField] float coyoteTime = 0.10f, jumpBufferTime = 0.12f, jumpCutMult = 0.45f;
        [SerializeField] float apexThreshold = 2.0f, apexGravityMult = 0.6f;
        [Header("Dash / slide")]
        [SerializeField] float dashSpeed = 23f;
        [SerializeField] float dashTime = 0.16f, dashCooldown = 0.45f;
        [SerializeField] float slideSpeed = 13f, slideEndSpeed = 5.5f, slideTime = 0.45f;
        [Header("Walls / ledges")]
        [SerializeField] float wallSlideSpeed = 3.2f;
        [SerializeField] float wallJumpX = 10f, wallRunSpeed = 9f, wallRunTime = 0.5f;
        [SerializeField] float hangHeight = 1.16f, climbTime = 0.30f;
        [SerializeField] float ladderSpeed = 3.6f;

        public Rigidbody2D rb { get; private set; }
        public CapsuleCollider2D col { get; private set; }
        public StickRig rig { get; private set; }
        public PoseAnimator anim { get; private set; }

        public int facing = 1;
        public bool grounded { get; private set; }
        public bool onWall { get; private set; }
        public MoveState state { get; private set; }
        public bool doubleJumpUnlocked = true;
        public bool controlEnabled = true;
        public bool animLocked;                 // story scenes pose the hero directly
        public bool moveLock;                   // attacks and hit reactions take over horizontal movement
        public float lockVx;
        public bool diving;                     // a plunging attack: straight down, fast, until he lands
        public float spin;                      // extra turn of the whole body in degrees (the whirling cut)

        public void GrantInvuln(float seconds) { _invulnUntil = Mathf.Max(_invulnUntil, Time.time + seconds); }
        public void Knock(Vector2 velocity) { rb.linearVelocity = velocity; grounded = false; _carry = Vector2.zero; if (state == MoveState.Climb) { state = MoveState.Normal; _climbCd = 0.4f; } }
        public Vector2 Velocity { get { return rb.linearVelocity - _carry; } }      // his own movement, not counting a platform carrying him
        public float RunSpeed { get { return runSpeed; } }

        /// <summary>Leave the ground (or stay off it) with at least this much upward speed: leaping after a launched enemy, staying up while blows land.</summary>
        public void AirBoost(float vy)
        {
            var v = rb.linearVelocity;
            if (v.y < vy) v.y = vy;
            rb.linearVelocity = v;
            grounded = false; _coyote = 0f; _jumping = false;
        }
        public bool Invulnerable { get { return Time.time < _invulnUntil; } }

        public System.Action<string> onFx;     // "jump", "doublejump", "walljump", "land", "landhard", "dash", "slide", "step", "ledge"

        const float StandHeight = 1.2f, SlideHeight = 0.6f, Width = 0.5f;

        float _gUp, _gDown, _jumpSpeed;
        float _coyote, _jumpBuf, _dashBuf, _dashCd, _controlLock, _ledgeCd, _slideCd, _invulnUntil;
        bool _jumpHeld, _jumping, _airDashReady, _wallRunReady;
        int _airJumps, _dashDir, _wallRunDir;
        float _dashT, _slideT, _wallRunT, _climbT, _landT, _lastAirVy;
        Vector2 _move, _climbFrom, _ledgeTop;
        Collider2D _groundCol, _carryCol;
        MovingPlatform _platform;
        Vector2 _carry, _groundNormal = Vector2.up;
        Climbable _climb;
        float _climbCd, _probeVx;
        bool _climbMoving;
        float _squash, _squashVel, _takeoffT;

        public static PlayerController Spawn(Vector2 pos)
        {
            var go = new GameObject("Player");
            go.layer = Layers.Player;
            go.transform.position = pos;
            var pc = go.AddComponent<PlayerController>();
            pc.Init();
            return pc;
        }

        void Init()
        {
            rb = gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            col = gameObject.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Vertical;
            col.sharedMaterial = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
            SetColliderHeight(StandHeight);

            rig = StickRig.Create(transform, Skins.Hero(GameRoot.Level));
            anim = rig.gameObject.AddComponent<PoseAnimator>();
            anim.rig = rig;
            anim.clips = PoseLibrary.Hero;
            anim.onEvent = e => { if (e == "step" && grounded) Fx("step"); };
            anim.Play("idle");

            _gUp = 2f * jumpHeight / (timeToApex * timeToApex);
            _gDown = _gUp * fallGravityMult;
            _jumpSpeed = 2f * jumpHeight / timeToApex;
            rig.model.localRotation = Quaternion.Euler(0f, 115f, 0f);
        }

        void Fx(string name) { if (onFx != null) onFx(name); }

        void SetColliderHeight(float h)
        {
            col.size = new Vector2(Width, h);
            col.offset = new Vector2(0f, h * 0.5f);
        }

        // ------------------------------------------------------------------ input (Update)
        void Update()
        {
            var f = controlEnabled && GameInput.I != null ? GameInput.I.Frame : default(InputFrame);
            _move = f.move;
            _jumpHeld = f.jumpHeld;
            if (f.jumpDown) _jumpBuf = jumpBufferTime;
            if (f.dashDown) _dashBuf = 0.12f;
            if (GameInput.I != null) GameInput.I.climbNear = controlEnabled && (state == MoveState.Climb || Climbable.Near(rb.position));
            UpdateVisuals(Time.deltaTime);
        }

        // ------------------------------------------------------------------ physics (FixedUpdate)
        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Vector2 v = rb.linearVelocity - _carry;
            bool wasGrounded = grounded;
            bool hanging = state == MoveState.LedgeHang || state == MoveState.LedgeClimb || state == MoveState.Climb;
            _probeVx = v.x;
            grounded = !hanging && ProbeGround(v.y, out _groundCol);

            if (grounded)
            {
                _coyote = coyoteTime;
                _airJumps = doubleJumpUnlocked ? 1 : 0;
                _airDashReady = true;
                _wallRunReady = true;
                if (!wasGrounded)
                {
                    bool hard = _lastAirVy < -17f;
                    _landT = hard ? 0.16f : 0.07f;
                    _squash = hard ? -0.30f : -0.16f;
                    Fx(hard ? "landhard" : "land");
                }
            }
            else
            {
                _coyote -= dt;
                _lastAirVy = v.y;
            }

            _jumpBuf -= dt; _dashBuf -= dt; _dashCd -= dt; _controlLock -= dt; _ledgeCd -= dt; _slideCd -= dt; _landT -= dt; _climbCd -= dt;
            float ix = _controlLock > 0f || moveLock ? 0f : (Mathf.Abs(_move.x) > 0.25f ? Mathf.Sign(_move.x) : 0f);
            if (moveLock) { _jumpBuf = 0f; _dashBuf = 0f; }

            switch (state)
            {
                case MoveState.Normal: v = TickNormal(v, ix, dt); break;
                case MoveState.Dash: v = TickDash(v, dt); break;
                case MoveState.Slide: v = TickSlide(v, dt); break;
                case MoveState.WallRun: v = TickWallRun(v, dt); break;
                case MoveState.LedgeHang: v = TickLedgeHang(ix); break;
                case MoveState.LedgeClimb: v = TickLedgeClimb(dt); break;
                case MoveState.Climb: v = TickClimb(dt); break;
            }
            if (moveLock && state == MoveState.Normal) v.x = Mathf.MoveTowards(v.x, lockVx, 160f * dt);
            // standing on a moving platform: go where it goes
            _carry = Vector2.zero;
            if (grounded && _groundCol != null && state != MoveState.Climb)
            {
                if (_groundCol != _carryCol) { _carryCol = _groundCol; _platform = _groundCol.GetComponentInParent<MovingPlatform>(); }
                if (_platform != null) _carry = _platform.Velocity;
            }
            rb.linearVelocity = v + _carry;
        }

        Vector2 TickNormal(Vector2 v, float ix, float dt)
        {
            if (ix != 0f) facing = (int)ix;

            // a ladder or a rope within reach: Up takes hold of it
            if (_climbCd <= 0f && _move.y > 0.5f && !moveLock)
            {
                var c = Climbable.At(rb.position);
                if (c != null && rb.position.y < c.Top - 0.4f)
                {
                    state = MoveState.Climb; _climb = c; grounded = false; _jumping = false;
                    Fx("ledge");
                    return Vector2.zero;
                }
            }

            // standing over a ladder that runs down a cliff: Down takes hold of it
            if (_climbCd <= 0f && grounded && _move.y < -0.5f && !moveLock && Mathf.Abs(v.x) < runSpeed * 0.6f)
            {
                var c = Climbable.Below(rb.position);
                if (c != null)
                {
                    rb.position = new Vector2(c.transform.position.x, c.Top - 0.45f);
                    state = MoveState.Climb; _climb = c; grounded = false; _jumping = false; facing = c.exit;
                    Fx("ledge");
                    return Vector2.zero;
                }
            }

            if (_dashBuf > 0f && _dashCd <= 0f && (grounded || _airDashReady))
            {
                state = MoveState.Dash;
                _dashT = dashTime; _dashDir = ix != 0f ? (int)ix : facing; facing = _dashDir;
                _dashBuf = 0f; _dashCd = dashCooldown;
                if (!grounded) _airDashReady = false;
                _invulnUntil = Time.time + 0.14f;
                Fx("dash");
                return new Vector2(_dashDir * dashSpeed, 0f);
            }
            if (grounded && _move.y < -0.5f && Mathf.Abs(v.x) > runSpeed * 0.6f && _slideCd <= 0f)
            {
                state = MoveState.Slide;
                _slideT = slideTime; _slideCd = 0.7f;
                SetColliderHeight(SlideHeight);
                Fx("slide");
                return new Vector2(facing * slideSpeed, -1f);
            }

            // horizontal: reach top speed fast, stop fast, floatier in the air
            float rate = grounded ? runSpeed / (ix != 0f ? accelTime : decelTime) : runSpeed / (ix != 0f ? airAccelTime : airDecelTime);
            v.x = Mathf.MoveTowards(v.x, ix * runSpeed, rate * dt);

            int wallDir = 0;
            if (!grounded) wallDir = ProbeWall(1) ? 1 : (ProbeWall(-1) ? -1 : 0);
            onWall = wallDir != 0 && ix == wallDir;

            // vertical: lighter gravity on the way up, heavier coming down, a little hang at the apex
            if (grounded)
            {
                if (v.y <= 0f)
                {
                    v.y = -1f;
                    if (Mathf.Abs(_groundNormal.x) > 0.03f)
                    {
                        // on a slope: stand still without creeping downhill, and keep the feet down when running down it
                        if (ix == 0f && Mathf.Abs(v.x) < 0.3f && !moveLock) { v.x = 0f; v.y = 0f; }
                        else if (v.x * _groundNormal.x > 0f) v.y = -1f - Mathf.Abs(v.x * _groundNormal.x / _groundNormal.y);
                    }
                }
            }
            else
            {
                float g = v.y > 0f ? _gUp : _gDown;
                if (_jumpHeld && Mathf.Abs(v.y) < apexThreshold) g *= apexGravityMult;
                v.y -= g * dt;
                if (onWall && v.y < -wallSlideSpeed) v.y = -wallSlideSpeed;
                if (diving && v.y > -23f) v.y = -23f;
                if (v.y < -maxFallSpeed) v.y = -maxFallSpeed;
            }
            if (_jumping && !_jumpHeld && v.y > 0f) { v.y *= jumpCutMult; _jumping = false; }
            if (v.y <= 0f) _jumping = false;

            if (_jumpBuf > 0f)
            {
                if (grounded && _move.y < -0.5f && _groundCol != null && _groundCol.gameObject.layer == Layers.OneWay)
                {
                    StartCoroutine(DropThrough(_groundCol));
                    _jumpBuf = 0f; grounded = false; _coyote = 0f;
                    v.y = -3f;
                }
                else if (_coyote > 0f)
                {
                    v.y = _jumpSpeed; Jumped("jump", 0.20f);
                }
                else if (wallDir != 0)
                {
                    v = new Vector2(-wallDir * wallJumpX, _jumpSpeed * 0.95f);
                    facing = -wallDir; _controlLock = 0.15f;
                    Jumped("walljump", 0.20f);
                }
                else if (_airJumps > 0)
                {
                    _airJumps--;
                    v.y = _jumpSpeed * 0.92f; Jumped("doublejump", 0.24f);
                }
            }

            if (!grounded && wallDir != 0 && _move.y > 0.5f && _wallRunReady && v.y > -8f && state == MoveState.Normal)
            {
                state = MoveState.WallRun;
                _wallRunT = wallRunTime; _wallRunDir = wallDir; _wallRunReady = false; facing = wallDir;
                return new Vector2(0f, wallRunSpeed);
            }
            if (!grounded && v.y < 0f && _ledgeCd <= 0f && ix != 0f && TryLedge((int)ix, out var hangPos))
            {
                state = MoveState.LedgeHang;
                facing = (int)ix;
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.position = hangPos;
                transform.position = hangPos;
                Fx("ledge");
                return Vector2.zero;
            }
            return v;
        }

        void Jumped(string fx, float squash)
        {
            _jumpBuf = 0f; _coyote = 0f; _jumping = true; grounded = false;
            _squash = squash;
            _takeoffT = 0.13f;
            Fx(fx);
        }

        Vector2 TickDash(Vector2 v, float dt)
        {
            _dashT -= dt;
            float k = Mathf.Clamp01(_dashT / dashTime);
            v = new Vector2(_dashDir * Mathf.Lerp(runSpeed, dashSpeed, Mathf.Clamp01(k * 2.5f)), 0f);
            if (_dashT <= 0f || ProbeWall(_dashDir))
            {
                state = MoveState.Normal;
                v.x = _dashDir * runSpeed * 0.9f;
            }
            return v;
        }

        Vector2 TickSlide(Vector2 v, float dt)
        {
            _slideT -= dt;
            float k = Mathf.Clamp01(_slideT / slideTime);
            v.x = facing * Mathf.Lerp(slideEndSpeed, slideSpeed, k);
            v.y = grounded ? -1f : v.y - _gDown * dt;
            bool blocked = Physics2D.OverlapBox(rb.position + new Vector2(0f, 0.92f), new Vector2(Width * 0.8f, 0.5f), 0f, Layers.GroundMask) != null;
            if (_jumpBuf > 0f && grounded && !blocked)
            {
                EndSlide();
                v.y = _jumpSpeed; Jumped("jump", 0.20f);
                return v;
            }
            if (_slideT <= 0f || !grounded || ProbeWall(facing))
            {
                if (!blocked) EndSlide();
                else _slideT = 0.05f;     // stay low until there is headroom
            }
            return v;
        }

        void EndSlide()
        {
            SetColliderHeight(StandHeight);
            state = MoveState.Normal;
        }

        Vector2 TickWallRun(Vector2 v, float dt)
        {
            _wallRunT -= dt;
            if (_jumpBuf > 0f)
            {
                state = MoveState.Normal;
                facing = -_wallRunDir; _controlLock = 0.15f;
                Jumped("walljump", 0.20f);
                return new Vector2(-_wallRunDir * wallJumpX, _jumpSpeed * 0.95f);
            }
            if (!ProbeWall(_wallRunDir))
            {
                state = MoveState.Normal;                 // ran past the top: hop onto it
                _jumping = false;
                return new Vector2(_wallRunDir * 4.5f, 7f);
            }
            if (_wallRunT <= 0f || _move.y < 0.3f)
            {
                state = MoveState.Normal;
                return new Vector2(0f, Mathf.Min(v.y, 2f));
            }
            return new Vector2(0f, wallRunSpeed * Mathf.Lerp(0.55f, 1f, _wallRunT / wallRunTime));
        }

        Vector2 TickLedgeHang(float ix)
        {
            if (_jumpBuf > 0f || _move.y > 0.5f)
            {
                _jumpBuf = 0f;
                state = MoveState.LedgeClimb;
                _climbT = 0f; _climbFrom = rb.position;
                col.enabled = false;
            }
            else if (_move.y < -0.5f || ix == -facing)
            {
                rb.bodyType = RigidbodyType2D.Dynamic;
                state = MoveState.Normal;
                _ledgeCd = 0.35f;
            }
            return Vector2.zero;
        }

        Vector2 TickLedgeClimb(float dt)
        {
            _climbT += dt;
            float k = Mathf.Clamp01(_climbT / climbTime);
            float ky = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 1.7f));
            float kx = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - 0.4f) / 0.6f));
            rb.MovePosition(new Vector2(Mathf.Lerp(_climbFrom.x, _ledgeTop.x, kx), Mathf.Lerp(_climbFrom.y, _ledgeTop.y, ky)));
            if (k >= 1f)
            {
                col.enabled = true;
                rb.bodyType = RigidbodyType2D.Dynamic;
                state = MoveState.Normal;
                _ledgeCd = 0.2f;
            }
            return Vector2.zero;
        }

        /// <summary>On a ladder or rope: Up and Down climb, Jump lets go (with a direction held it is a leap), the top of a ladder is a step onto the deck.</summary>
        Vector2 TickClimb(float dt)
        {
            var c = _climb;
            if (c == null) { state = MoveState.Normal; return Vector2.zero; }
            Vector2 p = rb.position;
            float iy = Mathf.Abs(_move.y) > 0.3f ? Mathf.Sign(_move.y) : 0f;
            float ixr = Mathf.Abs(_move.x) > 0.25f ? Mathf.Sign(_move.x) : 0f;
            if (ixr != 0f) facing = (int)ixr;
            _airJumps = doubleJumpUnlocked ? 1 : 0; _airDashReady = true;
            if (_jumpBuf > 0f)
            {
                _jumpBuf = 0f; state = MoveState.Normal; _climbCd = 0.35f;
                if (_move.y < -0.5f) return new Vector2(0f, -2f);                       // Down + Jump: just let go
                Jumped("jump", 0.20f);
                return new Vector2(ixr * runSpeed * 0.85f, _jumpSpeed * 0.85f);
            }
            if (iy > 0f && p.y >= c.Top - 0.05f)
            {
                if (!c.hopAtTop) iy = 0f;
                else if (c.exit != 0 && c.ledge > 0f)
                {
                    // a ladder against a cliff: he pulls himself over the edge onto the ground above
                    facing = c.exit; _climbCd = 0.35f; _jumping = false;
                    state = MoveState.LedgeClimb; _climbT = 0f; _climbFrom = p;
                    _ledgeTop = new Vector2(c.transform.position.x + c.exit * 0.95f, c.transform.position.y + c.ledge + 0.01f);
                    col.enabled = false; rb.bodyType = RigidbodyType2D.Kinematic;
                    return Vector2.zero;
                }
                else { state = MoveState.Normal; _climbCd = 0.35f; _jumping = false; return new Vector2(facing * 1.5f, _jumpSpeed * 0.52f); }
            }
            if (iy < 0f && (p.y <= c.Bottom + 0.02f || ProbeGround(-1f, out _groundCol))) { state = MoveState.Normal; _climbCd = 0.25f; return Vector2.zero; }
            _climbMoving = iy != 0f;
            return new Vector2(Mathf.Clamp((c.XAt(p.y) - p.x) * 14f, -6f, 6f), iy * ladderSpeed);
        }

        IEnumerator DropThrough(Collider2D platform)
        {
            Physics2D.IgnoreCollision(col, platform, true);
            yield return new WaitForSeconds(0.35f);
            if (platform != null && col != null) Physics2D.IgnoreCollision(col, platform, false);
        }

        // ------------------------------------------------------------------ probes
        bool ProbeGround(float vy, out Collider2D ground)
        {
            ground = null;
            if (vy > 0.05f && (_jumping || Mathf.Abs(_groundNormal.x) < 0.03f)) return false;
            Vector2 origin = rb.position + new Vector2(0f, 0.30f);
            var hit = Physics2D.BoxCast(origin, new Vector2(Width * 0.86f, 0.10f), 0f, Vector2.down, 0.32f, Layers.SolidMask);
            // distance > 0.05 rejects one-way platforms we are still inside of
            if (hit.collider == null || hit.normal.y < 0.6f || hit.distance < 0.05f) { _groundNormal = Vector2.up; return false; }
            // rising: only still "on the ground" when that is simply running up a slope
            if (vy > 0.05f && (Mathf.Abs(hit.normal.x) < 0.03f || vy > Mathf.Abs(_probeVx * hit.normal.x / hit.normal.y) + 0.8f)) { _groundNormal = hit.normal; return false; }
            ground = hit.collider; _groundNormal = hit.normal;
            return true;
        }

        bool ProbeWall(int dir)
        {
            Vector2 centre = rb.position + col.offset;
            var hit = Physics2D.BoxCast(centre, new Vector2(0.10f, col.size.y * 0.5f), 0f, new Vector2(dir, 0f), Width * 0.5f + 0.03f, Layers.GroundMask);
            return hit.collider != null && Mathf.Abs(hit.normal.x) > 0.7f;
        }

        bool TryLedge(int dir, out Vector2 hangPos)
        {
            hangPos = default(Vector2);
            Vector2 p = rb.position;
            float half = Width * 0.5f, chestY = 0.95f, headY = 1.32f, reach = half + 0.14f;
            Vector2 d = new Vector2(dir, 0f);
            var chest = Physics2D.Raycast(p + new Vector2(0f, chestY), d, reach, Layers.GroundMask);
            if (chest.collider == null) return false;
            if (Physics2D.Raycast(p + new Vector2(0f, headY), d, reach + 0.12f, Layers.GroundMask).collider != null) return false;
            var top = Physics2D.Raycast(new Vector2(chest.point.x + dir * 0.10f, p.y + headY + 0.05f), Vector2.down, headY - chestY + 0.15f, Layers.GroundMask);
            if (top.collider == null || top.normal.y < 0.7f) return false;
            var standAt = new Vector2(chest.point.x + dir * 0.38f, top.point.y);
            if (Physics2D.OverlapBox(standAt + new Vector2(0f, 0.68f), new Vector2(0.42f, 1.1f), 0f, Layers.GroundMask) != null) return false;
            _ledgeTop = standAt;
            hangPos = new Vector2(chest.point.x - dir * (half + 0.02f), top.point.y - hangHeight);
            return true;
        }

        public void Teleport(Vector2 pos)
        {
            if (state == MoveState.Slide) SetColliderHeight(StandHeight);
            col.enabled = true;
            rb.bodyType = RigidbodyType2D.Dynamic;
            state = MoveState.Normal;
            rb.position = pos; transform.position = pos;
            rb.linearVelocity = Vector2.zero; _carry = Vector2.zero;
        }

        // ------------------------------------------------------------------ visuals
        void UpdateVisuals(float dt)
        {
            Vector2 v = rb.linearVelocity - _carry;
            string clip; float fade = 0.07f; float speed = 1f; float pitchYaw = 115f;
            _takeoffT -= dt;
            switch (state)
            {
                case MoveState.Dash: clip = "dash"; fade = 0.04f; break;
                case MoveState.Slide: clip = "slide"; fade = 0.05f; break;
                case MoveState.WallRun: clip = "wallrun"; pitchYaw = 92f; break;
                case MoveState.LedgeHang: clip = "ledge"; pitchYaw = 92f; break;
                case MoveState.LedgeClimb: clip = "climb"; pitchYaw = 92f; break;
                case MoveState.Climb: clip = "ladder"; pitchYaw = 14f; fade = 0.10f; speed = _climbMoving ? 1f : 0.02f; break;
                default:
                    if (grounded)
                    {
                        if (_landT > 0f) { clip = "land"; fade = 0.07f; }
                        else if (Mathf.Abs(v.x) > 0.8f) { clip = "run"; fade = 0.11f; speed = Mathf.Clamp(Mathf.Abs(v.x) / runSpeed, 0.55f, 1.3f); }
                        else { clip = "idle"; fade = 0.16f; }
                    }
                    else if (onWall && v.y <= 0.5f) { clip = "wallslide"; pitchYaw = 92f; }
                    else if (v.y > 1.5f) { bool push = _takeoffT > 0f; clip = push ? "takeoff" : "jump"; fade = push ? 0.03f : 0.15f; }
                    else { clip = "fall"; fade = anim.Current == "jump" ? 0.22f : 0.10f; }      // roll over the top of the jump, don't flip
                    break;
            }
            if (!animLocked)
            {
                anim.speed = speed;
                anim.Play(clip, fade);
            }

            // facing: three-quarter view normally, near profile against walls
            var target = Quaternion.Euler(0f, facing > 0 ? pitchYaw : -pitchYaw, 0f);
            if (Mathf.Abs(spin) > 0.5f) rig.model.localRotation = Quaternion.Euler(0f, (facing > 0 ? pitchYaw : -pitchYaw) - spin * facing, 0f);
            else rig.model.localRotation = Quaternion.Slerp(rig.model.localRotation, target, 1f - Mathf.Exp(-19f * dt));

            // squash and stretch: quick spring back to rest
            _squashVel += (-_squash * 260f - _squashVel * 20f) * dt;
            _squash += _squashVel * dt;
            float s = Mathf.Clamp(_squash, -0.4f, 0.4f);
            rig.model.localScale = new Vector3(1f - s * 0.55f, 1f + s, 1f - s * 0.55f) * rig.spec.scale;
        }
    }
}

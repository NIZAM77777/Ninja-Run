using System;
using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>
    /// Plays PoseClips on a StickRig. Replaces the Unity Animator for the stick characters.
    /// Three things keep the motion fluid:
    ///  1. clip changes carry on from the pose the body is already in (the difference melts away, nothing freezes or pops);
    ///  2. the body reacts to how it is moving: it leans into a sprint, rocks back when it stops, and breathes while it holds a pose;
    ///  3. every joint follows its target on a small spring, heavier parts tight, head and forearms looser, so limbs overlap
    ///     and settle instead of stopping dead. Strikes tighten the springs so they still snap.
    /// </summary>
    public class PoseAnimator : MonoBehaviour
    {
        public StickRig rig;
        public Dictionary<string, PoseClip> clips;
        public float speed = 1f;
        public bool manual;                 // when true, something else calls Tick (pose sheets, cutscenes)
        public float smooth = 30f;          // 0 = exact poses, no springs (kept for tools that need the raw pose)
        public float follow = 1f;           // strength of lean and follow-through, 0..1
        public Action<string> onEvent;

        const int N = (int)J.Count;
        //                                        Hips  Spine Head  ArmUL ArmLL ArmUR ArmLR LegUL LegLL FootL LegUR LegLR FootR
        static readonly float[] Stiff = { 46f, 30f, 24f, 34f, 27f, 34f, 27f, 52f, 52f, 46f, 52f, 52f, 46f };   // rad/s
        static readonly float[] Damp = { 1.0f, 0.80f, 0.62f, 0.72f, 0.60f, 0.72f, 0.60f, 1.0f, 0.95f, 0.9f, 1.0f, 0.95f, 0.9f };

        PoseClip _cur;
        float _t, _fadeT, _fadeDur;
        readonly Pose _sampled = new Pose(), _start = new Pose(), _blend = new Pose(), _target = new Pose(), _shown = new Pose();
        readonly Quaternion[] _off = new Quaternion[N];
        readonly Vector3[] _spin = new Vector3[N];
        Vector3 _offHips, _hipsVel, _lastRoot;
        float _offPitch, _pitchVel, _vFwd, _vSlow, _lean, _leanVel, _clock, _seed, _snap = 1f, _snapTarget = 1f, _looseFade = 1f;
        bool _hasShown, _hasRoot;

        public string Current { get { return _cur != null ? _cur.name : ""; } }
        public float Time01 { get { return _cur != null && _cur.length > 0f ? Mathf.Clamp01(_t / _cur.length) : 1f; } }
        public bool Finished { get; private set; }

        void Awake() { _seed = UnityEngine.Random.value * 50f; for (int i = 0; i < N; i++) _off[i] = Quaternion.identity; }

        public void Play(string clip, float fade = 0.07f, bool restart = false)
        {
            if (clips == null || !clips.TryGetValue(clip, out var c)) return;
            if (_cur == c && !restart) return;
            bool first = _cur == null;
            _cur = c; _t = 0f; Finished = false;
            c.Sample(0f, _start);
            float turns = Mathf.Round((_blend.pitch - _start.pitch) / 360f) * 360f;      // after a flip or a tumble: the same pose, without unwinding
            if (turns != 0f) { _blend.pitch -= turns; _shown.pitch -= turns; _target.pitch -= turns; }
            if (first || fade <= 0f)
            {
                for (int i = 0; i < N; i++) _off[i] = Quaternion.identity;
                _offHips = Vector3.zero; _offPitch = 0f; _fadeDur = 0f;
            }
            else
            {
                // remember how far the current pose is from where the new clip starts; that gap fades out while the new clip plays
                for (int i = 0; i < N; i++) _off[i] = _blend.r[i] * Quaternion.Inverse(_start.r[i]);
                _offHips = _blend.hips - _start.hips; _offPitch = _blend.pitch - _start.pitch;
                _fadeDur = fade;
            }
            _fadeT = 0f;
            _snapTarget = c.snappy ? 1.4f : 1f;
            _looseFade = c.snappy ? 1f : 2.5f;      // outside strikes, arms and head take longer to arrive than legs and hips
        }

        void LateUpdate()
        {
            if (!manual) Tick(Time.deltaTime);
        }

        public void Tick(float dt)
        {
            if (_cur == null || rig == null) return;
            float prev = _t;
            _t += dt * speed;
            if (_cur.loop && _cur.length > 0f)
            {
                if (_t >= _cur.length)
                {
                    Fire(prev, _cur.length + 0.0001f);
                    _t %= _cur.length;
                    Fire(-0.0001f, _t);
                }
                else Fire(prev, _t);
            }
            else
            {
                Fire(prev, _t);
                if (_t >= _cur.length) { _t = _cur.length; Finished = true; }
            }

            _cur.Sample(_t, _sampled);
            if (_fadeT < _fadeDur * _looseFade)
            {
                _fadeT += dt;
                float k = Remaining(_fadeT / _fadeDur), loose = Remaining(_fadeT / (_fadeDur * _looseFade));
                for (int i = 0; i < N; i++)
                {
                    bool arm = i >= (int)J.Head && i <= (int)J.ArmLR;
                    _blend.r[i] = Quaternion.SlerpUnclamped(Quaternion.identity, _off[i], arm ? loose : k) * _sampled.r[i];
                }
                _blend.hips = _sampled.hips + _offHips * k;
                _blend.pitch = _sampled.pitch + _offPitch * k;
            }
            else _blend.CopyFrom(_sampled);

            _target.CopyFrom(_blend);
            if (smooth <= 0f || dt > 0.12f || !_hasShown)
            {
                // exact pose: tools, the first frame, or after a long hitch
                _shown.CopyFrom(_target);
                for (int i = 0; i < N; i++) _spin[i] = Vector3.zero;
                _hipsVel = Vector3.zero; _pitchVel = 0f; _hasShown = true;
                _hasRoot = false;
            }
            else
            {
                BodyMotion(dt);
                Springs(dt);
            }
            rig.Apply(_shown);
        }

        /// <summary>How much of the old pose is left, 1 to 0, easing out with no jolt at either end.</summary>
        static float Remaining(float u)
        {
            float k = 1f - Mathf.Clamp01(u);
            return k * k * k * (k * (6f * k - 15f) + 10f);
        }

        /// <summary>Lean with the body's own acceleration, breathe, and never hold perfectly still.</summary>
        void BodyMotion(float dt)
        {
            Transform root = rig.transform.parent != null ? rig.transform.parent : rig.transform;
            Vector3 rp = root.position;
            if (_hasRoot && dt > 1e-5f)
            {
                float dx = rp.x - _lastRoot.x;
                float vx = Mathf.Abs(dx) > 2.5f ? 0f : Mathf.Clamp(dx / dt, -30f, 30f);     // ignore teleports
                float yaw = rig.model != null ? rig.model.localEulerAngles.y : 90f;
                float vf = vx * (yaw > 0f && yaw < 180f ? 1f : -1f);
                _vFwd = Mathf.Lerp(_vFwd, vf, 1f - Mathf.Exp(-40f * dt));
                _vSlow = Mathf.Lerp(_vSlow, _vFwd, 1f - Mathf.Exp(-5.5f * dt));
            }
            _lastRoot = rp; _hasRoot = true;

            float want = Mathf.Clamp((_vFwd - _vSlow) * 1.5f, -11f, 11f) * follow;
            const float w = 16f;
            _leanVel += ((want - _lean) * w * w - _leanVel * 2f * 0.7f * w) * dt;
            _lean += _leanVel * dt;

            _clock += dt;
            float breath = Mathf.Sin(_clock * 1.9f + _seed) * follow;
            float swayA = (Mathf.PerlinNoise(_clock * 0.55f, _seed) - 0.5f) * follow;
            float swayB = (Mathf.PerlinNoise(_seed, _clock * 0.7f) - 0.5f) * follow;
            _target.pitch += _lean;
            _target.r[(int)J.Spine] = _target.r[(int)J.Spine] * Quaternion.Euler(breath * 0.9f + _lean * 0.22f, swayA * 2.4f, 0f);
            _target.r[(int)J.Head] = _target.r[(int)J.Head] * Quaternion.Euler(-breath * 0.5f - _lean * 0.30f + swayB * 2.2f, swayA * -2.0f, 0f);
            var drag = Quaternion.Euler(_lean * 1.15f - breath * 0.6f, 0f, 0f);    // arms trail behind a surge
            _target.r[(int)J.ArmUL] = _target.r[(int)J.ArmUL] * drag;
            _target.r[(int)J.ArmUR] = _target.r[(int)J.ArmUR] * drag;
            _target.hips.y += breath * 0.0035f;
        }

        /// <summary>Each joint chases its target on a damped spring, in small steps so it stays stable at any frame rate.</summary>
        void Springs(float dt)
        {
            _snap = Mathf.Lerp(_snap, _snapTarget, 1f - Mathf.Exp(-28f * dt));
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt * 120f), 1, 8);
            float h = dt / steps;
            for (int s = 0; s < steps; s++)
            {
                for (int i = 0; i < N; i++)
                {
                    Quaternion q = _shown.r[i];
                    Quaternion d = _target.r[i] * Quaternion.Inverse(q);
                    if (d.w < 0f) d = new Quaternion(-d.x, -d.y, -d.z, -d.w);
                    var v = new Vector3(d.x, d.y, d.z);
                    float m = v.magnitude;
                    Vector3 err = m > 1e-6f ? v * (2f * Mathf.Atan2(m, d.w) / m) : Vector3.zero;     // remaining turn, radians
                    float om = Stiff[i] * _snap, k = om * om, c = 2f * Damp[i] * om;
                    Vector3 sp = _spin[i] + (err * k - _spin[i] * c) * h;
                    _spin[i] = sp;
                    float rate = sp.magnitude;
                    if (rate > 1e-6f) q = Quaternion.AngleAxis(rate * h * Mathf.Rad2Deg, sp / rate) * q;
                    _shown.r[i] = q;
                }
                float ph = 40f * _snap, pp = 30f * _snap;
                _hipsVel += ((_target.hips - _shown.hips) * ph * ph - _hipsVel * 2f * 0.9f * ph) * h;
                _shown.hips += _hipsVel * h;
                _pitchVel += ((_target.pitch - _shown.pitch) * pp * pp - _pitchVel * 2f * 0.8f * pp) * h;
                _shown.pitch += _pitchVel * h;
            }
        }

        void Fire(float from, float to)
        {
            if (onEvent == null) return;
            for (int i = 0; i < _cur.events.Count; i++)
            {
                float et = _cur.events[i].t;
                if (et > from && et <= to) onEvent(_cur.events[i].name);
            }
        }
    }
}

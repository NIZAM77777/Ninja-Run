using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>Rig joints. All joints rest at identity rotation in model space (X right, Y up, Z forward).</summary>
    public enum J
    {
        Hips, Spine, Head,
        ArmUL, ArmLL, ArmUR, ArmLR,
        LegUL, LegLL, FootL, LegUR, LegLR, FootR,
        Count
    }

    public enum Ease { Linear, In, Out, InOut, OutBack, Hold }

    /// <summary>
    /// One body pose. Angles are in degrees and read the way an animator thinks side-on:
    /// positive = forward (towards where the character faces), knee/elbow values are bend amounts.
    /// </summary>
    public class Pose
    {
        public readonly Quaternion[] r = new Quaternion[(int)J.Count];
        public Vector3 hips;   // offset from rest in model space (x right, y up, z forward), metres at scale 1
        public float pitch;    // whole-body lean around the hips, + = forward

        public Pose()
        {
            for (int i = 0; i < r.Length; i++) r[i] = Quaternion.identity;
        }

        public Pose Hips(float dy, float dz = 0f, float bodyPitch = 0f) { hips = new Vector3(0f, dy, dz); pitch = bodyPitch; return this; }
        public Pose Spine(float fwd, float twist = 0f) { r[(int)J.Spine] = Quaternion.Euler(fwd, twist, 0f); return this; }
        public Pose Head(float fwd, float turn = 0f) { r[(int)J.Head] = Quaternion.Euler(fwd, turn, 0f); return this; }

        public Pose ArmL(float up, float elbow, float side = 0f)
        {
            r[(int)J.ArmUL] = Quaternion.Euler(-up, 0f, -side);
            r[(int)J.ArmLL] = Quaternion.Euler(-elbow, 0f, 0f);
            return this;
        }

        public Pose ArmR(float up, float elbow, float side = 0f)
        {
            r[(int)J.ArmUR] = Quaternion.Euler(-up, 0f, side);
            r[(int)J.ArmLR] = Quaternion.Euler(-elbow, 0f, 0f);
            return this;
        }

        public Pose LegL(float up, float knee, float foot = 0f)
        {
            r[(int)J.LegUL] = Quaternion.Euler(-up, 0f, 0f);
            r[(int)J.LegLL] = Quaternion.Euler(knee, 0f, 0f);
            r[(int)J.FootL] = Quaternion.Euler(foot, 0f, 0f);
            return this;
        }

        public Pose LegR(float up, float knee, float foot = 0f)
        {
            r[(int)J.LegUR] = Quaternion.Euler(-up, 0f, 0f);
            r[(int)J.LegLR] = Quaternion.Euler(knee, 0f, 0f);
            r[(int)J.FootR] = Quaternion.Euler(foot, 0f, 0f);
            return this;
        }

        public void CopyFrom(Pose o)
        {
            for (int i = 0; i < r.Length; i++) r[i] = o.r[i];
            hips = o.hips; pitch = o.pitch;
        }

        public static void Lerp(Pose a, Pose b, float t, Pose o)
        {
            for (int i = 0; i < o.r.Length; i++) o.r[i] = Quaternion.SlerpUnclamped(a.r[i], b.r[i], t);
            o.hips = Vector3.LerpUnclamped(a.hips, b.hips, t);
            o.pitch = Mathf.LerpUnclamped(a.pitch, b.pitch, t);
        }

        static Vector4 V(Quaternion q) { return new Vector4(q.x, q.y, q.z, q.w); }

        /// <summary>
        /// Smooth curve through p1 -> p2 that also looks at the poses before and after, so a cycle flows through
        /// its keys instead of stopping at each one. d01, d12, d23 are the times between the four poses.
        /// </summary>
        public static void Hermite(Pose p0, Pose p1, Pose p2, Pose p3, float d01, float d12, float d23, float u, Pose o)
        {
            float u2 = u * u, u3 = u2 * u;
            float h00 = 2f * u3 - 3f * u2 + 1f, h10 = u3 - 2f * u2 + u, h01 = -2f * u3 + 3f * u2, h11 = u3 - u2;
            float s1 = d12 / Mathf.Max(d01 + d12, 1e-5f), s2 = d12 / Mathf.Max(d12 + d23, 1e-5f);
            for (int i = 0; i < o.r.Length; i++)
            {
                Vector4 b = V(p1.r[i]), a = V(p0.r[i]), c = V(p2.r[i]), d = V(p3.r[i]);
                if (Vector4.Dot(a, b) < 0f) a = -a;
                if (Vector4.Dot(c, b) < 0f) c = -c;
                if (Vector4.Dot(d, c) < 0f) d = -d;
                Vector4 q = h00 * b + h10 * s1 * (c - a) + h01 * c + h11 * s2 * (d - b);
                float m = q.magnitude;
                o.r[i] = m > 1e-6f ? new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m) : p1.r[i];
            }
            o.hips = h00 * p1.hips + h10 * s1 * (p2.hips - p0.hips) + h01 * p2.hips + h11 * s2 * (p3.hips - p1.hips);
            o.pitch = h00 * p1.pitch + h10 * s1 * (p2.pitch - p0.pitch) + h01 * p2.pitch + h11 * s2 * (p3.pitch - p1.pitch);
        }

        static Quaternion Flip(Quaternion q) { return new Quaternion(q.x, -q.y, -q.z, q.w); }

        /// <summary>Left/right mirrored copy (used for the second half of walk and run cycles).</summary>
        public Pose Mirrored()
        {
            var m = new Pose();
            m.hips = new Vector3(-hips.x, hips.y, hips.z);
            m.pitch = pitch;
            m.r[(int)J.Hips] = Flip(r[(int)J.Hips]);
            m.r[(int)J.Spine] = Flip(r[(int)J.Spine]);
            m.r[(int)J.Head] = Flip(r[(int)J.Head]);
            m.r[(int)J.ArmUL] = Flip(r[(int)J.ArmUR]); m.r[(int)J.ArmUR] = Flip(r[(int)J.ArmUL]);
            m.r[(int)J.ArmLL] = Flip(r[(int)J.ArmLR]); m.r[(int)J.ArmLR] = Flip(r[(int)J.ArmLL]);
            m.r[(int)J.LegUL] = Flip(r[(int)J.LegUR]); m.r[(int)J.LegUR] = Flip(r[(int)J.LegUL]);
            m.r[(int)J.LegLL] = Flip(r[(int)J.LegLR]); m.r[(int)J.LegLR] = Flip(r[(int)J.LegLL]);
            m.r[(int)J.FootL] = Flip(r[(int)J.FootR]); m.r[(int)J.FootR] = Flip(r[(int)J.FootL]);
            return m;
        }
    }

    /// <summary>
    /// Keyframed pose clip. Looping clips (run, idle, air) flow through their keys on a smooth curve;
    /// one-shot clips (strikes, landings) move key to key with the easing written on each key.
    /// </summary>
    public class PoseClip
    {
        public struct Key { public float t; public Pose p; public Ease ease; }
        public struct Evt { public float t; public string name; }

        public string name;
        public bool loop;
        public bool snappy;      // strikes and dashes: the animator tightens its springs so the pose still snaps
        public float length;
        public readonly List<Key> keys = new List<Key>();
        public readonly List<Evt> events = new List<Evt>();

        public PoseClip(string name, bool loop) { this.name = name; this.loop = loop; }

        /// <summary>Add a key. <paramref name="ease"/> shapes the move INTO this key from the previous one.</summary>
        public PoseClip K(float t, Pose p, Ease ease = Ease.InOut)
        {
            keys.Add(new Key { t = t, p = p, ease = ease });
            if (t > length) length = t;
            return this;
        }

        public PoseClip E(float t, string evt) { events.Add(new Evt { t = t, name = evt }); return this; }

        public PoseClip Snappy() { snappy = true; return this; }

        /// <summary>Looping clip whose last key repeats the first: a curve through all keys, wrapping round.</summary>
        void SampleLoop(float time, Pose o)
        {
            int n = keys.Count - 1;
            time = Mathf.Repeat(time, length);
            int i1 = 0;
            for (int i = 0; i < n; i++) if (time >= keys[i].t) i1 = i;
            int i2 = i1 + 1;
            float t1 = keys[i1].t, t2 = keys[i2].t;
            float t0 = i1 > 0 ? keys[i1 - 1].t : keys[n - 1].t - length;
            float t3 = i2 < n ? keys[i2 + 1].t : keys[1].t + length;
            Pose p0 = keys[i1 > 0 ? i1 - 1 : n - 1].p, p3 = keys[i2 < n ? i2 + 1 : 1].p;
            float span = t2 - t1;
            Pose.Hermite(p0, keys[i1].p, keys[i2].p, p3, t1 - t0, span, t3 - t2, span > 1e-5f ? (time - t1) / span : 0f, o);
        }

        public void Sample(float time, Pose o)
        {
            if (keys.Count == 0) return;
            if (loop && keys.Count >= 3 && length > 0f) { SampleLoop(time, o); return; }
            if (time <= keys[0].t) { o.CopyFrom(keys[0].p); return; }
            for (int i = 1; i < keys.Count; i++)
            {
                if (time <= keys[i].t)
                {
                    float span = keys[i].t - keys[i - 1].t;
                    float u = span > 1e-5f ? (time - keys[i - 1].t) / span : 1f;
                    Pose.Lerp(keys[i - 1].p, keys[i].p, Apply(keys[i].ease, u), o);
                    return;
                }
            }
            o.CopyFrom(keys[keys.Count - 1].p);
        }

        public static float Apply(Ease e, float u)
        {
            u = Mathf.Clamp01(u);
            switch (e)
            {
                case Ease.In: return u * u;
                case Ease.Out: return 1f - (1f - u) * (1f - u);
                case Ease.InOut: return u * u * (3f - 2f * u);
                case Ease.OutBack: { float c1 = 1.70158f, c3 = c1 + 1f, x = u - 1f; return 1f + c3 * x * x * x + c1 * x * x; }
                case Ease.Hold: return u < 1f ? 0f : 1f;
                default: return u;
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>
    /// The crescent a blade leaves in the air: a ribbon that spans the whole edge from hilt to tip and follows it through
    /// the cut, bright at the tip and newest end, fading towards the hilt and with age. Between two frames the blade is
    /// turned, not slid, so a fast cut still draws a curve instead of a flat wedge.
    /// </summary>
    [DefaultExecutionOrder(260)]
    public class BladeSmear : MonoBehaviour
    {
        public Transform hilt, tip;
        public Color color = Color.white;
        public bool emitting;
        public float life = 0.11f;

        struct Sample { public Vector3 a, b; public float t; }
        readonly List<Sample> _s = new List<Sample>(64);
        readonly List<Vector3> _v = new List<Vector3>(192);
        readonly List<Color> _c = new List<Color>(192);
        readonly List<int> _t = new List<int>(512);
        Mesh _mesh;
        bool _was;

        public static BladeSmear Create(Transform hilt, Transform tip, Color color)
        {
            var go = new GameObject("BladeSmear");
            var b = go.AddComponent<BladeSmear>();
            b.hilt = hilt; b.tip = tip; b.color = color;
            b._mesh = new Mesh { name = "BladeSmear" };
            b._mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = b._mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mats.Sprite(Color.white);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            mr.sortingOrder = 8;
            return b;
        }

        void LateUpdate()
        {
            if (hilt == null || tip == null) { Destroy(gameObject); return; }
            float now = Time.time;
            if (emitting && hilt.gameObject.activeInHierarchy)
            {
                Vector3 a = hilt.position, b = tip.position;
                if (_was && _s.Count > 0 && now - _s[_s.Count - 1].t < 0.06f)
                {
                    // fill the gap since the last frame by turning the blade from where it was to where it is
                    var last = _s[_s.Count - 1];
                    Vector3 d0 = last.b - last.a, d1 = b - a;
                    float turn = Vector3.Angle(d0, d1);
                    int steps = Mathf.Clamp(Mathf.CeilToInt(turn / 12f), 1, 8);
                    for (int i = 1; i <= steps; i++)
                    {
                        float u = i / (float)steps;
                        Vector3 h = Vector3.Lerp(last.a, a, u);
                        _s.Add(new Sample { a = h, b = h + Vector3.Slerp(d0, d1, u), t = Mathf.Lerp(last.t, now, u) });
                    }
                }
                else _s.Add(new Sample { a = a, b = b, t = now });
            }
            _was = emitting;
            int dead = 0;
            while (dead < _s.Count && now - _s[dead].t > life) dead++;
            if (dead > 0) _s.RemoveRange(0, dead);

            _v.Clear(); _c.Clear(); _t.Clear();
            _mesh.Clear();
            if (_s.Count < 2) return;
            Color lin = new Color(Mathf.GammaToLinearSpace(color.r), Mathf.GammaToLinearSpace(color.g), Mathf.GammaToLinearSpace(color.b), color.a);
            for (int i = 0; i < _s.Count; i++)
            {
                var s = _s[i];
                float k = 1f - Mathf.Clamp01((now - s.t) / life);
                k *= k;
                _v.Add(Vector3.Lerp(s.a, s.b, 0.12f)); _v.Add(Vector3.Lerp(s.a, s.b, 0.62f)); _v.Add(s.b);
                _c.Add(new Color(lin.r, lin.g, lin.b, 0f)); _c.Add(new Color(lin.r, lin.g, lin.b, lin.a * k * 0.30f)); _c.Add(new Color(lin.r, lin.g, lin.b, lin.a * k));
                if (i == 0 || s.t - _s[i - 1].t > 0.06f) continue;      // a pause between cuts: do not join them
                int b = i * 3;
                _t.Add(b - 3); _t.Add(b); _t.Add(b - 2); _t.Add(b - 2); _t.Add(b); _t.Add(b + 1);
                _t.Add(b - 2); _t.Add(b + 1); _t.Add(b - 1); _t.Add(b - 1); _t.Add(b + 1); _t.Add(b + 2);
            }
            _mesh.SetVertices(_v); _mesh.SetColors(_c); _mesh.SetTriangles(_t, 0);
            _mesh.RecalculateBounds();
        }
    }
}
// touched 1794806066

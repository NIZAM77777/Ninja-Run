using UnityEngine;

namespace LittleNinja
{
    /// <summary>A few maple leaves drifting across the scene, like the ones in the painting. Follows the camera.</summary>
    public class LeafFall : MonoBehaviour
    {
        struct Leaf { public Transform t; public Vector2 vel; public float phase, spin, size; }
        Leaf[] _leaves;
        Camera _cam;

        public static LeafFall Create(Transform root, Camera cam, int count = 14, Color[] tints = null)
        {
            var go = new GameObject("LeafFall");
            go.transform.SetParent(root, false);
            var f = go.AddComponent<LeafFall>();
            f._cam = cam;
            if (tints == null || tints.Length == 0) tints = new[] { new Color(0.80f, 0.10f, 0.10f, 0.95f), new Color(0.93f, 0.26f, 0.12f, 0.95f), new Color(0.60f, 0.07f, 0.10f, 0.95f) };
            var mats = new Material[tints.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = new Material(Mats.Sprite(Color.white)) { mainTexture = Tex.Leaf, color = tints[i] };
            f._leaves = new Leaf[count];
            for (int i = 0; i < count; i++)
            {
                var q = new GameObject("Leaf");
                q.transform.SetParent(go.transform, false);
                q.AddComponent<MeshFilter>().sharedMesh = MeshGen.Quad;
                var mr = q.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mats[i % mats.Length];
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                f._leaves[i].t = q.transform;
                f.Respawn(ref f._leaves[i], true);
            }
            return f;
        }

        /// <summary>Half size of what the camera sees at a given depth, and the centre height of that view.</summary>
        void View(float z, out float halfW, out float halfH, out float centreY)
        {
            var rig = CameraRig.I;
            float d = (rig != null ? rig.distance : 16f) + z;
            halfH = d * Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            halfW = halfH * _cam.aspect;
            centreY = _cam.transform.position.y - d * Mathf.Tan((rig != null ? rig.tilt : 5f) * Mathf.Deg2Rad);
        }

        void Respawn(ref Leaf l, bool anywhere)
        {
            float z = Random.value < 0.2f ? Random.Range(-1.8f, -1.0f) : Random.Range(1.4f, 6f);
            View(z, out float hw, out float hh, out float cy);
            float x = _cam.transform.position.x + Random.Range(-hw, hw * 1.5f);
            float y = anywhere ? cy + Random.Range(-hh, hh) : cy + hh + Random.Range(0.2f, 1.6f);
            l.t.position = new Vector3(x, y, z);
            l.vel = new Vector2(Random.Range(-1.3f, -0.45f), Random.Range(-0.95f, -0.45f));
            l.phase = Random.Range(0f, 6.28f);
            l.spin = Random.Range(-140f, 140f);
            l.size = Random.Range(0.11f, 0.20f);
        }

        void Update()
        {
            if (_cam == null) return;
            float dt = Time.deltaTime, t = Time.time;
            for (int i = 0; i < _leaves.Length; i++)
            {
                var l = _leaves[i];
                var p = l.t.position;
                p.x += (l.vel.x + Mathf.Sin(t * 1.7f + l.phase) * 0.6f) * dt;
                p.y += (l.vel.y + Mathf.Cos(t * 2.3f + l.phase) * 0.25f) * dt;
                l.t.position = p;
                l.t.rotation = Quaternion.Euler(0f, 0f, l.spin * t * 0.5f + l.phase * 57f);
                l.t.localScale = new Vector3(l.size * 1.9f, l.size * Mathf.Cos(t * 2.6f + l.phase), 1f);
                View(p.z, out float hw, out float hh, out float cy);
                float dx = p.x - _cam.transform.position.x;
                if (p.y < cy - hh - 0.4f || dx < -hw - 1.5f || dx > hw * 1.5f + 2f) Respawn(ref _leaves[i], false);
            }
        }
    }
}

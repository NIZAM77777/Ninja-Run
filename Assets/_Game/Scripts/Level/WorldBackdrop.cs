using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>
    /// The world painting behind a region. It hangs far behind everything and travels with the camera, sliding slowly
    /// sideways as the hero crosses the region, so the whole painting passes by once from start to gate. Its foot melts
    /// into mist, the mist darkens into the depths under the rocks, and a thin veil of the same mist lies along the very
    /// bottom of the screen in front of them. It fits any landscape screen: wider phones crop a little sky, nothing stretches.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public class WorldBackdrop : MonoBehaviour
    {
        public Camera cam;
        public Texture2D art;
        public float xMin, xMax;
        public Color mist, deep;

        const float Depth = 90f;        // how far behind the camera the sheet hangs
        const float Foot = 0.17f;       // where the painting's lower edge sits on the screen (0 bottom, 1 top)
        const float Tall = 0.90f;       // the painting is at least this much of the screen height
        const float Room = 0.34f;       // spare width for the slow slide, in screen heights

        Transform _sheet, _veil;
        Mesh _paint, _haze, _front;
        float _aspect = -1f, _pan, _screenH, _camY0;

        public static WorldBackdrop Create(Transform root, Camera cam, Texture2D art, float xMin, float xMax, Color mist, Color deep)
        {
            var go = new GameObject("WorldBackdrop");
            go.transform.SetParent(root, false);
            var b = go.AddComponent<WorldBackdrop>();
            b.cam = cam; b.art = art; b.xMin = xMin; b.xMax = xMax; b.mist = mist; b.deep = deep;
            b._sheet = new GameObject("Backdrop").transform;
            b._sheet.SetParent(cam.transform, false);
            Layer("Painting", b._sheet, art, 1000, out b._paint);
            Layer("Haze", b._sheet, null, 1001, out b._haze);
            b._veil = Layer("Veil", cam.transform, null, 3100, out b._front);
            b._camY0 = float.NaN;
            b.Rebuild();
            b.LateUpdate();
            return b;
        }

        static Transform Layer(string name, Transform parent, Texture2D tex, int queue, out Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var mat = new Material(Mats.Sprite(Color.white)) { renderQueue = queue };
            if (tex != null) mat.mainTexture = tex;
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go.transform;
        }

        /// <summary>A sheet made of horizontal bands: each row is a height and the colour across it.</summary>
        static void Bands(Mesh mesh, float x0, float x1, float[] ys, Color[] cols, bool uv)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var u = new List<Vector2>(); var t = new List<int>();
            float lo = ys[0], hi = ys[ys.Length - 1];
            for (int i = 0; i < ys.Length; i++)
            {
                v.Add(new Vector3(x0, ys[i], 0f)); v.Add(new Vector3(x1, ys[i], 0f));
                var col = cols[i].linear; col.a = cols[i].a;        // mesh colours are read as linear light
                c.Add(col); c.Add(col);
                float k = uv ? (ys[i] - lo) / (hi - lo) : 0.5f;
                u.Add(new Vector2(0f, k)); u.Add(new Vector2(1f, k));
                if (i > 0) { int b = i * 2; t.Add(b - 2); t.Add(b); t.Add(b - 1); t.Add(b - 1); t.Add(b); t.Add(b + 1); }
            }
            mesh.Clear();
            mesh.SetVertices(v); mesh.SetColors(c); mesh.SetUVs(0, u); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
        }

        static Color A(Color c, float a) { c.a = a; return c; }

        void Rebuild()
        {
            var rig = CameraRig.I;
            if (rig == null || art == null) return;
            _aspect = cam.aspect;
            float half = Mathf.Tan(rig.fov * 0.5f * Mathf.Deg2Rad);
            float sh = 2f * Depth * half, sw = sh * _aspect, shape = art.width / (float)art.height;
            float ph = Mathf.Max(Tall * sh, (sw + Room * sh) / shape), pw = ph * shape;
            _screenH = sh;
            _pan = Mathf.Max(0f, (pw - sw) * 0.5f - 0.01f * sh);
            float foot = (Foot - 0.5f) * sh;
            Bands(_paint, -pw * 0.5f, pw * 0.5f, new[] { foot, foot + ph }, new[] { Color.white, Color.white }, true);
            Color low = Color.Lerp(deep, mist, 0.42f);
            Bands(_haze, -pw, pw,
                new[] { foot - 1.2f * sh, foot - 0.16f * sh, foot - 0.02f * sh, foot + 0.07f * sh, foot + 0.26f * sh },
                new[] { A(deep, 1f), A(deep, 1f), A(low, 1f), A(mist, 0.80f), A(mist, 0f) }, false);

            // the veil along the bottom of the screen, just in front of the rocks
            float vd = rig.distance - 1.6f, vh = 2f * vd * half, vw = vh * _aspect;
            Color veil = Color.Lerp(mist, deep, 0.30f);
            Bands(_front, -vw, vw, new[] { -0.75f * vh, -0.5f * vh, -0.41f * vh, -0.30f * vh }, new[] { A(veil, 0.42f), A(veil, 0.42f), A(veil, 0.16f), A(veil, 0f) }, false);
            _veil.localPosition = new Vector3(0f, 0f, vd);
        }

        void LateUpdate()
        {
            var rig = CameraRig.I;
            if (rig == null || cam == null || _sheet == null) return;
            if (Mathf.Abs(cam.aspect - _aspect) > 0.0005f) Rebuild();
            Vector3 cp = cam.transform.position;
            if (float.IsNaN(_camY0)) _camY0 = cp.y;
            float viewHalf = rig.distance * Mathf.Tan(rig.fov * 0.5f * Mathf.Deg2Rad) * cam.aspect;
            float u = Mathf.InverseLerp(xMin + viewHalf, xMax - viewHalf, cp.x);
            // climbing lifts the camera: the far view sinks a little, as distant things do
            float dy = -Mathf.Clamp((cp.y - _camY0) * 0.011f, -0.02f, 0.06f) * _screenH;
            _sheet.localPosition = new Vector3(Mathf.Lerp(_pan, -_pan, u), dy, Depth);
            _sheet.localRotation = Quaternion.identity;
        }

        void OnDestroy()
        {
            if (_sheet != null) Destroy(_sheet.gameObject);
            if (_veil != null) Destroy(_veil.gameObject);
        }
    }
}

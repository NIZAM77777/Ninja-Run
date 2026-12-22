using UnityEngine;

namespace LittleNinja
{
    /// <summary>Soft contact shadow under a character, so it stands on the floor instead of floating in front of it.</summary>
    public class BlobShadow : MonoBehaviour
    {
        static Material _mat;
        public float width = 1.45f, depth = 1.05f;
        Transform _actor;
        MeshRenderer _mr;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _mat = null; }

        public static void Attach(Transform actor)
        {
            if (!Application.isPlaying || actor == null) return;
            var go = new GameObject("Shadow");
            go.transform.SetParent(actor, false);
            go.AddComponent<MeshFilter>().sharedMesh = MeshGen.Quad;
            var s = go.AddComponent<BlobShadow>();
            s._actor = actor;
            s._mr = go.AddComponent<MeshRenderer>();
            s._mr.sharedMaterial = Mat();
            s._mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            s._mr.receiveShadows = false;
        }

        static Material Mat()
        {
            if (_mat != null) return _mat;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 31.5f;
                    float a = Mathf.Clamp01((1f - d) / 0.5f);
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, a * a * (3f - 2f * a)));
                }
            tex.Apply();
            _mat = new Material(Mats.Sprite(Color.white)) { mainTexture = tex, renderQueue = 2990 };
            _mat.color = new Color(0f, 0f, 0f, 0.86f);
            return _mat;
        }

        void LateUpdate()
        {
            if (_actor == null) return;
            Vector2 from = (Vector2)_actor.position + Vector2.up * 0.35f;
            var hit = Physics2D.Raycast(from, Vector2.down, 9f, (1 << Layers.Ground) | (1 << Layers.OneWay));
            if (hit.collider == null) { _mr.enabled = false; return; }
            float k = 1f - Mathf.Clamp01((_actor.position.y - hit.point.y) / 4.5f) * 0.6f;
            _mr.enabled = true;
            transform.position = new Vector3(_actor.position.x, hit.point.y + 0.02f, _actor.position.z);
            transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            transform.localScale = new Vector3(width * k, depth * k, 1f);
        }
    }
}

using UnityEngine;

namespace LittleNinja
{
    /// <summary>Builds the ground of a level from code: collision on the 2D gameplay plane, rock and grass drawn around it.</summary>
    public static class LevelBuilder
    {
        public static Transform NewRoot(string name)
        {
            var old = GameObject.Find(name);
            if (old != null) Object.Destroy(old);
            return new GameObject(name).transform;
        }

        static Transform Vis(Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = new GameObject("Vis");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = MeshGen.Cube;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go.transform;
        }

        public const float RockFront = -0.7f, RockBack = 1.6f;      // how deep the walkable rock is: the hero stands at z = 0

        /// <summary>The dark, rough rock every region is cut from, lit in that region's colours.</summary>
        public static Material RockMat(Theme th) { return Mats.Prop(Tex.Rock, Color.white, 0.5f, th.lightUp, th.shade); }

        /// <summary>A mass of rock to stand on, from yTop down out of sight, with the red grass growing along its top.</summary>
        public static GameObject Rock(Transform root, float xMin, float xMax, float yTop, Material mat, bool cap = true, float yBottom = -9f)
        {
            var go = new GameObject("Rock") { layer = Layers.Ground };
            go.transform.SetParent(root, false);
            float w = xMax - xMin, h = yTop - yBottom, cx = (xMin + xMax) * 0.5f, cy = (yTop + yBottom) * 0.5f;
            go.transform.position = new Vector3(cx, cy, 0f);
            go.AddComponent<BoxCollider2D>().size = new Vector2(w, h);
            Vis(go.transform, new Vector3(cx, cy, (RockFront + RockBack) * 0.5f), new Vector3(w, h, RockBack - RockFront), mat);
            if (cap) Cap(go.transform, xMin, xMax, yTop);
            return go;
        }

        /// <summary>Grass along the top of a rock: two-metre pieces from Blender, stretched a little to fit the length exactly.</summary>
        public static void Cap(Transform parent, float xMin, float xMax, float y)
        {
            float w = xMax - xMin;
            int n = Mathf.Max(1, Mathf.RoundToInt(w / 2f));
            float each = w / n;
            for (int i = 0; i < n; i++)
            {
                var c = Props.Spawn("GrassCap", parent, xMin + each * (i + 0.5f), y);
                if (c != null) c.transform.localScale = new Vector3(each * 0.5f * ((i & 1) == 0 ? 1f : -1f), 1f, 1f);
            }
        }

    }
}

using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>
    /// The objects built in Blender, kept as prefabs under Resources/Props (menu: Little Ninja > Props > Build Prefabs).
    /// Things the ninja touches are 3D models; scenery is a flat picture rendered from its model.
    /// </summary>
    public static class Props
    {
        static readonly Dictionary<string, GameObject> Cache = new Dictionary<string, GameObject>();
        static readonly int Sun = Shader.PropertyToID("_LN_Sun"), Shade = Shader.PropertyToID("_LN_Shade"), Fog = Shader.PropertyToID("_LN_Fog"), CardTint = Shader.PropertyToID("_LN_Card");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Cache.Clear(); }

        public static GameObject Prefab(string name)
        {
            if (Cache.TryGetValue(name, out var p) && p != null) return p;
            p = Resources.Load<GameObject>("Props/" + name);
            if (p == null) Debug.LogWarning("[Props] no prefab called " + name);
            Cache[name] = p;
            return p;
        }

        /// <summary>Put a prop in the world. z is how far behind (+) or in front of (-) the line the fighters walk on.</summary>
        public static GameObject Spawn(string name, Transform parent, float x, float y, float z = 0f, float scale = 1f, bool flip = false)
        {
            var pf = Prefab(name);
            if (pf == null) return null;
            var go = Object.Instantiate(pf, new Vector3(x, y, z), Quaternion.identity, parent);
            go.name = name;
            go.transform.localScale = new Vector3(flip ? -scale : scale, scale, scale);
            Sort(go);
            return go;
        }

        /// <summary>Scenery only: the same object with nothing to bump into, break or be hurt by.</summary>
        public static GameObject Dummy(string name, Transform parent, float x, float y, float z, float scale = 1f, bool flip = false)
        {
            var go = Spawn(name, parent, x, y, z, scale, flip);
            if (go == null) return null;
            foreach (var b in go.GetComponentsInChildren<MonoBehaviour>(true))
                if (b is Breakable || b is Hazard || b is Lever || b is Climbable || b is MovingPlatform || b is BreakableFloor || b is Gate) Object.Destroy(b);
            foreach (var e in go.GetComponentsInChildren<PlatformEffector2D>(true)) Object.Destroy(e);
            foreach (var c in go.GetComponentsInChildren<Collider2D>(true)) Object.Destroy(c);
            foreach (var r in go.GetComponentsInChildren<Rigidbody2D>(true)) Object.Destroy(r);
            return go;
        }

        public static void Sort(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Card>(true)) c.Sort();
            foreach (var h in go.GetComponentsInChildren<GlowHalo>(true)) h.Sort();
        }

        /// <summary>The region's light: on upward faces, in the shade, the haze things fade into, and the tint of the pictures.</summary>
        public static void Light(Color sun, Color shade, Color fog, Color card)
        {
            sun.a = 1f; shade.a = 1f; card.a = 1f;      // fog keeps its own alpha: 0 switches the haze off
            Shader.SetGlobalColor(Sun, sun); Shader.SetGlobalColor(Shade, shade); Shader.SetGlobalColor(Fog, fog); Shader.SetGlobalColor(CardTint, card);
        }

        public static int Order(float z, int bias) { return Mathf.Clamp(Mathf.RoundToInt(-z * 100f) + bias, -32000, 32000); }
    }
}

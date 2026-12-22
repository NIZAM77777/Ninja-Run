using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>
    /// The eight world paintings. They are kept as small JPEG files (Resources/Worlds/*.bytes) and unpacked when needed,
    /// which costs a fraction of the storage a normal texture would: w = the backdrop behind a region, t = the picture on
    /// its card in the world list, b = a tiny blurred copy used behind that list.
    /// </summary>
    public static class Worlds
    {
        static readonly Dictionary<string, Texture2D> Loaded = new Dictionary<string, Texture2D>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Loaded.Clear(); }

        static Texture2D Load(string name, bool repeatFree)
        {
            if (Loaded.TryGetValue(name, out var t) && t != null) return t;
            var data = Resources.Load<TextAsset>("Worlds/" + name);
            if (data == null) return null;
            t = new Texture2D(2, 2, TextureFormat.RGB24, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.LoadImage(data.bytes, true);
            Resources.UnloadAsset(data);
            Loaded[name] = t;
            return t;
        }

        public static Texture2D Backdrop(int level) { return Load("w" + Mathf.Clamp(level, 1, 8), true); }
        public static Texture2D Card(int level) { return Load("t" + Mathf.Clamp(level, 1, 8), true); }
        public static Texture2D Blur(int level) { return Load("b" + Mathf.Clamp(level, 1, 8), true); }

        /// <summary>Free the pictures that start with this letter (the card pictures when the list closes, an old backdrop when a region changes).</summary>
        public static void Release(char kind)
        {
            var gone = new List<string>();
            foreach (var kv in Loaded) if (kv.Key[0] == kind) { if (kv.Value != null) Object.Destroy(kv.Value); gone.Add(kv.Key); }
            foreach (string k in gone) Loaded.Remove(k);
        }
    }
}

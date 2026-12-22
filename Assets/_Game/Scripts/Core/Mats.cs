using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>Flat-colour materials, one shared instance per colour. Base materials live in Resources/Mat so their shaders ship in builds.</summary>
    public static class Mats
    {
        static Material _unlitBase, _spriteBase, _rimBase, _propBase;
        static readonly Dictionary<string, Material> PropCache = new Dictionary<string, Material>();
        static readonly Dictionary<int, Material> RimCache = new Dictionary<int, Material>();
        static readonly Dictionary<int, Material> UnlitCache = new Dictionary<int, Material>();
        static readonly Dictionary<int, Material> SpriteCache = new Dictionary<int, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _unlitBase = null; _spriteBase = null;
            UnlitCache.Clear(); SpriteCache.Clear(); RimCache.Clear(); _rimBase = null; PropCache.Clear(); _propBase = null;
        }

        static int Key(Color c)
        {
            Color32 k = c;
            return (k.r << 24) | (k.g << 16) | (k.b << 8) | k.a;
        }

        static Material LoadBase(ref Material slot, string resource, string shader)
        {
            if (slot != null) return slot;
            slot = Resources.Load<Material>(resource);
            if (slot == null)
            {
                var sh = Shader.Find(shader);
                if (sh == null) sh = Shader.Find("Sprites/Default");
                slot = new Material(sh);
            }
            return slot;
        }

        /// <summary>Opaque flat colour (URP Unlit).</summary>
        public static Material Unlit(Color c)
        {
            int k = Key(c);
            if (UnlitCache.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(LoadBase(ref _unlitBase, "Mat/Unlit", "Universal Render Pipeline/Unlit"));
            m.name = "Unlit_" + ColorUtility.ToHtmlStringRGB(c);
            m.SetColor("_BaseColor", c);
            m.color = c;
            UnlitCache[k] = m;
            return m;
        }

        /// <summary>Dark body with a soft rim light and a small highlight, so the black 3D model still reads as round.</summary>
        public static Material Rim(Color c) { return Rim(c, new Color(0.42f, 0.50f, 0.70f)); }

        /// <summary>Body colour plus the colour of the glow along its edges (skins use this).</summary>
        public static Material Rim(Color c, Color rim)
        {
            int k = Key(c) * 31 + Key(rim);
            if (RimCache.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(LoadBase(ref _rimBase, "Mat/Rim", "LittleNinja/Rim"));
            m.name = "Rim_" + ColorUtility.ToHtmlStringRGB(c);
            m.SetColor("_Color", c);
            m.SetColor("_RimColor", rim);
            RimCache[k] = m;
            return m;
        }

        /// <summary>Textured level prop, shaded by face direction to match the painted scenery. worldTile 0 uses the mesh's own UVs.</summary>
        public static Material Prop(Texture2D tex, Color tint, float worldTile) { return Prop(tex, tint, worldTile, new Color(1.0f, 0.70f, 0.42f), new Color(0.34f, 0.27f, 0.36f)); }

        /// <summary>As above, with the colour of the light on upward faces and of the shade on the rest (each region has its own).</summary>
        public static Material Prop(Texture2D tex, Color tint, float worldTile, Color sun, Color shade)
        {
            string k = tex.name + "_" + Key(tint) + "_" + worldTile.ToString("F3") + "_" + Key(sun) + "_" + Key(shade);
            if (PropCache.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(LoadBase(ref _propBase, "Mat/Prop", "LittleNinja/Prop"));
            m.name = "Prop_" + tex.name;
            m.SetTexture("_MainTex", tex);
            m.SetColor("_Color", tint);
            m.SetFloat("_Tile", worldTile);
            m.SetColor("_Sun", sun); m.SetColor("_Shade", shade);
            PropCache[k] = m;
            return m;
        }

        /// <summary>Alpha-blended, vertex-coloured, double-sided (Sprites/Default). For particles, ribbons, shadows and decals.</summary>
        public static Material Sprite(Color c)
        {
            int k = Key(c);
            if (SpriteCache.TryGetValue(k, out var m) && m != null) return m;
            m = new Material(LoadBase(ref _spriteBase, "Mat/Sprite", "Sprites/Default"));
            m.name = "Sprite_" + ColorUtility.ToHtmlStringRGBA(c);
            m.color = c;
            SpriteCache[k] = m;
            return m;
        }
    }
}

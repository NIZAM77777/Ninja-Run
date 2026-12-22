using UnityEngine;

namespace LittleNinja
{
    /// <summary>Small painted-looking textures made in code (the rock every region stands on, a falling leaf), so nothing has to be imported for them.</summary>
    public static class Tex
    {
        const int N = 128;
        static Texture2D _leaf, _rock;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _leaf = null; _rock = null; }

        static float Hash(int a, int b) { float s = Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.5453f; return s - Mathf.Floor(s); }

        static Texture2D Make(string name, System.Func<int, int, Color> pixel, TextureWrapMode wrap)
        {
            var t = new Texture2D(N, N, TextureFormat.RGB24, true) { name = name, wrapMode = wrap, filterMode = FilterMode.Bilinear };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++) { var c = pixel(x, y); c.a = 1f; px[y * N + x] = c; }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>Dark, rough-laid rock: irregular stones with deep seams, as in the stage paintings. Repeats.</summary>
        public static Texture2D Rock
        {
            get
            {
                if (_rock != null) return _rock;
                const int cells = 4; const float size = N / (float)cells;
                _rock = Make("Rock", (x, y) =>
                {
                    float fx = x / size, fy = y / size, best = 1e9f, second = 1e9f;
                    int cx = Mathf.FloorToInt(fx), cy = Mathf.FloorToInt(fy), bi = 0, bj = 0;
                    for (int j = -1; j <= 1; j++)
                        for (int i = -1; i <= 1; i++)
                        {
                            int gx = cx + i, gy = cy + j, wx = ((gx % cells) + cells) % cells, wy = ((gy % cells) + cells) % cells;
                            float px = gx + 0.5f + (Hash(wx, wy) - 0.5f) * 0.75f, py = gy + 0.5f + (Hash(wy + 7, wx + 3) - 0.5f) * 0.75f;
                            float d = (px - fx) * (px - fx) + (py - fy) * (py - fy);
                            if (d < best) { second = best; best = d; bi = wx; bj = wy; } else if (d < second) second = d;
                        }
                    float seam = Mathf.Clamp01((Mathf.Sqrt(second) - Mathf.Sqrt(best)) * 7f);      // 0 in the gap between two stones
                    float v = 0.60f + Hash(bi * 3 + 1, bj * 5 + 2) * 0.55f;
                    v += (Mathf.PerlinNoise(x * 0.11f, y * 0.11f) - 0.5f) * 0.20f;
                    v *= Mathf.Lerp(0.22f, 1f, seam);
                    return new Color(0.20f, 0.20f, 0.265f) * v;
                }, TextureWrapMode.Repeat);
                return _rock;
            }
        }

        /// <summary>A single pointed leaf, white so it can be tinted.</summary>
        public static Texture2D Leaf
        {
            get
            {
                if (_leaf != null) return _leaf;
                const int n = 32;
                _leaf = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Leaf", wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                        float half = 0.5f * Mathf.Pow(Mathf.Max(0f, 1f - u * u), 0.8f);
                        float a = Mathf.Clamp01((half - Mathf.Abs(v)) * 9f);
                        float rib = Mathf.Abs(v) < 0.05f ? 0.72f : 1f;
                        _leaf.SetPixel(x, y, new Color(rib, rib, rib, a));
                    }
                _leaf.Apply();
                return _leaf;
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>Small procedural meshes for the chunky stick-figure look. Everything is cached.</summary>
    public static class MeshGen
    {
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();
        static Mesh _cube, _quad, _sphere;

        public static Mesh Cube { get { if (_cube == null) _cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx"); return _cube; } }
        public static Mesh Quad { get { if (_quad == null) _quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx"); return _quad; } }
        /// <summary>Unit sphere, diameter 1 (generated: the built-in sphere resource is not unit sized).</summary>
        public static Mesh Sphere { get { if (_sphere == null) _sphere = Capsule(0.5f, 0f, 20, 8); return _sphere; } }

        /// <summary>Capsule hanging from the origin: spine runs from (0,0,0) down to (0,-length,0), round caps beyond both ends.</summary>
        public static Mesh Capsule(float radius, float length, int seg = 12, int rings = 4)
        {
            string key = "cap_" + radius.ToString("F3") + "_" + length.ToString("F3") + "_" + seg;
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;

            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            int rows = 0;
            for (int half = 0; half < 2; half++)
            {
                for (int i = 0; i <= rings; i++)
                {
                    float phi = (half == 0 ? 0f : Mathf.PI * 0.5f) + i * (Mathf.PI * 0.5f) / rings;
                    float yOff = half == 0 ? 0f : -length;
                    for (int j = 0; j <= seg; j++)
                    {
                        float a = j * Mathf.PI * 2f / seg;
                        var n = new Vector3(Mathf.Cos(a) * Mathf.Sin(phi), Mathf.Cos(phi), Mathf.Sin(a) * Mathf.Sin(phi));
                        verts.Add(new Vector3(n.x * radius, n.y * radius + yOff, n.z * radius));
                        norms.Add(n);
                    }
                    rows++;
                }
            }
            int stride = seg + 1;
            for (int r = 0; r < rows - 1; r++)
            {
                for (int j = 0; j < seg; j++)
                {
                    int a = r * stride + j, b = a + 1, c = a + stride, d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }
            var m = new Mesh { name = key };
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            Cache[key] = m;
            return m;
        }

        /// <summary>Cone with its base circle on the XZ plane at the origin and the tip at (0,height,0).</summary>
        public static Mesh Cone(float radius, float height, int seg = 8)
        {
            string key = "cone_" + radius.ToString("F3") + "_" + height.ToString("F3") + "_" + seg;
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;

            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int j = 0; j < seg; j++)
            {
                float a = j * Mathf.PI * 2f / seg;
                verts.Add(new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }
            int apex = verts.Count; verts.Add(new Vector3(0f, height, 0f));
            int centre = verts.Count; verts.Add(Vector3.zero);
            for (int j = 0; j < seg; j++)
            {
                int n = (j + 1) % seg;
                tris.Add(j); tris.Add(apex); tris.Add(n);
                tris.Add(centre); tris.Add(j); tris.Add(n);
            }
            var m = new Mesh { name = key };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            Cache[key] = m;
            return m;
        }
    }
}

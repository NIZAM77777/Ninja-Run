using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LittleNinja.EditorTools
{
    /// <summary>Renders prop models side by side to ClaudeBridge/shots, each scaled to fill its cell, to check them without entering play mode.</summary>
    public static class PropSheet
    {
        static GameObject _root;
        static Camera _cam;
        static string _file;
        static int _w, _h, _count;

        /// <param name="arg">"Name,Name,...;file.png;yaw;columns". Names are model files anywhere under Assets/_Game/Models.</param>
        public static string Render(string arg)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            string[] a = (arg ?? "").Split(';');
            string file = a.Length > 1 && a[1].Length > 0 ? a[1] : "props.png";
            float yaw = a.Length > 2 && a[2].Length > 0 ? float.Parse(a[2], CultureInfo.InvariantCulture) : 0f;
            int cols = a.Length > 3 && a[3].Length > 0 ? int.Parse(a[3]) : 6;
            var names = new List<string>();
            foreach (string raw in a[0].Split(',')) if (raw.Trim().Length > 0) names.Add(raw.Trim());
            if (names.Count == 0) return "nothing to render";

            var shader = Shader.Find("LittleNinja/Painted");
            if (shader == null) return "Painted shader missing";
            var mat = new Material(shader);
            Shader.SetGlobalColor("_LN_Sun", new Color(0f, 0f, 0f, 0f));
            Shader.SetGlobalColor("_LN_Shade", new Color(0f, 0f, 0f, 0f));
            Shader.SetGlobalColor("_LN_Fog", new Color(0f, 0f, 0f, 0f)); Shader.SetGlobalColor("_LN_Card", new Color(0f, 0f, 0f, 0f));

            cols = Mathf.Min(cols, names.Count);
            int rows = (names.Count + cols - 1) / cols;
            const float cell = 2.3f, fit = 1.9f;
            var origin = new Vector3(6000f, 6000f, 0f);
            _root = new GameObject("__PropSheet") { hideFlags = HideFlags.DontSave };
            var missing = new List<string>();
            for (int i = 0; i < names.Count; i++)
            {
                GameObject model = null;
                bool prefab = names[i].StartsWith("@");          // "@Name": the finished prefab (Resources/Props or Weapons), with its own materials
                if (prefab)
                {
                    names[i] = names[i].Substring(1);
                    model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Resources/Props/" + names[i] + ".prefab");
                    if (model == null) model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Resources/Weapons/" + names[i] + ".prefab");
                    if (model == null) model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Characters/" + names[i] + ".prefab");
                }
                else foreach (string guid in AssetDatabase.FindAssets(names[i] + " t:Model", new[] { "Assets/_Game/Models" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (Path.GetFileNameWithoutExtension(path) == names[i]) { model = AssetDatabase.LoadAssetAtPath<GameObject>(path); break; }
                }
                if (model == null) { missing.Add(names[i]); continue; }
                var holder = new GameObject(names[i]);
                holder.transform.SetParent(_root.transform, false);
                var go = Object.Instantiate(model, holder.transform);
                go.transform.localPosition = Vector3.zero;
                holder.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                if (prefab)
                {
                    // show a sword drawn, beside its scabbard
                    foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name == "Scabbard") t.position += holder.transform.right * 0.0f + Vector3.right * 0.16f;
                    var stand = go.GetComponent<CharacterStand>();
                    if (stand != null) stand.Rebuild();
                }
                var rends = go.GetComponentsInChildren<Renderer>();
                if (rends.Length == 0) { missing.Add(names[i] + "(no mesh)"); continue; }
                if (!prefab) foreach (var r in rends) r.sharedMaterial = mat;
                Bounds b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                float s = fit / Mathf.Max(b.size.x, b.size.y, 0.01f);
                holder.transform.localScale = Vector3.one * s;
                b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                var slot = origin + new Vector3((i % cols) * cell, -(i / cols) * cell, 0f);
                holder.transform.position += slot - new Vector3(b.center.x, b.min.y, b.center.z);
            }
            var camGo = new GameObject("__PropCam");
            camGo.transform.SetParent(_root.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = rows * cell * 0.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.063f, 0.07f, 0.10f);
            var look = Quaternion.Euler(10f, 0f, 0f);
            var centre = origin + new Vector3((cols - 1) * cell * 0.5f, -(rows - 1) * cell * 0.5f + cell * 0.5f - 0.2f, 0f);
            cam.transform.rotation = look;
            cam.transform.position = centre - look * Vector3.forward * 40f;
            cam.nearClipPlane = 1f; cam.farClipPlane = 100f;
            _h = Mathf.Min(rows * 380, 2280); _w = Mathf.RoundToInt(_h * (cols * cell) / (rows * cell));
            cam.aspect = (float)_w / _h;
            cam.enabled = false;
            _cam = cam; _file = file; _count = names.Count - missing.Count;
            return "built " + _count + (missing.Count > 0 ? "; missing: " + string.Join(",", missing) : "") + "; call Capture";
        }

        /// <summary>Step 2 (a later editor tick): render what Render built, save it, remove the temporary objects.</summary>
        public static string Capture()
        {
            if (_root == null || _cam == null) return "nothing built";
            int w = _w, h = _h;
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            _cam.targetTexture = rt;
            _cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            _cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ClaudeBridge", "shots", _file));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(_root);
            _root = null; _cam = null;
            return _count + " props -> " + _file + " (" + w + "x" + h + ")";
        }
    }
}

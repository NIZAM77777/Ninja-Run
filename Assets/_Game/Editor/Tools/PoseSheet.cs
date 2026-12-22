using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace LittleNinja.EditorTools
{
    /// <summary>Renders hero poses side by side to ClaudeBridge/shots so animation can be checked without entering play mode.</summary>
    public static class PoseSheet
    {
        /// <param name="arg">"clip@time,clip@time" or bare clip names (sampled at 4 evenly spaced times). Optional ";file.png" suffix.</param>
        static GameObject _root;
        static Camera _cam;
        static string _file;
        static int _w, _h, _count;

        /// <summary>Step 1: build the rigs. Call Capture afterwards (a later editor tick) to render and clean up.</summary>
        public static string Render(string arg)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            string file = "posesheet.png";
            int semi = arg.IndexOf(';');
            if (semi >= 0) { file = arg.Substring(semi + 1); arg = arg.Substring(0, semi); }

            var items = new List<KeyValuePair<PoseClip, float>>();
            foreach (string raw in arg.Split(','))
            {
                string s = raw.Trim();
                if (s.Length == 0) continue;
                int at = s.IndexOf('@');
                string name = at >= 0 ? s.Substring(0, at) : s;
                if (!PoseLibrary.Hero.TryGetValue(name, out var clip)) return "unknown clip " + name;
                if (at >= 0) items.Add(new KeyValuePair<PoseClip, float>(clip, float.Parse(s.Substring(at + 1), CultureInfo.InvariantCulture)));
                else for (int i = 0; i < 4; i++) items.Add(new KeyValuePair<PoseClip, float>(clip, clip.length * i / (clip.loop ? 4f : 3f)));
            }
            if (items.Count == 0) return "nothing to render";

            int cols = Mathf.Min(items.Count, 8), rows = (items.Count + cols - 1) / cols;
            float cellW = 1.5f, cellH = 1.9f;
            var origin = new Vector3(5000f, 5000f, 0f);
            var root = new GameObject("__PoseSheet") { hideFlags = HideFlags.DontSave };
            _root = root;
            {
                for (int i = 0; i < items.Count; i++)
                {
                    var holder = new GameObject("p" + i);
                    holder.transform.SetParent(root.transform, false);
                    holder.transform.position = origin + new Vector3((i % cols) * cellW, -(i / cols) * cellH, 0f);
                    var rig = StickRig.Create(holder.transform, RigSpec.Hero());
                    rig.model.localRotation = Quaternion.Euler(0f, 115f, 0f);
                    var pose = new Pose();
                    items[i].Key.Sample(items[i].Value, pose);
                    rig.Apply(pose);
                    // ground line
                    var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    g.transform.SetParent(holder.transform, false);
                    g.transform.localPosition = new Vector3(0f, -0.02f, 0.5f);
                    g.transform.localScale = new Vector3(cellW * 0.9f, 0.04f, 0.1f);
                    g.GetComponent<MeshRenderer>().sharedMaterial = Mats.Unlit(new Color(0.45f, 0.45f, 0.5f));
                }
                var camGo = new GameObject("__PoseCam");
                camGo.transform.SetParent(root.transform, false);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = rows * cellH * 0.5f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.80f, 0.82f, 0.86f);
                cam.transform.position = origin + new Vector3((cols - 1) * cellW * 0.5f, -(rows - 1) * cellH * 0.5f + cellH * 0.5f - 0.15f, -20f);
                cam.nearClipPlane = 1f; cam.farClipPlane = 50f;

                _h = rows == 1 ? 720 : Mathf.Min(rows * 420, 1680); _w = Mathf.RoundToInt(_h * (cols * cellW) / (rows * cellH));
                cam.aspect = (float)_w / _h;
                cam.enabled = false;
                _cam = cam; _file = file; _count = items.Count;
                return "built " + items.Count + " poses; call Capture";
            }
        }

        /// <summary>Step 2: render the sheet built by Render, save it, remove the temporary objects.</summary>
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
            return _count + " poses -> " + _file + " (" + w + "x" + h + ")";
        }
    }
}

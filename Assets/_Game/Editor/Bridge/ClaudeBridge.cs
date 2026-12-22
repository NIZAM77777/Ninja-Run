// Editor-only helper that lets Claude drive this project through files instead of mouse clicks.
// It watches <project>/ClaudeBridge/inbox for small JSON commands (refresh, play, stop, screenshot,
// run an editor method, run Blender in the background) and writes results to ClaudeBridge/outbox.
// It lives in an Editor assembly, so none of it is included in a build. Delete this folder and the
// ClaudeBridge folder next to Assets to remove it completely.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace ClaudeBridge
{
    [Serializable]
    class Cmd
    {
        public string id;
        public string cmd;
        public string a;
        public string b;
        public string c;
    }

    [InitializeOnLoad]
    static class Bridge
    {
        static readonly string ProjectRoot = Path.GetDirectoryName(Application.dataPath);
        static readonly string Root = Path.Combine(ProjectRoot, "ClaudeBridge");
        static readonly string Inbox = Path.Combine(Root, "inbox");
        static readonly string Outbox = Path.Combine(Root, "outbox");
        static readonly string Shots = Path.Combine(Root, "shots");

        static double _nextTick;
        static readonly object LogLock = new object();
        static readonly StringBuilder LogBuf = new StringBuilder();
        static readonly List<string> CompileErrors = new List<string>();
        static int _warnings;

        static Bridge()
        {
            try
            {
                Directory.CreateDirectory(Inbox);
                Directory.CreateDirectory(Outbox);
                Directory.CreateDirectory(Shots);
                EditorApplication.update += Tick;
                CompilationPipeline.compilationStarted += OnCompileStarted;
                CompilationPipeline.assemblyCompilationFinished += OnAssemblyCompiled;
                CompilationPipeline.compilationFinished += OnCompileFinished;
                AssemblyReloadEvents.beforeAssemblyReload += FlushLog;
                Application.logMessageReceivedThreaded += OnLog;
                WriteOut("domain.json", "{\"loadedAt\":\"" + Now() + "\",\"unity\":\"" + Application.unityVersion + "\"}");
            }
            catch (Exception e)
            {
                Debug.LogError("[ClaudeBridge] init failed: " + e);
            }
        }

        // ------------------------------------------------------------------ loop
        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < _nextTick) return;
            _nextTick = EditorApplication.timeSinceStartup + 0.25;
            FlushLog();

            string[] files;
            try { files = Directory.GetFiles(Inbox, "*.json"); }
            catch { return; }
            if (files.Length == 0) return;
            Array.Sort(files, StringComparer.Ordinal);

            string file = files[0];
            Cmd c = null;
            string result;
            try
            {
                string text = File.ReadAllText(file);
                File.Delete(file);
                c = JsonUtility.FromJson<Cmd>(text);
                result = Execute(c);
            }
            catch (Exception e)
            {
                result = Err(e.GetType().Name + ": " + e.Message);
            }
            string id = c != null && !string.IsNullOrEmpty(c.id) ? c.id : Path.GetFileNameWithoutExtension(file);
            WriteOut(id + ".json", result);
        }

        static string Execute(Cmd c)
        {
            switch (c.cmd)
            {
                case "ping":
                    return State();
                case "refresh":
                    AssetDatabase.Refresh();
                    return "{\"ok\":true,\"compiling\":" + B(EditorApplication.isCompiling) + "}";
                case "menu":
                    return "{\"ok\":" + B(EditorApplication.ExecuteMenuItem(c.a)) + "}";
                case "invoke":
                    return Invoke(c.a, c.b, c.c);
                case "play":
                    if (!EditorApplication.isPlaying) EditorApplication.EnterPlaymode();
                    return "{\"ok\":true}";
                case "stop":
                    if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
                    return "{\"ok\":true}";
                case "shot":
                {
                    string path = Path.Combine(Shots, SafeName(c.a, "shot.png"));
                    if (File.Exists(path)) File.Delete(path);
                    if (!EditorApplication.isPlaying) return Err("shot needs play mode; use camshot");
                    ScreenCapture.CaptureScreenshot(path);
                    return "{\"ok\":true,\"file\":\"" + Esc(path) + "\"}";
                }
                case "camshot":
                {
                    int w = ParseInt(c.b, 960), h = ParseInt(c.c, 540);
                    return CamShot(Path.Combine(Shots, SafeName(c.a, "cam.jpg")), w, h);
                }
                case "clearlog":
                {
                    string p = Path.Combine(Outbox, "console.log");
                    if (File.Exists(p)) File.Delete(p);
                    return "{\"ok\":true}";
                }
                case "blender":
                    return RunBlender(c.a, c.b, c.id);
                case "cleanup":
                    return Cleanup(c.a);
                default:
                    return Err("unknown cmd: " + c.cmd);
            }
        }

        // ------------------------------------------------------------------ commands
        static string State()
        {
            return "{\"ok\":true,\"playing\":" + B(EditorApplication.isPlaying) +
                   ",\"compiling\":" + B(EditorApplication.isCompiling) +
                   ",\"paused\":" + B(EditorApplication.isPaused) +
                   ",\"focused\":" + B(UnityEditorInternal.InternalEditorUtility.isApplicationActive) +
                   ",\"scene\":\"" + Esc(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path) + "\"" +
                   ",\"target\":\"" + EditorUserBuildSettings.activeBuildTarget + "\"" +
                   ",\"time\":\"" + Now() + "\"}";
        }

        static string Invoke(string typeName, string method, string arg)
        {
            Type t = null;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                t = asm.GetType(typeName);
                if (t != null) break;
            }
            if (t == null) return Err("type not found: " + typeName);
            var mi = t.GetMethod(method, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (mi == null) return Err("method not found: " + method);
            try
            {
                object r = mi.GetParameters().Length == 0 ? mi.Invoke(null, null) : mi.Invoke(null, new object[] { arg });
                return "{\"ok\":true,\"result\":\"" + Esc(r != null ? r.ToString() : "") + "\"}";
            }
            catch (TargetInvocationException e)
            {
                return Err((e.InnerException ?? e).ToString());
            }
        }

        static string CamShot(string path, int w, int h)
        {
            var cam = Camera.main;
            if (cam == null) cam = UnityEngine.Object.FindFirstObjectByType<Camera>();
            if (cam == null) return Err("no camera in scene");
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(path, path.EndsWith(".png") ? tex.EncodeToPNG() : tex.EncodeToJPG(88));
            UnityEngine.Object.DestroyImmediate(tex);
            return "{\"ok\":true,\"file\":\"" + Esc(path) + "\"}";
        }

        static string FindBlender()
        {
            string baseDir = @"C:\Program Files\Blender Foundation";
            if (!Directory.Exists(baseDir)) return null;
            foreach (var d in Directory.GetDirectories(baseDir).OrderByDescending(x => x))
            {
                string exe = Path.Combine(d, "blender.exe");
                if (File.Exists(exe)) return exe;
            }
            return null;
        }

        // Runs Blender headless on a script that lives inside this project. Output goes to
        // outbox/blender_<id>.log and the exit code to outbox/blender_<id>.done.
        static string RunBlender(string script, string args, string id)
        {
            string exe = FindBlender();
            if (exe == null) return Err("blender.exe not found");
            string scriptPath = Path.GetFullPath(Path.Combine(ProjectRoot, script ?? ""));
            if (!scriptPath.StartsWith(ProjectRoot, StringComparison.OrdinalIgnoreCase) || !File.Exists(scriptPath))
                return Err("script not found inside project: " + script);
            args = args ?? "";
            if (!Regex.IsMatch(args, @"^[A-Za-z0-9_ ./\\:=,\-]*$")) return Err("unsupported characters in args");
            id = SafeName(id, "run");
            string log = Path.Combine(Outbox, "blender_" + id + ".log");
            string done = Path.Combine(Outbox, "blender_" + id + ".done");
            if (File.Exists(done)) File.Delete(done);
            string line = "/v:on /c \"\"" + exe + "\" -b --python-exit-code 1 -P \"" + scriptPath + "\" -- " + args +
                          " > \"" + log + "\" 2>&1 & echo !ERRORLEVEL! > \"" + done + "\"\"";
            var psi = new ProcessStartInfo("cmd.exe", line)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = ProjectRoot
            };
            Process.Start(psi);
            return "{\"ok\":true,\"log\":\"" + Esc(log) + "\"}";
        }

        // Deletes files inside ClaudeBridge/<sub> only (used to clear transfer archives and old shots).
        static string Cleanup(string sub)
        {
            sub = SafeName(sub, "transfer");
            string dir = Path.Combine(Root, sub);
            if (!Directory.Exists(dir)) return Err("no such folder");
            int n = 0;
            foreach (var f in Directory.GetFiles(dir)) { File.Delete(f); n++; }
            return "{\"ok\":true,\"deleted\":" + n + "}";
        }

        // ------------------------------------------------------------------ compile + log capture
        static void OnCompileStarted(object o)
        {
            CompileErrors.Clear();
            _warnings = 0;
            WriteOut("compile.json", "{\"status\":\"compiling\",\"at\":\"" + Now() + "\"}");
        }

        static void OnAssemblyCompiled(string asm, CompilerMessage[] msgs)
        {
            foreach (var m in msgs)
            {
                if (m.type == CompilerMessageType.Error) CompileErrors.Add(m.message);
                else _warnings++;
            }
        }

        static void OnCompileFinished(object o)
        {
            var sb = new StringBuilder();
            sb.Append("{\"status\":\"").Append(CompileErrors.Count == 0 ? "ok" : "failed").Append("\",\"at\":\"").Append(Now());
            sb.Append("\",\"errorCount\":").Append(CompileErrors.Count).Append(",\"warnings\":").Append(_warnings).Append(",\"errors\":[");
            for (int i = 0; i < CompileErrors.Count && i < 40; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append('"').Append(Esc(CompileErrors[i])).Append('"');
            }
            sb.Append("]}");
            WriteOut("compile.json", sb.ToString());
        }

        static void OnLog(string condition, string stack, LogType type)
        {
            lock (LogLock)
            {
                if (LogBuf.Length > 200000) return;
                LogBuf.Append('[').Append(type).Append("] ").Append(condition).Append('\n');
                if (type != LogType.Log && type != LogType.Warning && !string.IsNullOrEmpty(stack))
                {
                    var lines = stack.Split('\n');
                    for (int i = 0; i < lines.Length && i < 6; i++)
                        if (lines[i].Length > 0) LogBuf.Append("    ").Append(lines[i]).Append('\n');
                }
            }
        }

        static void FlushLog()
        {
            string s;
            lock (LogLock)
            {
                if (LogBuf.Length == 0) return;
                s = LogBuf.ToString();
                LogBuf.Clear();
            }
            try
            {
                string p = Path.Combine(Outbox, "console.log");
                if (File.Exists(p) && new FileInfo(p).Length > 400000) File.Delete(p);
                File.AppendAllText(p, s);
            }
            catch { }
        }

        // ------------------------------------------------------------------ helpers
        static void WriteOut(string name, string json)
        {
            try
            {
                string path = Path.Combine(Outbox, name);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ClaudeBridge] could not write " + name + ": " + e.Message);
            }
        }

        static string SafeName(string s, string fallback)
        {
            if (string.IsNullOrEmpty(s)) return fallback;
            s = Regex.Replace(s, @"[^A-Za-z0-9_.\-]", "_");
            return s.Contains("..") ? fallback : s;
        }

        static int ParseInt(string s, int fallback) { int v; return int.TryParse(s, out v) ? v : fallback; }
        static string B(bool b) { return b ? "true" : "false"; }
        static string Now() { return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"); }
        static string Err(string msg) { return "{\"ok\":false,\"error\":\"" + Esc(msg) + "\"}"; }

        static string Esc(string s)
        {
            if (s == null) return "";
            var sb = new StringBuilder(s.Length + 8);
            foreach (char ch in s)
            {
                switch (ch)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': break;
                    case '\t': sb.Append("  "); break;
                    default: sb.Append(ch < ' ' ? ' ' : ch); break;
                }
            }
            return sb.ToString();
        }
    }
}

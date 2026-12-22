using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LittleNinja.EditorTools
{
    /// <summary>Android / Google Play settings and builds. Menu: Little Ninja > ...</summary>
    public static class AndroidBuild
    {
        public const string PackageName = "com.mn7studios.littleninja";   // permanent after the first Play upload: confirm before release

        [MenuItem("Little Ninja/Configure Android")]
        public static string Configure()
        {
            PlayerSettings.companyName = "MN7 Studios";
            PlayerSettings.productName = "Little Ninja: The Vanishing";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;        // Google Play requirement for new apps
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.runInBackground = true;
            AssetDatabase.SaveAssets();
            return "configured " + PackageName + " IL2CPP ARM64 target API 36, landscape";
        }

        [MenuItem("Little Ninja/Build Android APK (phone test)")]
        public static string BuildApk() { return Build(false); }

        [MenuItem("Little Ninja/Build Android AAB (Google Play)")]
        public static string BuildAab() { return Build(true); }

        /// <summary>What the build is made of, biggest first: ClaudeBridge/outbox/build_sizes.txt.</summary>
        static void Sizes(BuildReport report, string headline)
        {
            var sb = new System.Text.StringBuilder(headline + "\n");
            var byType = new System.Collections.Generic.Dictionary<string, ulong>();
            var byAsset = new System.Collections.Generic.Dictionary<string, ulong>();
            foreach (var pa in report.packedAssets)
                foreach (var c in pa.contents)
                {
                    string t = c.type != null ? c.type.Name : "?";
                    ulong v; byType.TryGetValue(t, out v); byType[t] = v + c.packedSize;
                    string path = string.IsNullOrEmpty(c.sourceAssetPath) ? "(built-in)" : c.sourceAssetPath;
                    byAsset.TryGetValue(path, out v); byAsset[path] = v + c.packedSize;
                }
            sb.Append("\n-- by kind (KB, before the package is compressed)\n");
            foreach (var kv in byType.OrderByDescending(k => k.Value).Take(14)) sb.Append((kv.Value / 1024).ToString().PadLeft(8)).Append("  ").Append(kv.Key).Append('\n');
            sb.Append("\n-- biggest assets (KB)\n");
            foreach (var kv in byAsset.OrderByDescending(k => k.Value).Take(60)) sb.Append((kv.Value / 1024).ToString().PadLeft(8)).Append("  ").Append(kv.Key).Append('\n');
            sb.Append("\n-- biggest files (KB)\n");
            foreach (var f in report.GetFiles().OrderByDescending(f => f.size).Take(30)) sb.Append((f.size / 1024).ToString().PadLeft(8)).Append("  ").Append(f.role).Append("  ").Append(f.path).Append('\n');
            System.IO.File.WriteAllText("ClaudeBridge/outbox/build_sizes.txt", sb.ToString());
        }

        static string Build(bool appBundle)
        {
            Configure();
            EditorUserBuildSettings.buildAppBundle = appBundle;
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = "Builds/Android/LittleNinja." + (appBundle ? "aab" : "apk"),
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            string msg = "build " + s.result + ": errors=" + s.totalErrors + " size=" + (s.totalSize / 1048576) + "MB time=" + (int)s.totalTime.TotalSeconds + "s -> " + options.locationPathName;
            Debug.Log("[AndroidBuild] " + msg);
            try { Sizes(report, msg); } catch (System.Exception e) { Debug.LogWarning("[AndroidBuild] size report: " + e.Message); }
            return msg;
        }
    }
}

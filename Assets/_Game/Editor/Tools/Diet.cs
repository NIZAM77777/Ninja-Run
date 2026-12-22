using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace LittleNinja.EditorTools
{
    /// <summary>
    /// Keeps the phone build small. Settings only: strips unused code, drops the Unity splash picture, and gives
    /// the renderer a copy of its post-processing data without the film-grain and SMAA textures the game never uses
    /// (bloom, tone mapping and vignette stay exactly as they were). Texture, sound and model compression live in
    /// ProjectSetup's import rules.
    /// </summary>
    public static class Diet
    {
        [MenuItem("Little Ninja/Shrink the build (apply settings)")]
        public static string Apply()
        {
            var sb = new System.Text.StringBuilder();
            var t = NamedBuildTarget.Android;
            // High: only code the game can reach is kept. The game reads input through Unity's built-in input and finds nothing by
            // reflection, so there is nothing for the stripper to cut by mistake.
            PlayerSettings.SetManagedStrippingLevel(t, ManagedStrippingLevel.High);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetIl2CppCodeGeneration(t, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.SetIl2CppCompilerConfiguration(t, Il2CppCompilerConfiguration.Release);
            PlayerSettings.stripUnusedMeshComponents = true;
            PlayerSettings.Android.minifyRelease = true;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            sb.Append("code stripping high, IL2CPP for size, no splash; ");

            // post-processing data without the textures of effects that are switched off
            const string slimPath = "Assets/Settings/SlimPostProcessData.asset";
            Object slim = AssetDatabase.LoadMainAssetAtPath(slimPath);
            foreach (string guid in AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/Settings" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadMainAssetAtPath(path);
                if (asset == null) continue;
                var so = new SerializedObject(asset);
                var pp = so.FindProperty("postProcessData");
                if (pp != null && path != slimPath)
                {
                    if (slim == null && pp.objectReferenceValue != null)
                    {
                        AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(pp.objectReferenceValue), slimPath);
                        slim = AssetDatabase.LoadMainAssetAtPath(slimPath);
                        var ss = new SerializedObject(slim);
                        foreach (string arr in new[] { "textures.filmGrainTex", "textures.blueNoise16LTex" }) { var p = ss.FindProperty(arr); if (p != null) p.ClearArray(); }
                        foreach (string one in new[] { "textures.smaaAreaTex", "textures.smaaSearchTex" }) { var p = ss.FindProperty(one); if (p != null) p.objectReferenceValue = null; }
                        ss.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(slim);
                        sb.Append("slim post-processing data made; ");
                    }
                    if (slim != null && pp.objectReferenceValue != slim) { pp.objectReferenceValue = slim; so.ApplyModifiedPropertiesWithoutUndo(); sb.Append(System.IO.Path.GetFileNameWithoutExtension(path)).Append(" uses it; "); }
                }
                // the game draws everything unlit: no shadows, no extra lights, full-resolution picture
                bool changed = false;
                changed |= Set(so, "m_MainLightShadowsSupported", false);
                changed |= Set(so, "m_AdditionalLightShadowsSupported", false);
                changed |= Set(so, "m_SoftShadowsSupported", false);
                var lights = so.FindProperty("m_AdditionalLightsRenderingMode");
                if (lights != null && lights.intValue != 0) { lights.intValue = 0; changed = true; }
                var scale = so.FindProperty("m_RenderScale");
                if (scale != null && scale.floatValue < 0.999f) { scale.floatValue = 1f; changed = true; }
                if (changed) { so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(asset); sb.Append(System.IO.Path.GetFileNameWithoutExtension(path)).Append(" trimmed; "); }
            }
            // nothing in the game mirrors the sky, so the scene keeps the smallest sky-reflection picture Unity allows
            if (RenderSettings.defaultReflectionResolution != 16)
            {
                var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
                RenderSettings.defaultReflectionResolution = 16;
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
                sb.Append("sky reflection at 16 px; ");
            }
            AssetDatabase.SaveAssets();
            return sb.ToString();
        }

        static bool Set(SerializedObject so, string name, bool value)
        {
            var p = so.FindProperty(name);
            if (p == null || p.propertyType != SerializedPropertyType.Boolean || p.boolValue == value) return false;
            p.boolValue = value;
            return true;
        }

        /// <summary>What every picture in the game is on the current build target: size and format (written to ClaudeBridge/outbox/textures.txt).</summary>
        public static string Textures()
        {
            var sb = new System.Text.StringBuilder();
            long total = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Game" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (t == null) continue;
                long bytes = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t);
                total += bytes;
                sb.Append((bytes / 1024).ToString().PadLeft(7)).Append(" KB  ").Append(t.width).Append('x').Append(t.height).Append(' ').Append(t.format).Append(t.mipmapCount > 1 ? " mips  " : "  ").Append(path).Append('\n');
            }
            System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "ClaudeBridge", "outbox", "textures.txt"), sb.ToString());
            return "textures in memory: " + (total / 1024 / 1024) + " MB";
        }

        /// <summary>Re-import pictures, sounds and models so the size rules in ProjectSetup take effect.</summary>
        [MenuItem("Little Ninja/Shrink the build (re-import art and sound)")]
        public static string Reimport()
        {
            int n = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D t:AudioClip t:Model", new[] { "Assets/_Game" }))
            {
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
                n++;
            }
            return "re-imported " + n + " assets";
        }
    }
}

using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace LittleNinja.EditorTools
{
    /// <summary>One-click project configuration: physics layers, background running, base materials.</summary>
    public static class ProjectSetup
    {
        [MenuItem("Little Ninja/Setup Project")]
        public static string Run()
        {
            var sb = new StringBuilder();

            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            string[] names = { "Ground", "OneWay", "Player", "Enemy", "Trigger" };
            for (int i = 0; i < names.Length; i++)
            {
                var p = layers.GetArrayElementAtIndex(6 + i);
                if (p.stringValue != names[i]) { p.stringValue = names[i]; sb.Append("layer ").Append(6 + i).Append('=').Append(names[i]).Append("; "); }
            }
            tagManager.ApplyModifiedProperties();

            if (!PlayerSettings.runInBackground) { PlayerSettings.runInBackground = true; sb.Append("runInBackground on; "); }

            Directory.CreateDirectory("Assets/_Game/Resources/Mat");
            AssetDatabase.Refresh();
            sb.Append(MakeMat("Assets/_Game/Resources/Mat/Unlit.mat", "Universal Render Pipeline/Unlit"));
            sb.Append(MakeMat("Assets/_Game/Resources/Mat/Sprite.mat", "Sprites/Default"));
            sb.Append(MakeMat("Assets/_Game/Resources/Mat/Rim.mat", "LittleNinja/Rim"));
            sb.Append(MakeMat("Assets/_Game/Resources/Mat/Prop.mat", "LittleNinja/Prop"));
            sb.Append(MakeMat("Assets/_Game/Resources/Mat/Painted.mat", "LittleNinja/Painted"));
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Game" }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets();
            return sb.Length == 0 ? "nothing to change" : sb.ToString();
        }

        /// <summary>Import rules for our own models: clean axes, no cameras, lights, animation or auto-made materials.</summary>
        class ModelRules : AssetPostprocessor
        {
            /// <summary>Paintings: keep their exact size, no mip blur, and let them repeat mirror-image along a level.</summary>
            void OnPreprocessTexture()
            {
                if (assetPath.Contains("/_Game/Resources/UI/"))
                {
                    // menu art: exact size, no mip blur; buttons keep their soft edges uncompressed
                    var ui = (TextureImporter)assetImporter;
                    ui.textureType = TextureImporterType.Default;
                    ui.npotScale = TextureImporterNPOTScale.None;
                    ui.mipmapEnabled = false;
                    ui.wrapMode = TextureWrapMode.Clamp;
                    ui.filterMode = FilterMode.Bilinear;
                    ui.maxTextureSize = 2048;
                    ui.sRGBTexture = true;
                    bool png = assetPath.EndsWith(".png");
                    ui.alphaSource = png ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
                    ui.alphaIsTransparency = png;
                    ui.textureCompression = TextureImporterCompression.CompressedHQ;
                    Phone(ui, png ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6, 2048);
                    return;
                }
                if (assetPath.Contains("/_Game/Art/Sprites/"))
                {
                    // scenery pictures rendered in Blender: keep their soft edges, shrink cleanly with distance.
                    // Stored at power-of-two sizes: at their own odd sizes Unity keeps pictures with mip levels uncompressed,
                    // ten times the storage. The cards stretch the picture back to its true shape.
                    var sp = (TextureImporter)assetImporter;
                    sp.textureType = TextureImporterType.Default;
                    sp.npotScale = TextureImporterNPOTScale.ToNearest;
                    sp.mipmapEnabled = true;
                    sp.wrapMode = TextureWrapMode.Clamp;
                    sp.filterMode = FilterMode.Bilinear;
                    sp.maxTextureSize = 2048;
                    sp.sRGBTexture = true;
                    sp.alphaSource = TextureImporterAlphaSource.FromInput;
                    sp.alphaIsTransparency = true;
                    sp.textureCompression = TextureImporterCompression.CompressedHQ;
                    Phone(sp, TextureImporterFormat.ASTC_6x6, 1024);
                    return;
                }
                if (!assetPath.Contains("/_Game/Resources/Art/")) return;
                var ti = (TextureImporter)assetImporter;
                ti.textureType = TextureImporterType.Default;
                ti.npotScale = TextureImporterNPOTScale.None;
                ti.mipmapEnabled = false;
                ti.wrapMode = TextureWrapMode.Mirror;
                ti.filterMode = FilterMode.Bilinear;
                ti.maxTextureSize = 2048;
                ti.sRGBTexture = true;
                ti.alphaSource = TextureImporterAlphaSource.None;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                Phone(ti, TextureImporterFormat.ASTC_6x6, 2048);
            }

            /// <summary>On the phone: ASTC blocks of the given size. Bigger blocks are smaller files and slightly softer pictures.</summary>
            static void Phone(TextureImporter ti, TextureImporterFormat format, int maxSize)
            {
                var a = ti.GetPlatformTextureSettings("Android");
                a.overridden = true; a.format = format; a.maxTextureSize = maxSize; a.compressionQuality = 100;
                ti.SetPlatformTextureSettings(a);
            }

            /// <summary>Sound: everything mono Vorbis. Music and ambience stream from storage; effects are small and unpacked once.</summary>
            void OnPreprocessAudio()
            {
                if (!assetPath.Contains("/_Game/Resources/Audio/")) return;
                var ai = (AudioImporter)assetImporter;
                bool longClip = assetPath.Contains("/Music/") || assetPath.Contains("/Ambience/");
                ai.forceToMono = true;
                var st = ai.defaultSampleSettings;
                st.compressionFormat = AudioCompressionFormat.Vorbis;
                st.quality = longClip ? 0.34f : 0.42f;
                st.loadType = longClip ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                st.sampleRateSetting = longClip ? AudioSampleRateSetting.PreserveSampleRate : AudioSampleRateSetting.OverrideSampleRate;
                st.sampleRateOverride = 32000;
                ai.defaultSampleSettings = st;
            }

            void OnPreprocessModel()
            {
                if (!assetPath.Contains("/_Game/")) return;
                var mi = (ModelImporter)assetImporter;
                mi.bakeAxisConversion = true;
                mi.importAnimation = false;
                mi.importCameras = false;
                mi.importLights = false;
                mi.animationType = ModelImporterAnimationType.None;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                if (assetPath.Contains("/_Game/Models/"))
                {
                    // props and weapons: colours are painted on the vertices, nothing else is needed
                    mi.isReadable = false;
                    mi.importTangents = ModelImporterTangents.None;
                    mi.importNormals = ModelImporterNormals.Import;
                    mi.importBlendShapes = false;
                    mi.meshCompression = ModelImporterMeshCompression.Off;
                }
            }
        }

        static string MakeMat(string path, string shaderName)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return "";
            var sh = Shader.Find(shaderName);
            if (sh == null) return "MISSING SHADER " + shaderName + "; ";
            AssetDatabase.CreateAsset(new Material(sh), path);
            return "created " + Path.GetFileName(path) + "; ";
        }
    }
}

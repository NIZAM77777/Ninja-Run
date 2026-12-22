using System;
using System.Reflection;
using UnityEditor;

namespace LittleNinja.EditorTools
{
    /// <summary>Keeps the editor's Game view on a landscape phone size (the Android switch defaults it to portrait).</summary>
    public static class GameViewTools
    {
        [MenuItem("Little Ninja/Game View/1920x1080 (16:9)")]
        public static string SetLandscape() { return SetSize("1920x1080"); }

        [MenuItem("Little Ninja/Game View/2400x1080 (20:9 phone)")]
        public static string SetPhone() { return SetSize("2400x1080"); }

        /// <summary>Select a fixed Game view resolution written as "WIDTHxHEIGHT", adding it to the list if needed.</summary>
        public static string SetSize(string arg)
        {
            try
            {
                var parts = (arg ?? "1920x1080").ToLowerInvariant().Split('x');
                int wantW = int.Parse(parts[0]), wantH = int.Parse(parts[1]);
                var asm = typeof(Editor).Assembly;
                var sizesType = asm.GetType("UnityEditor.GameViewSizes");
                var instance = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
                var groupType = sizesType.GetProperty("currentGroupType").GetValue(instance);
                var group = sizesType.GetMethod("GetGroup").Invoke(instance, new[] { groupType });
                var gt = group.GetType();
                int total = (int)gt.GetMethod("GetTotalCount").Invoke(group, null);
                int index = -1;
                for (int i = 0; i < total; i++)
                {
                    var size = gt.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
                    int w = (int)size.GetType().GetProperty("width").GetValue(size), h = (int)size.GetType().GetProperty("height").GetValue(size);
                    if (w == wantW && h == wantH) { index = i; break; }
                }
                if (index < 0)
                {
                    var sizeType = asm.GetType("UnityEditor.GameViewSize");
                    var kind = Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
                    var custom = Activator.CreateInstance(sizeType, kind, wantW, wantH, "Landscape " + wantW + "x" + wantH);
                    gt.GetMethod("AddCustomSize").Invoke(group, new[] { custom });
                    index = total;
                }
                var viewType = asm.GetType("UnityEditor.GameView");
                var view = EditorWindow.GetWindow(viewType, false, null, false);
                viewType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(view, index);
                view.Repaint();
                return "game view set to " + wantW + "x" + wantH + " (index " + index + ")";
            }
            catch (Exception e)
            {
                return "could not set game view size: " + e.Message;
            }
        }
    }
}

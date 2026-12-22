using UnityEditor;
using UnityEngine;

namespace LittleNinja.EditorTools
{
    /// <summary>Menu shortcuts for testing the story without playing it all through.</summary>
    public static class ProgressTools
    {
        [MenuItem("Little Ninja/Progress/Reset to a new game")]
        public static string Reset() { Progress.ResetAll(); return "progress reset: stage 1-1, 0 coins, no training, classic skin"; }

        [MenuItem("Little Ninja/Progress/Open every stage (testing)")]
        public static string Unlock() { return Set("9 1 25000 200 3"); }

        /// <summary>
        /// Set the saved state exactly: "world stage coins diamonds stars". Every stage before world-stage counts as cleared
        /// with that many stars (1 to 3); that one and the rest are not. "9 1 ..." clears everything.
        /// </summary>
        public static string Set(string state)
        {
            var v = state.Split(' ');
            if (v.Length < 5) return "need five numbers: world stage coins diamonds stars";
            int world = int.Parse(v[0]), stage = int.Parse(v[1]);
            if (world > Progress.LevelCount) { Progress.ClearUpTo(Progress.LevelCount, Progress.StagesPerWorld, int.Parse(v[4])); Progress.SetStageStars(Progress.LevelCount, Progress.StagesPerWorld, int.Parse(v[4])); }
            else Progress.ClearUpTo(world, stage, int.Parse(v[4]));
            PlayerPrefs.SetInt("p.coins", int.Parse(v[2])); PlayerPrefs.SetInt("p.gems", int.Parse(v[3]));
            PlayerPrefs.Save();
            return Get();
        }

        /// <summary>Training levels: "fist sword throw health", e.g. "3 0 2 1".</summary>
        public static string Train(string levels)
        {
            var v = levels.Split(' ');
            for (int i = 0; i < Upgrades.All.Length && i < v.Length; i++) Upgrades.SetLevel(i, int.Parse(v[i]));
            return Get();
        }

        /// <summary>Where the save stands.</summary>
        public static string Get()
        {
            int w = Progress.Unlocked;
            string up = "";
            for (int i = 0; i < Upgrades.All.Length; i++) up += (i > 0 ? " " : "") + Upgrades.Level(i);
            return "world " + w + " stage " + Progress.NextStage(w) + ", stars " + Progress.TotalStars + ", coins " + Progress.Coins + ", diamonds " + Progress.Diamonds + ", training " + up;
        }

        /// <summary>Set the purse to an exact figure (used to put it back after automated play-tests).</summary>
        public static string SetCoins(string amount)
        {
            int n;
            if (!int.TryParse(amount, out n)) return "not a number";
            Progress.Coins = n; Progress.Save();
            return "coins = " + Progress.Coins;
        }
            /// <summary>Size of a prefab under Resources along its own axes, e.g. "Weapons/Sword_Training". For checking which way a model faces.</summary>
        public static string Measure(string path)
        {
            var prefab = Resources.Load<GameObject>(path);
            if (prefab == null) return "no prefab " + path;
            var go = Object.Instantiate(prefab);
            go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
            var rends = go.GetComponentsInChildren<Renderer>();
            string r = "";
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                foreach (var x in rends) b.Encapsulate(x.bounds);
                r = "size " + b.size.ToString("F3") + " centre " + b.center.ToString("F3");
                foreach (var x in rends) r += " | " + x.name + " " + x.bounds.size.ToString("F3");
            }
            Object.DestroyImmediate(go);
            return r;
        }
    }
}

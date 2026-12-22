using UnityEngine;

namespace LittleNinja
{
    /// <summary>One colourway of the hero model.</summary>
    public class Skin
    {
        public string name; public int price;
        public Color body, rim, scarf, eye;
    }

    /// <summary>The seven hero skins sold in the store. Same Blender model, different body, glow and scarf colours.</summary>
    public static class Skins
    {
        public static readonly Skin[] All =
        {
            new Skin { name = "CLASSIC", price = 0,    body = new Color(0.035f, 0.035f, 0.045f), rim = new Color(0.42f, 0.50f, 0.70f), scarf = new Color(0.86f, 0.09f, 0.12f), eye = Color.white },
            new Skin { name = "SHADOW",  price = 2000, body = new Color(0.05f, 0.03f, 0.09f),    rim = new Color(0.74f, 0.32f, 1.00f), scarf = new Color(0.62f, 0.22f, 0.95f), eye = new Color(0.96f, 0.86f, 1f) },
            new Skin { name = "INFERNO", price = 3000, body = new Color(0.11f, 0.035f, 0.02f),   rim = new Color(1.00f, 0.46f, 0.08f), scarf = new Color(1.00f, 0.42f, 0.05f), eye = new Color(1f, 0.90f, 0.6f) },
            new Skin { name = "FROST",   price = 3000, body = new Color(0.84f, 0.90f, 0.98f),    rim = new Color(0.45f, 0.75f, 1.00f), scarf = new Color(0.12f, 0.42f, 0.95f), eye = new Color(0.05f, 0.20f, 0.55f) },
            new Skin { name = "JADE",    price = 4000, body = new Color(0.03f, 0.09f, 0.06f),    rim = new Color(0.25f, 0.95f, 0.55f), scarf = new Color(0.10f, 0.80f, 0.42f), eye = new Color(0.85f, 1f, 0.9f) },
            new Skin { name = "STORM",   price = 4000, body = new Color(0.03f, 0.06f, 0.10f),    rim = new Color(0.20f, 0.85f, 1.00f), scarf = new Color(0.05f, 0.75f, 0.95f), eye = Color.white },
            new Skin { name = "GOLD",    price = 5000, body = new Color(0.06f, 0.045f, 0.02f),   rim = new Color(1.00f, 0.80f, 0.25f), scarf = new Color(1.00f, 0.78f, 0.12f), eye = new Color(1f, 0.95f, 0.7f) },
        };

        public static RigSpec Spec(int skin, float scale = 1f)
        {
            var k = All[Mathf.Clamp(skin, 0, All.Length - 1)];
            var s = RigSpec.StickNinja();
            s.body = k.body; s.rim = k.rim; s.accent = k.scarf; s.eye = k.eye; s.scale = scale;
            return s;
        }

        /// <summary>The hero as he is in a given region: the chosen skin, and a little taller every region (he grows with the story).</summary>
        public static RigSpec Hero(int level) { return Spec(Progress.Skin, 1f + 0.036f * (Mathf.Clamp(level, 1, Progress.LevelCount) - 1)); }
    }

    /// <summary>
    /// Saved progress. Each of the eight worlds has twenty stages; every stage keeps its best result (0 to 3 stars).
    /// A stage opens when the one before it has been cleared; a world opens when the world before it holds thirty stars.
    /// </summary>
    public static class Progress
    {
        public const int LevelCount = 8, StagesPerWorld = 20, StarsToOpen = 30;
        /// <summary>The world in which he first carries the Training Sword, and the one from which he carries the Shadow Sword.</summary>
        public const int SwordFrom = 2, ShadowFrom = 5;
        const int Total = LevelCount * StagesPerWorld;

        static char[] _stars;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _stars = null; }

        static char[] StarMap
        {
            get
            {
                if (_stars != null) return _stars;
                string s = PlayerPrefs.GetString("p.stage", "");
                _stars = new char[Total];
                for (int i = 0; i < Total; i++) _stars[i] = i < s.Length && s[i] >= '0' && s[i] <= '3' ? s[i] : '0';
                return _stars;
            }
        }

        /// <summary>
        /// Saves from before the stages existed: the old world progress cannot be carried over, and coins were worth far
        /// less then (an enemy paid three times as much), so the purse is scaled to match. Skins and diamonds are kept.
        /// </summary>
        public static void Migrate()
        {
            if (PlayerPrefs.GetInt("p.ver", 0) >= 2) return;
            if (PlayerPrefs.HasKey("p.unlocked") || PlayerPrefs.HasKey("p.stars")) Coins = Mathf.Min(3000, Mathf.RoundToInt(Coins * 0.3f));
            PlayerPrefs.DeleteKey("p.unlocked"); PlayerPrefs.DeleteKey("p.stars"); PlayerPrefs.DeleteKey("p.finished");
            PlayerPrefs.SetInt("p.ver", 2);
            PlayerPrefs.Save();
        }

        static int Index(int world, int stage) { return (Mathf.Clamp(world, 1, LevelCount) - 1) * StagesPerWorld + Mathf.Clamp(stage, 1, StagesPerWorld) - 1; }

        /// <summary>Best result on a stage, 0 (not cleared) to 3 stars.</summary>
        public static int StageStars(int world, int stage) { return StarMap[Index(world, stage)] - '0'; }

        /// <summary>Record a result; returns how many stars are new.</summary>
        public static int SetStageStars(int world, int stage, int stars)
        {
            int old = StageStars(world, stage);
            stars = Mathf.Clamp(stars, 0, 3);
            if (stars <= old) return 0;
            StarMap[Index(world, stage)] = (char)('0' + stars);
            PlayerPrefs.SetString("p.stage", new string(_stars));
            PlayerPrefs.Save();
            return stars - old;
        }

        /// <summary>Stars held in a world, out of sixty.</summary>
        public static int WorldStars(int world)
        {
            int n = 0;
            for (int s = 1; s <= StagesPerWorld; s++) n += StageStars(world, s);
            return n;
        }

        public static int TotalStars { get { int n = 0; for (int w = 1; w <= LevelCount; w++) n += WorldStars(w); return n; } }

        /// <summary>How many stages of a world have been cleared.</summary>
        public static int StagesCleared(int world)
        {
            int n = 0;
            for (int s = 1; s <= StagesPerWorld; s++) if (StageStars(world, s) > 0) n++;
            return n;
        }

        public static bool WorldOpen(int world) { return world <= 1 || (world <= LevelCount && WorldOpen(world - 1) && WorldStars(world - 1) >= StarsToOpen); }
        public static bool StageOpen(int world, int stage) { return WorldOpen(world) && (stage <= 1 || StageStars(world, stage - 1) > 0); }

        /// <summary>The stage to play next in a world: the first one not cleared yet (the last one if all are).</summary>
        public static int NextStage(int world)
        {
            for (int s = 1; s <= StagesPerWorld; s++) if (StageStars(world, s) == 0) return s;
            return StagesPerWorld;
        }

        /// <summary>The furthest world that is open.</summary>
        public static int Unlocked
        {
            get { int w = 1; while (w < LevelCount && WorldOpen(w + 1)) w++; return w; }
        }

        public static bool Finished
        {
            get { return PlayerPrefs.GetInt("p.finished", 0) != 0; }
            set { PlayerPrefs.SetInt("p.finished", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static int Coins
        {
            get { return PlayerPrefs.GetInt("p.coins", 0); }
            set { PlayerPrefs.SetInt("p.coins", Mathf.Max(0, value)); }
        }

        /// <summary>The second currency: found on bosses and for three-star stages, bought in the store, earned by watching an advert.</summary>
        public static int Diamonds
        {
            get { return PlayerPrefs.GetInt("p.gems", 0); }
            set { PlayerPrefs.SetInt("p.gems", Mathf.Max(0, value)); }
        }

        public static void AddDiamonds(int n) { Diamonds += n; PlayerPrefs.Save(); }

        public static bool SpendDiamonds(int n)
        {
            if (Diamonds < n) return false;
            Diamonds -= n; PlayerPrefs.Save();
            return true;
        }

        public static int Skin
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt("p.skin", 0), 0, Skins.All.Length - 1); }
            set { PlayerPrefs.SetInt("p.skin", value); PlayerPrefs.Save(); }
        }

        public static bool Owns(int skin) { return skin == 0 || (PlayerPrefs.GetInt("p.skins", 1) & (1 << skin)) != 0; }

        public static bool Buy(int skin)
        {
            if (Owns(skin)) return true;
            int price = Skins.All[skin].price;
            if (Coins < price) return false;
            Coins -= price;
            PlayerPrefs.SetInt("p.skins", PlayerPrefs.GetInt("p.skins", 1) | (1 << skin));
            PlayerPrefs.Save();
            return true;
        }

        public static void AddCoins(int n) { Coins += n; }

        /// <summary>Back to a fresh game: first stage, no coins, no upgrades, classic skin only.</summary>
        public static void ResetAll()
        {
            foreach (string k in new[] { "p.unlocked", "p.finished", "p.coins", "p.skin", "p.skins", "p.gems", "p.stars", "p.stage" }) PlayerPrefs.DeleteKey(k);
            for (int i = 0; i < Upgrades.All.Length; i++) PlayerPrefs.DeleteKey("p.up" + i);
            _stars = null;
            PlayerPrefs.Save();
        }

        /// <summary>For testing: clear every stage up to (not including) world/stage with the given stars.</summary>
        public static void ClearUpTo(int world, int stage, int stars)
        {
            var m = StarMap;
            int upTo = Index(world, stage);
            for (int i = 0; i < Total; i++) m[i] = i < upTo ? (char)('0' + Mathf.Clamp(stars, 1, 3)) : '0';
            PlayerPrefs.SetString("p.stage", new string(m));
            PlayerPrefs.Save();
        }

        public static void Save() { PlayerPrefs.Save(); }
    }

    /// <summary>One thing the hero can train in the dojo.</summary>
    public class Upgrade
    {
        public string name, what;
        public int[] cost;
        public System.Func<int, string> show;        // what a level is worth, in words
        public int Max { get { return cost.Length; } }
    }

    /// <summary>
    /// Training bought with coins, one level at a time. He starts weaker than he will be: fists and blade grow stronger,
    /// the sword is ready to throw again sooner, and he can take more.
    /// </summary>
    public static class Upgrades
    {
        public const int Fist = 0, Sword = 1, Throw = 2, Health = 3;

        static readonly int[] Ten = { 150, 300, 500, 750, 1050, 1400, 1800, 2300, 2900, 3600 };
        static readonly int[] Eight = { 200, 400, 650, 950, 1300, 1700, 2200, 2800 };

        public static readonly Upgrade[] All =
        {
            new Upgrade { name = "FIST POWER", what = "Punches, kicks and throws hit harder.", cost = Ten, show = l => Mathf.RoundToInt(FistAt(l) * 100f) + "%" },
            new Upgrade { name = "SWORD POWER", what = "Every cut, thrust and thrown blade bites deeper.", cost = Ten, show = l => Mathf.RoundToInt(SwordAt(l) * 100f) + "%" },
            new Upgrade { name = "THROW RECHARGE", what = "Less waiting before the next throw.", cost = Eight, show = l => RechargeAt(l).ToString("0.0") + " s" },
            new Upgrade { name = "HEALTH", what = "He can take more before he falls.", cost = Ten, show = l => Mathf.RoundToInt(HealthAt(l)).ToString() },
        };

        static float FistAt(int l) { return 0.80f + 0.08f * l; }
        static float SwordAt(int l) { return 0.85f + 0.075f * l; }
        static float RechargeAt(int l) { return 6f - 0.55f * l; }
        static float HealthAt(int l) { return 100f + 10f * l; }

        public static int Level(int id) { return Mathf.Clamp(PlayerPrefs.GetInt("p.up" + id, 0), 0, All[id].Max); }
        public static void SetLevel(int id, int level) { PlayerPrefs.SetInt("p.up" + id, Mathf.Clamp(level, 0, All[id].Max)); PlayerPrefs.Save(); }
        /// <summary>Price of the next level, or -1 when there is none.</summary>
        public static int Cost(int id) { int l = Level(id); return l < All[id].Max ? All[id].cost[l] : -1; }

        public static bool Buy(int id)
        {
            int c = Cost(id);
            if (c < 0 || Progress.Coins < c) return false;
            Progress.Coins -= c;
            SetLevel(id, Level(id) + 1);
            return true;
        }

        public static float FistPower { get { return FistAt(Level(Fist)); } }
        public static float SwordPower { get { return SwordAt(Level(Sword)); } }
        /// <summary>Seconds from the sword coming back to his hand until it can be thrown again.</summary>
        public static float ThrowRecharge { get { return RechargeAt(Level(Throw)); } }
        public static float MaxHealth { get { return HealthAt(Level(Health)); } }
    }
}

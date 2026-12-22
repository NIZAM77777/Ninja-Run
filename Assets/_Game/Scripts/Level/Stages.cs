using UnityEngine;

namespace LittleNinja
{
    /// <summary>How strong the enemies of a stage are, next to the same enemies on the very first stage.</summary>
    public struct Might
    {
        public float hp, damage;        // multipliers
        public float tempo;             // 0 to 1: how quick they are to strike, to recover and to raise a guard
        public static readonly Might Base = new Might { hp = 1f, damage = 1f, tempo = 0f };
    }

    /// <summary>
    /// The road: eight worlds of twenty stages. Each stage is laid out from its world's pieces by a seed of its own, and
    /// each asks a little more than the one before: a longer way to the gate, more enemies and tougher kinds, more traps,
    /// more gaps to cross. The gate at the end stays barred until every enemy of the stage is down. The twentieth stage
    /// of a world ends at that world's boss.
    /// </summary>
    public static class Stages
    {
        public const int PerWorld = Progress.StagesPerWorld;

        /// <summary>0 on the first stage of a world, 1 on the last.</summary>
        public static float Ramp(int stage) { return (Mathf.Clamp(stage, 1, PerWorld) - 1) / (PerWorld - 1f); }

        public static Might Power(int world, int stage)
        {
            float u = Ramp(stage);
            int w = Mathf.Clamp(world, 1, Progress.LevelCount) - 1;
            return new Might
            {
                hp = (1f + 0.5f * u) * (1f + 0.22f * w),
                damage = (1f + 0.3f * u) * (1f + 0.12f * w),
                tempo = Mathf.Clamp01((w * PerWorld + stage - 1) / (Progress.LevelCount * PerWorld - 1f) * 0.8f + u * 0.2f),
            };
        }

        static readonly EnemyKind G = EnemyKind.Grunt, S = EnemyKind.Swordsman, B = EnemyKind.Brute, A = EnemyKind.Assassin;

        // who walks each world: early stages, middle stages, late stages
        static readonly EnemyKind[][][] Mix =
        {
            new[] { new[] { G },       new[] { G, G, A },    new[] { G, A, G, A } },
            new[] { new[] { G, A },    new[] { G, S, A },    new[] { S, A, G, B } },
            new[] { new[] { G, S },    new[] { G, S, B },    new[] { S, B, A, S } },
            new[] { new[] { S, G },    new[] { S, A, S, G }, new[] { S, B, A, S } },
            new[] { new[] { S, A },    new[] { S, A, B },    new[] { S, A, B, A } },
            new[] { new[] { S, B },    new[] { S, B, A, S }, new[] { B, S, A, B } },
            new[] { new[] { A, S },    new[] { A, S, B },    new[] { A, S, B, A, S } },
            new[] { new[] { S, A, B }, new[] { S, A, B, S }, new[] { S, B, A, B, A } },
        };

        static readonly EnemyKind[] Bosses =
        {
            EnemyKind.StreetBoss, EnemyKind.Stalker, EnemyKind.Guardian, EnemyKind.SandBlade,
            EnemyKind.FrostGiant, EnemyKind.ForgeMaster, EnemyKind.SkyWarden, EnemyKind.Masked,
        };

        public static EnemyKind Boss(int world) { return Bosses[Mathf.Clamp(world, 1, Bosses.Length) - 1]; }
        public static bool IsBoss(int stage) { return stage >= PerWorld; }
        public static string Label(int world, int stage) { return world + "-" + stage; }

        /// <summary>Everything the builder needs to lay out one stage.</summary>
        public static LevelDef Def(int world, int stage)
        {
            world = Mathf.Clamp(world, 1, Progress.LevelCount); stage = Mathf.Clamp(stage, 1, PerWorld);
            var w = Levels.Get(world);
            float u = Ramp(stage);
            bool boss = IsBoss(stage);
            var d = new LevelDef
            {
                number = world, stage = stage, art = w.art, name = w.name, title = w.title, blurb = w.blurb,
                intro = stage == 1 ? w.intro : "", music = w.music, musicPitch = w.musicPitch, ambience = w.ambience, theme = w.theme,
                might = Power(world, stage),
            };
            d.mix = Mix[world - 1][stage <= 5 ? 0 : stage <= 13 ? 1 : 2];
            if (world == 1 && stage == 1)
            {
                // where the story opens: the street, laid out by hand
                d.length = w.length; d.enemies = w.enemies;
                return d;
            }
            d.length = Mathf.Round(Mathf.Lerp(60f, 128f, u) + (world - 1) * 3f) + (boss ? 30f : 0f);
            float n = Mathf.Lerp(4f, 13f, u) + (world - 1) * 0.4f;
            d.enemies = Mathf.Max(2, Mathf.RoundToInt(boss ? n * 0.6f : n));
            d.boss = boss ? Boss(world) : null;
            d.traps = world == 1 && stage <= 3 ? 0 : Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(0.6f, 3.4f, u)) + (world >= 5 ? 1 : 0), 1, 4);
            d.gapChance = world == 1 && stage <= 3 ? 30 : Mathf.RoundToInt(Mathf.Lerp(42f, 72f, u));
            if (boss) d.clearNote = world < Progress.LevelCount ? d.boss.title + " is beaten." : "";
            d.tip = Tip(world, stage);
            return d;
        }

        /// <summary>A line of advice shown as an early stage begins.</summary>
        static string Tip(int world, int stage)
        {
            if (world == 1)
                switch (stage)
                {
                    case 2: return "Every enemy must fall before the gate opens.";
                    case 3: return "After a few blows he raises his guard. A KICK breaks it. THROW grabs him.";
                    case 4: return "Out of his guard he strikes back fast. Dash away, or kick first.";
                    case 5: return "Traps kill at a touch. Jump them.";
                    case 6: return "Coins buy training in the DOJO: harder fists, more health.";
                    case 7: return "Launch him with the fourth blow, then tap ATTACK again to follow him up.";
                }
            if (world == 2)
                switch (stage)
                {
                    case 2: return "THROW hurls the sword. It stays where it lands until you press THROW again.";
                    case 3: return "After the sword comes back it needs a moment before the next throw. Training shortens the wait.";
                    case 4: return "While the sword is away you fight with your fists.";
                }
            return null;
        }

        /// <summary>Coins for reaching the gate: more on later stages, more for each star.</summary>
        public static int Reward(int world, int stage, int stars) { return 20 + 8 * world + 3 * stage + 15 * Mathf.Clamp(stars, 1, 3); }
    }
}

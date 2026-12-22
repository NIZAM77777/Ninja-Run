using System.Collections.Generic;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>
    /// Region 1: the hero's home street. Laid out by hand, because the opening scene is played on it: the ground is level
    /// from the start to the garden wall, where the masked one runs off with the friend. After the wall come a spike pit
    /// and a rise, so the first region already teaches everything the others are made of.
    /// </summary>
    public static class HomeTown
    {
        public static Rect Build(Transform root, Material rock, List<Terrace> terraces, List<Spawn> spawns)
        {
            const float pit0 = 52.2f, pit1 = 55.4f, pitFloor = -2.4f;
            Color wood = new Color(0.46f, 0.30f, 0.24f);
            float[,] ground = { { -22f, -9.5f, 1.4f }, { -9.5f, pit0, 0f }, { pit1, 59f, 0f }, { 59f, 65f, 1.4f }, { 65f, 74f, 0f } };
            for (int i = 0; i < ground.GetLength(0); i++)
            {
                terraces.Add(new Terrace { x0 = ground[i, 0], x1 = ground[i, 1], y = ground[i, 2] });
                LevelBuilder.Rock(root, ground[i, 0], ground[i, 1], ground[i, 2], rock);
            }
            LevelBuilder.Rock(root, pit0, pit1, pitFloor, rock, false);
            for (int i = 0; i < 2; i++)
            {
                var sp = Props.Spawn("Spikes", root, pit0 + (pit1 - pit0) * (i + 0.5f) / 2f, pitFloor);
                if (sp != null) sp.transform.localScale = new Vector3((pit1 - pit0) / 4f * 0.98f, 1f, 1f);
            }
            LevelBuilder.Rock(root, -23.5f, -22f, 22f, rock, false);
            LevelBuilder.Rock(root, 74f, 75.5f, 22f, rock, false);

            // things to break open on the way down the street
            Props.Spawn("Crate", root, 13.6f, 0f); Props.Spawn("Barrel", root, 14.75f, 0f);
            Props.Spawn("Crate", root, 23.6f, 0f); Props.Spawn("Crate", root, 24.7f, 0f, 0f, 1f, true); Props.Spawn("Crate", root, 24.7f, 1.0f);
            Props.Spawn("Jar", root, 26.1f, 0f); Props.Spawn("Barrel", root, 41.6f, 0f); Props.Spawn("Jar", root, 57.4f, 0f); Props.Spawn("Crate", root, 62.6f, 1.4f);

            // the market: a ladder up to one deck, a jump to a higher one
            Props.Spawn("Ladder", root, 29.45f, 0f, 0.35f);
            Props.Spawn("Platform_Wood", root, 30.2f, 3.0f); Props.Spawn("Platform_Wood", root, 32.56f, 3.0f, 0f, 1f, true);
            Deco.Scaffold(31.38f, 4.4f, 2.58f, 0f, wood);
            Props.Spawn("Jar", root, 32.6f, 3.0f);
            Props.Spawn("Platform_Wood", root, 36.6f, 4.7f); Props.Spawn("Platform_Wood", root, 38.96f, 4.7f, 0f, 1f, true);
            Deco.Scaffold(37.78f, 4.4f, 4.28f, 0f, wood);
            Props.Spawn("Jar", root, 38.2f, 4.7f);
            Dress.Block(28.6f, 40.6f);

            // the garden wall to climb, where the street ends
            LevelBuilder.Rock(root, 46.3f, 49f, 2.4f, rock, true, -0.02f);
            Props.Spawn("Jar", root, 47.6f, 2.4f);
            Dress.Block(45.6f, 49.7f);

            float[] ex = { 15f, 20.5f, 34f, 43f, 62f, 68.5f };
            for (int i = 0; i < ex.Length; i++) spawns.Add(new Spawn { x = ex[i], y = ex[i] > 59f && ex[i] < 65f ? 1.4f : 0f, kind = EnemyKind.Grunt });
            return new Rect(-22f, -3.4f, 96f, 36f);
        }
    }
}

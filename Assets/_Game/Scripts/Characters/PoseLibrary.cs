using System.Collections.Generic;

namespace LittleNinja
{
    /// <summary>
    /// All hand-authored clips. Built once and shared. Angles: + = forward for limbs and spine,
    /// knee and elbow values are bend amounts, Hips(dy, dz, pitch) moves and leans the whole body.
    /// </summary>
    public static class PoseLibrary
    {
        static Dictionary<string, PoseClip> _hero;

        public static Dictionary<string, PoseClip> Hero
        {
            get { if (_hero == null) _hero = BuildHero(); return _hero; }
        }

        static Pose P() { return new Pose(); }

        static void Add(Dictionary<string, PoseClip> d, PoseClip c) { d[c.name] = c; }

        static Dictionary<string, PoseClip> BuildHero()
        {
            var d = new Dictionary<string, PoseClip>();

            // ---- idle: loose ready stance, breathing
            var idleA = P().Hips(-0.02f).Spine(6).Head(-2).ArmL(18, 30).ArmR(-12, 38).LegL(14, 14, -4).LegR(-12, 16, 6);
            var idleB = P().Hips(-0.038f).Spine(9).Head(0).ArmL(22, 36).ArmR(-9, 44).LegL(17, 21, -6).LegR(-15, 24, 8);
            Add(d, new PoseClip("idle", true).K(0f, idleA).K(0.7f, idleB).K(1.4f, idleA));

            // ---- run: ninja sprint, torso low, arms trailing. Four poses per stride (contact, down, passing, push-off),
            //      then the same four mirrored; the animator curves through all eight so the legs never pause.
            var contact = P().Hips(-0.035f, 0f, 24).Spine(15, 7).Head(-29).ArmL(-56, 16).ArmR(-72, 9).LegR(52, 12, -10).LegL(-34, 38, 30);
            var down = P().Hips(-0.085f, 0f, 26).Spine(18, 4).Head(-32).ArmL(-60, 14).ArmR(-69, 11).LegR(30, 40, 0).LegL(-20, 82, 26);
            var passing = P().Hips(-0.062f, 0f, 26).Spine(18, 0).Head(-32).ArmL(-65, 12).ArmR(-64, 13).LegR(4, 26, 4).LegL(28, 108, 12);
            var push = P().Hips(-0.022f, 0f, 23).Spine(15, -4).Head(-29).ArmL(-70, 10).ArmR(-59, 15).LegR(-26, 14, 26).LegL(58, 70, 0);
            Add(d, new PoseClip("run", true)
                .K(0f, contact).K(0.05f, down).K(0.10f, passing).K(0.15f, push)
                .K(0.20f, contact.Mirrored()).K(0.25f, down.Mirrored()).K(0.30f, passing.Mirrored()).K(0.35f, push.Mirrored()).K(0.40f, contact)
                .E(0.02f, "step").E(0.22f, "step"));

            // ---- air: push off with the legs driven straight and the arms thrown up, then tuck
            var takeoff = P().Hips(0.04f, 0f, 12).Spine(-2).Head(-12).ArmL(120, 26, 10).ArmR(96, 34, 10).LegL(-8, 8, 44).LegR(-26, 16, 52);
            Add(d, new PoseClip("takeoff", false).K(0f, takeoff).K(0.13f, takeoff).Snappy());
            var jump = P().Hips(0.02f, 0f, 6).Spine(4).Head(-8).ArmL(-46, 22).ArmR(-28, 30).LegL(62, 84, 20).LegR(18, 58, 30);
            var jumpB = P().Hips(0.03f, 0f, 4).Spine(2).Head(-6).ArmL(-40, 20).ArmR(-24, 26).LegL(56, 76, 20).LegR(12, 50, 30);
            Add(d, new PoseClip("jump", true).K(0f, jump).K(0.25f, jumpB).K(0.5f, jump));
            var fall = P().Hips(0f, 0f, -4).Spine(-4).Head(6).ArmL(150, 28, 18).ArmR(128, 40, 18).LegL(26, 30, 24).LegR(-14, 44, 30);
            var fallB = P().Hips(0f, 0f, -2).Spine(-2).Head(8).ArmL(160, 22, 22).ArmR(138, 34, 22).LegL(20, 24, 24).LegR(-10, 38, 30);
            Add(d, new PoseClip("fall", true).K(0f, fall).K(0.2f, fallB).K(0.4f, fall));
            var land = P().Hips(-0.19f, 0f, 14).Spine(22).Head(-12).ArmL(34, 46, 12).ArmR(-44, 34, 12).LegL(58, 104, -10).LegR(34, 100, 0);
            Add(d, new PoseClip("land", false).K(0f, land).K(0.09f, land).K(0.24f, idleA, Ease.InOut));

            // ---- dash and slide
            var dash = P().Hips(-0.10f, 0f, 52).Spine(14).Head(-56).ArmL(-84, 6).ArmR(-96, 4).LegL(-48, 12, 40).LegR(34, 64, 10);
            Add(d, new PoseClip("dash", false).K(0f, dash).K(0.3f, dash).Snappy());
            var slide = P().Hips(-0.33f, 0f, -58).Spine(26).Head(34).ArmL(-40, 26).ArmR(-64, 18).LegL(74, 8, -20).LegR(58, 52, -10);
            Add(d, new PoseClip("slide", false).K(0f, slide).K(0.6f, slide).Snappy());

            // ---- walls and ledges
            // wall slide: chest to the wall, near hand high and dragging, the other braced low, knees up, a faint judder
            var wsA = P().Hips(-0.02f, 0.05f, -3).Spine(-6, 10).Head(12).ArmL(152, 24).ArmR(56, 76).LegL(54, 92, -16).LegR(-4, 32, -24);
            var wsB = P().Hips(-0.05f, 0.05f, 0).Spine(-3, 7).Head(9).ArmL(145, 33).ArmR(65, 67).LegL(47, 83, -13).LegR(3, 26, -21);
            Add(d, new PoseClip("wallslide", true).K(0f, wsA).K(0.21f, wsB).K(0.42f, wsA));
            // wall run: leaning off the wall, legs driving along it, arms counter-swinging
            var wrA = P().Hips(0f, -0.04f, -58).Spine(-12, 10).Head(18).ArmL(-34, 26).ArmR(52, 58).LegR(76, 26, -6).LegL(-14, 74, 26);
            var wrB = P().Hips(-0.035f, -0.04f, -58).Spine(-12, 3).Head(18).ArmL(-8, 34).ArmR(22, 72).LegR(30, 64, 2).LegL(14, 98, 16);
            Add(d, new PoseClip("wallrun", true).K(0f, wrA).K(0.055f, wrB).K(0.11f, wrA.Mirrored()).K(0.165f, wrB.Mirrored()).K(0.22f, wrA).E(0.01f, "step").E(0.12f, "step"));
            var hang = P().Hips(0f, 0.02f, 0).Spine(0).Head(-16).ArmL(176, 4).ArmR(170, 8).LegL(8, 16, 30).LegR(-6, 26, 34);
            Add(d, new PoseClip("ledge", true).K(0f, hang).K(0.8f, P().Hips(-0.012f, 0.02f, 0).Spine(2).Head(-14).ArmL(176, 6).ArmR(170, 10).LegL(12, 20, 30).LegR(-3, 30, 34)).K(1.6f, hang));
            var climbA = P().Hips(-0.02f, 0f, 20).Spine(22).Head(-20).ArmL(96, 96).ArmR(88, 100).LegL(78, 104).LegR(10, 30, 30);
            var climbB = P().Hips(-0.12f, 0f, 30).Spine(28).Head(-16).ArmL(18, 70).ArmR(10, 76).LegL(66, 110).LegR(54, 104);
            Add(d, new PoseClip("climb", false).K(0f, hang).K(0.14f, climbA, Ease.Out).K(0.30f, climbB));
            // ---- ladder and rope: hand over hand, seen from behind
            var rung = P().Hips(0f, 0.02f, 3).Spine(4).Head(-16).ArmL(158, 34).ArmR(96, 88).LegL(72, 98, 8).LegR(6, 16, 26);
            Add(d, new PoseClip("ladder", true).K(0f, rung).K(0.22f, rung.Mirrored()).K(0.44f, rung).E(0.01f, "step").E(0.23f, "step"));

            // ---- fighting: snap into the strike, hold it, then recover (as in the reference clips)
            var guard = P().Hips(-0.05f, 0f, 8).Spine(10).Head(-6).ArmL(40, 100).ArmR(30, 112).LegL(-22, 24, 16).LegR(26, 30, -8);
            var jabWind = P().Hips(-0.05f, -0.02f, 4).Spine(6, 22).Head(-4).ArmR(-18, 112).ArmL(44, 96).LegL(-20, 22, 14).LegR(22, 28, -6);
            var jab = P().Hips(-0.08f, 0.06f, 20).Spine(14, -24).Head(-12).ArmR(90, 3).ArmL(28, 116).LegR(46, 50, -12).LegL(-38, 16, 26);
            Add(d, new PoseClip("jab", false).K(0f, jabWind).K(0.05f, jab, Ease.Out).K(0.15f, jab).K(0.24f, guard).Snappy());
            var crossWind = P().Hips(-0.06f, 0f, 8).Spine(8, -26).Head(-6).ArmL(-22, 116).ArmR(50, 96).LegR(30, 34, -8).LegL(-26, 20, 18);
            var cross = P().Hips(-0.11f, 0.09f, 24).Spine(20, 28).Head(-16).ArmL(94, 3).ArmR(16, 124).LegR(54, 62, -14).LegL(-46, 12, 32);
            Add(d, new PoseClip("cross", false).K(0f, crossWind).K(0.06f, cross, Ease.Out).K(0.18f, cross).K(0.28f, guard).Snappy());
            var hookWind = P().Hips(-0.10f, -0.03f, 6).Spine(6, 44).Head(0).ArmR(-46, 100, 30).ArmL(50, 100).LegR(20, 44, -6).LegL(-18, 34, 12);
            var hook = P().Hips(-0.14f, 0.17f, 12).Spine(12, -46).Head(-8).ArmR(84, 62, 46).ArmL(-26, 64).LegR(60, 70, -16).LegL(-50, 8, 36);
            Add(d, new PoseClip("hook", false).K(0f, hookWind).K(0.09f, hookWind).K(0.14f, hook, Ease.Out).K(0.29f, hook).K(0.40f, guard).Snappy());
            var kickWind = P().Hips(-0.03f, -0.03f, -8).Spine(-4, 14).Head(4).ArmL(36, 90).ArmR(-30, 70).LegL(-6, 16, 4).LegR(84, 118, 10);
            var kick = P().Hips(0f, 0.16f, -28).Spine(-8, 10).Head(26).ArmL(60, 40, 30).ArmR(-56, 30, 20).LegL(-12, 10, 16).LegR(118, 4, -30);
            Add(d, new PoseClip("kick", false).K(0f, kickWind).K(0.11f, kickWind).K(0.16f, kick, Ease.Out).K(0.33f, kick).K(0.46f, guard).Snappy());
            var hurt = P().Hips(-0.04f, -0.06f, -20).Spine(-18).Head(-24).ArmL(64, 34, 34).ArmR(42, 54, 30).LegL(14, 24).LegR(-18, 34);
            // the blow whips the body back hard, then it sags into a looser recoil instead of freezing
            var hurtPeak = P().Hips(-0.05f, -0.09f, -27).Spine(-24, -8).Head(-34).ArmL(78, 30, 40).ArmR(52, 50, 36).LegL(20, 30).LegR(-24, 40);
            Add(d, new PoseClip("hit", false).K(0f, hurtPeak).K(0.07f, hurtPeak).K(0.26f, hurt, Ease.InOut).K(0.4f, hurt).Snappy());
            var stagger = P().Hips(-0.08f, -0.10f, -10).Spine(-10).Head(20).ArmL(20, 20, 20).ArmR(-10, 30, 20).LegL(26, 40).LegR(-24, 50);
            var kneel = P().Hips(-0.30f, 0f, 16).Spine(30).Head(44).ArmL(10, 14).ArmR(4, 18).LegL(74, 122, -20).LegR(-8, 108, 50);
            var fallen = P().Hips(-0.50f, 0.10f, 86).Spine(4).Head(-10).ArmL(150, 20, 30).ArmR(130, 30, 30).LegL(-6, 10, 60).LegR(-12, 24, 60);
            Add(d, new PoseClip("death", false).K(0f, hurt).K(0.22f, stagger, Ease.Out).K(0.50f, kneel).K(0.80f, kneel).K(1.05f, fallen, Ease.In).K(3f, fallen));
            var windA = P().Hips(-0.06f, -0.03f, 2).Spine(4, 26).Head(-2).ArmR(-30, 118).ArmL(46, 96).LegL(-20, 26, 14).LegR(22, 32, -6);
            var windB = P().Hips(-0.10f, -0.06f, -4).Spine(0, 40).Head(2).ArmR(-58, 124).ArmL(50, 92).LegL(-22, 34, 14).LegR(20, 40, -6);
            Add(d, new PoseClip("e_wind", false).K(0f, windA).K(0.42f, windB, Ease.Out));

            // ---- sword: wind up, cut through, hold the finish, settle back into the stance
            var swGuard = P().Hips(-0.06f, 0f, 8).Spine(10, 14).Head(-6).ArmR(52, 58).ArmL(30, 96).LegL(-24, 26, 16).LegR(28, 32, -8);
            var s1Wind = P().Hips(-0.04f, -0.03f, -2).Spine(-2, 30).Head(-2).ArmR(168, 46, 10).ArmL(60, 80).LegL(-18, 22, 14).LegR(24, 28, -6);
            var s1Cut = P().Hips(-0.12f, 0.08f, 26).Spine(22, -34).Head(-16).ArmR(28, 6, -10).ArmL(-30, 60).LegR(56, 60, -14).LegL(-44, 14, 30);
            Add(d, new PoseClip("slash1", false).K(0f, s1Wind).K(0.04f, s1Wind).K(0.10f, s1Cut, Ease.Out).K(0.20f, s1Cut).K(0.30f, swGuard).Snappy());
            var s2Wind = P().Hips(-0.10f, 0.02f, 18).Spine(16, -44).Head(-8).ArmR(64, 70, -55).ArmL(-20, 70).LegR(50, 54, -12).LegL(-40, 18, 28);
            var s2Cut = P().Hips(-0.09f, 0.10f, 12).Spine(8, 48).Head(-10).ArmR(96, 4, 62).ArmL(40, 100).LegR(44, 46, -10).LegL(-48, 12, 32);
            Add(d, new PoseClip("slash2", false).K(0f, s2Wind).K(0.05f, s2Wind).K(0.11f, s2Cut, Ease.Out).K(0.22f, s2Cut).K(0.32f, swGuard).Snappy());
            // the rising cut: from low in front, up through whoever is there, finishing high (it lifts him off his feet)
            var s3Wind = P().Hips(-0.22f, -0.04f, 30).Spine(26, 40).Head(-4).ArmR(-22, 22, 10).ArmL(50, 90).LegR(40, 96, -6).LegL(-10, 84, 20);
            var s3Mid = P().Hips(-0.10f, 0.14f, 14).Spine(10, -6).Head(-2).ArmR(64, 12).ArmL(0, 70).LegR(46, 60, -4).LegL(-30, 40, 28);
            var s3Cut = P().Hips(0.03f, 0.16f, -6).Spine(-10, -38).Head(8).ArmR(146, 8, -8).ArmL(-40, 40, 20).LegR(30, 20, 10).LegL(-36, 8, 40);
            Add(d, new PoseClip("slash3", false).K(0f, s3Wind).K(0.10f, s3Wind).K(0.15f, s3Mid, Ease.Linear).K(0.21f, s3Cut, Ease.Out).K(0.36f, s3Cut).K(0.50f, swGuard).Snappy());
            var thWind = P().Hips(-0.12f, -0.08f, 6).Spine(4, 40).Head(-2).ArmR(-28, 118).ArmL(70, 30).LegR(18, 50, -4).LegL(-14, 40, 12);
            var thrust = P().Hips(-0.16f, 0.16f, 34).Spine(20, -30).Head(-22).ArmR(92, 0).ArmL(-50, 30).LegR(68, 74, -18).LegL(-58, 6, 40);
            Add(d, new PoseClip("thrust", false).K(0f, thWind).K(0.11f, thWind).K(0.18f, thrust, Ease.Out).K(0.38f, thrust).K(0.52f, swGuard).Snappy());

            // ---- heavy enemies: both fists overhead, then the slam
            var slamWind = P().Hips(-0.02f, -0.04f, -14).Spine(-14).Head(6).ArmL(168, 20, 14).ArmR(160, 26, 14).LegL(-16, 20, 10).LegR(22, 26, -6);
            var slam = P().Hips(-0.20f, 0.08f, 34).Spine(34).Head(-20).ArmL(30, 8, 8).ArmR(24, 10, 8).LegL(-30, 40, 24).LegR(50, 80, -10);
            Add(d, new PoseClip("e_slamwind", false).K(0f, guard).K(0.5f, slamWind, Ease.Out));
            Add(d, new PoseClip("e_slam", false).K(0f, slamWind).K(0.07f, slam, Ease.Out).K(0.30f, slam).K(0.5f, guard).Snappy());

            // ---- story scene
            var reach = P().Hips(-0.05f, 0.03f, 16).Spine(18).Head(-16).ArmL(24, 34).ArmR(96, 6).LegL(-24, 22, 20).LegR(44, 54, -8);
            Add(d, new PoseClip("reach", false).K(0f, reach).K(0.5f, reach));
            var limpA = P().Spine(24).Head(34).ArmL(70, 24).ArmR(96, 30).LegL(34, 44).LegR(8, 66);
            var limpB = P().Spine(18).Head(26).ArmL(96, 40).ArmR(64, 18).LegL(6, 70).LegR(40, 36);
            Add(d, new PoseClip("carried", true).K(0f, limpA).K(0.16f, limpB).K(0.32f, limpA));

            // ================= the long fights (after the reference videos) =================
            // Sword angles: with the edge-first grip the blade stands off the forearm, with the point-first grip it carries
            // on along it. So a thrust or a plunge is an arm pointing where the point should go.

            // ---- fists: the fourth blow of the chain comes up from the floor and lifts him off his feet
            var upWind = P().Hips(-0.26f, -0.02f, 24).Spine(26, 34).Head(-8).ArmR(-34, 104).ArmL(52, 100).LegR(44, 96, -8).LegL(-8, 84, 22);
            var upMid = P().Hips(-0.06f, 0.16f, 10).Spine(8, -10).Head(0).ArmR(84, 40).ArmL(10, 90).LegR(40, 50, 6).LegL(-20, 40, 30);
            var upper = P().Hips(0.09f, 0.20f, -8).Spine(-12, -34).Head(16).ArmR(134, 12).ArmL(-34, 76).LegR(18, 6, 32).LegL(-18, 8, 42);
            Add(d, new PoseClip("uppercut", false).K(0f, upWind).K(0.06f, upWind).K(0.10f, upMid, Ease.Linear).K(0.15f, upper, Ease.Out).K(0.30f, upper).K(0.42f, guard).Snappy());
            // in the air: a flying kick, and the kick that comes straight down
            var airKickWind = P().Hips(0.02f, 0f, 6).Spine(8, 16).Head(-6).ArmL(50, 80).ArmR(-20, 60).LegR(70, 120, 10).LegL(30, 80, 20);
            var airKick = P().Hips(0.02f, 0.12f, -22).Spine(-8, 8).Head(20).ArmL(46, 50, 26).ArmR(-48, 36, 22).LegR(104, 4, -28).LegL(36, 116, 10);
            Add(d, new PoseClip("airkick", false).K(0f, airKickWind).K(0.05f, airKick, Ease.Out).K(0.26f, airKick).K(0.34f, jump).Snappy());
            var dive = P().Hips(0f, 0.06f, -34).Spine(-6).Head(24).ArmL(126, 30, 30).ArmR(104, 40, 30).LegR(74, 4, -34).LegL(24, 124, 0);
            Add(d, new PoseClip("divekick", false).K(0f, airKickWind).K(0.08f, dive, Ease.Out).K(2f, dive).Snappy());
            var slamLand = P().Hips(-0.24f, 0.04f, 20).Spine(28).Head(-14).ArmL(30, 30, 30).ArmR(-30, 30, 30).LegL(70, 116, -14).LegR(30, 106, 4);
            Add(d, new PoseClip("slamland", false).K(0f, slamLand).K(0.14f, slamLand).K(0.30f, guard, Ease.InOut));
            // out of a dash: the whole body behind one fist
            var dashPunch = P().Hips(-0.10f, 0.20f, 42).Spine(14, -22).Head(-38).ArmR(130, 2).ArmL(-44, 30).LegR(-34, 30, 34).LegL(-56, 22, 44);
            Add(d, new PoseClip("dashpunch", false).K(0f, crossWind).K(0.04f, dashPunch, Ease.Out).K(0.24f, dashPunch).K(0.36f, guard).Snappy());
            // both palms: a shove, and the start of the throw
            var pushWind = P().Hips(-0.08f, -0.04f, 4).Spine(4).Head(-4).ArmL(60, 120).ArmR(56, 124).LegL(-20, 26, 14).LegR(24, 30, -6);
            var shove = P().Hips(-0.10f, 0.12f, 22).Spine(16).Head(-14).ArmL(88, 4).ArmR(92, 2).LegR(52, 56, -12).LegL(-44, 12, 30);
            Add(d, new PoseClip("push", false).K(0f, pushWind).K(0.06f, shove, Ease.Out).K(0.22f, shove).K(0.32f, guard).Snappy());
            // take hold, heave him overhead, hurl him on
            var lift = P().Hips(0.02f, -0.05f, -14).Spine(-14).Head(10).ArmL(166, 10).ArmR(172, 8).LegL(-14, 14, 8).LegR(18, 20, -4);
            var fling = P().Hips(-0.14f, 0.14f, 30).Spine(26).Head(-18).ArmL(58, 6).ArmR(64, 4).LegR(58, 64, -14).LegL(-48, 10, 34);
            Add(d, new PoseClip("toss", false).K(0f, pushWind).K(0.06f, shove, Ease.Out).K(0.22f, lift, Ease.InOut).K(0.32f, lift).K(0.38f, fling, Ease.Out).K(0.54f, fling).K(0.64f, guard).Snappy());

            // ---- sword: the whirl (blade held out level while the body turns once; the turning is done by the controller)
            var whirlWind = P().Hips(-0.10f, 0f, 10).Spine(8, 40).Head(-4).ArmR(40, 70, -30).ArmL(30, 90).LegR(34, 40, -8).LegL(-30, 24, 20);
            var whirl = P().Hips(-0.13f, 0.04f, 8).Spine(6, -10).Head(-6).ArmR(92, 2, 16).ArmL(-50, 30, 30).LegR(44, 50, -10).LegL(-40, 22, 28);
            Add(d, new PoseClip("whirl", false).K(0f, whirlWind).K(0.05f, whirl, Ease.Out).K(0.36f, whirl).K(0.48f, swGuard).Snappy());
            // in the air: a cut straight down, and the plunge with the point under him
            var airWind = P().Hips(0.02f, 0f, -10).Spine(-8, 22).Head(6).ArmR(170, 30, 10).ArmL(60, 70).LegL(42, 92, 10).LegR(10, 60, 20);
            var airCut = P().Hips(0f, 0.06f, 26).Spine(22, -32).Head(-14).ArmR(22, 6, -10).ArmL(-30, 60).LegL(52, 100, 0).LegR(-22, 40, 30);
            Add(d, new PoseClip("airslash", false).K(0f, airWind).K(0.04f, airWind).K(0.10f, airCut, Ease.Out).K(0.24f, airCut).K(0.32f, jump).Snappy());
            var plungeWind = P().Hips(0.04f, 0f, -8).Spine(-8).Head(0).ArmR(150, 40).ArmL(150, 44, -10).LegL(50, 110, 10).LegR(20, 90, 20);
            var plunge = P().Hips(0.04f, 0f, 12).Spine(14).Head(20).ArmR(16, 4).ArmL(24, 8, -14).LegL(64, 128, 20).LegR(38, 118, 30);
            Add(d, new PoseClip("plunge", false).K(0f, plungeWind).K(0.08f, plungeWind).K(0.14f, plunge, Ease.Out).K(2f, plunge).Snappy());
            var plungeLand = P().Hips(-0.30f, 0.04f, 18).Spine(24).Head(-6).ArmR(30, 20).ArmL(36, 24, -14).LegL(76, 120, -16).LegR(-6, 106, 46);
            Add(d, new PoseClip("plungeland", false).K(0f, plungeLand).K(0.20f, plungeLand).K(0.36f, swGuard, Ease.InOut));
            // out of a dash: one level cut on the way through
            var dcWind = P().Hips(-0.18f, 0.04f, 34).Spine(18, -44).Head(-20).ArmR(64, 70, -55).ArmL(-30, 50).LegR(60, 70, -12).LegL(-46, 20, 30);
            var dcCut = P().Hips(-0.17f, 0.14f, 30).Spine(12, 52).Head(-22).ArmR(98, 4, 66).ArmL(-60, 30).LegR(66, 76, -16).LegL(-56, 8, 38);
            Add(d, new PoseClip("dashcut", false).K(0f, dcWind).K(0.03f, dcWind).K(0.09f, dcCut, Ease.Out).K(0.26f, dcCut).K(0.38f, swGuard).Snappy());
            // the throw: sword back at the shoulder like a javelin, off hand sighting, then everything forward
            var thrWind = P().Hips(-0.06f, -0.08f, -14).Spine(-10, 46).Head(0).ArmR(-70, 168).ArmL(84, 8).LegL(30, 30, -8).LegR(-26, 26, 16);
            var thrRel = P().Hips(-0.12f, 0.14f, 30).Spine(22, -40).Head(-20).ArmR(84, 0).ArmL(-40, 40).LegR(60, 66, -14).LegL(-50, 10, 34);
            Add(d, new PoseClip("swthrow", false).K(0f, thrWind).K(0.10f, thrWind).K(0.15f, thrRel, Ease.Out).K(0.32f, thrRel).K(0.42f, guard).Snappy());

            // ---- being beaten: knocked into the air turning over, flat on the back, up again, run through
            var air0 = P().Hips(0.02f, -0.04f, -34).Spine(-20).Head(-30).ArmL(96, 20, 40).ArmR(70, 30, 40).LegL(40, 30).LegR(10, 50);
            var air1 = P().Hips(0.02f, 0f, -130).Spine(-8).Head(-10).ArmL(140, 24, 50).ArmR(110, 36, 50).LegL(64, 60).LegR(30, 80);
            var air2 = P().Hips(0.02f, 0f, -240).Spine(14).Head(10).ArmL(120, 40, 40).ArmR(150, 30, 40).LegL(40, 90).LegR(70, 70);
            var air3 = P().Hips(0.02f, 0f, -350).Spine(-6).Head(-10).ArmL(130, 24, 50).ArmR(100, 36, 50).LegL(60, 50).LegR(20, 70);
            var flat = P().Hips(-0.44f, 0f, -88).Spine(-4).Head(-6).ArmL(14, 10, 78).ArmR(8, 14, 82).LegL(12, 18).LegR(-4, 34);
            var downTurned = P().Hips(-0.40f, 0f, -448).Spine(-4).Head(-6).ArmL(40, 10, 70).ArmR(30, 14, 74).LegL(22, 28).LegR(6, 44);
            var downSoft = P().Hips(-0.30f, 0f, -88).Spine(-8).Head(-12).ArmL(50, 14, 60).ArmR(40, 18, 64).LegL(26, 30).LegR(8, 46);
            // both of these last one unit of time and are played faster or slower so that they end as the body lands
            Add(d, new PoseClip("tumble", false).K(0f, air0).K(0.2f, air1, Ease.Linear).K(0.5f, air2, Ease.Linear).K(0.8f, air3, Ease.Linear).K(1f, downTurned, Ease.Linear));
            var fallBack = P().Hips(-0.05f, -0.04f, -62).Spine(-14).Head(-20).ArmL(110, 20, 40).ArmR(86, 30, 40).LegL(50, 30).LegR(24, 50);
            Add(d, new PoseClip("knockdown", false).K(0f, air0).K(0.55f, fallBack, Ease.Out).K(1f, downSoft, Ease.Linear));
            Add(d, new PoseClip("down", false).K(0f, flat).K(1f, flat));
            var sit = P().Hips(-0.34f, 0f, -28).Spine(34).Head(10).ArmL(-20, 30, 20).ArmR(-30, 20, 20).LegL(72, 112).LegR(48, 100);
            Add(d, new PoseClip("getup", false).K(0f, flat).K(0.16f, sit, Ease.InOut).K(0.34f, kneel, Ease.InOut).K(0.48f, guard, Ease.InOut));
            var runThrough = P().Hips(-0.08f, -0.06f, 16).Spine(34).Head(28).ArmL(58, 96).ArmR(54, 100).LegL(22, 40).LegR(-20, 46);
            var runThroughB = P().Hips(-0.11f, -0.07f, 21).Spine(39).Head(35).ArmL(63, 101).ArmR(59, 105).LegL(25, 47).LegR(-23, 51);
            Add(d, new PoseClip("impaled", true).K(0f, runThrough).K(0.3f, runThroughB).K(0.6f, runThrough));

            // an enemy with his guard up: forearms (or the blade) in front of his face, weight on the back foot
            var block = P().Hips(-0.07f, -0.04f, -4).Spine(-4).Head(4).ArmL(72, 92).ArmR(64, 104).LegL(-20, 22, 12).LegR(22, 26, -6);
            var blockB = P().Hips(-0.08f, -0.05f, -5).Spine(-5).Head(4).ArmL(74, 94).ArmR(66, 106).LegL(-20, 24, 12).LegR(22, 28, -6);
            Add(d, new PoseClip("e_guard", true).K(0f, block).K(0.3f, blockB).K(0.6f, block));

            return d;
        }
    }
}

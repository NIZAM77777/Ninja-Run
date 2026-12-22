using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LittleNinja
{
    /// <summary>Entry point. Created automatically when any scene starts; builds one region and runs it from intro to gate.</summary>
    public class GameRoot : MonoBehaviour
    {
        public static GameRoot I { get; private set; }
        public static int Level;                 // world being played, 1..8 (0 = not chosen yet)
        public static int Stage = 1;             // stage within the world, 1..20
        public static int MapWorld;              // after a reload, open the stage map of this world on top of the title screen
        public static bool AutoStart;            // after a reload, go straight into the region (next level, retry, chapter pick)
        public static bool NeedsRebuild;         // the skin changed after the region was built

        public PlayerController player;
        public PlayerCombat combat;
        public CameraRig cam;
        public LevelDef def;
        public Vector2 checkpoint;
        public float killY = -14f;
        public bool cleared { get; private set; }
        public bool defeated { get; private set; }
        public bool GateOpen { get { return _gate == null || _gate.open; } }

        readonly List<Spawn> _spawns = new List<Spawn>();
        ExitGate _gate;
        bool _begun, _spawned;
        Vector2 _safeNow, _safePrev;
        float _safeT;
        RectTransform _overlay;
        Coroutine _hitStop;
        bool _firstClear;
        float _gateX = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { I = null; Level = 0; Stage = 1; MapWorld = 0; AutoStart = false; NeedsRebuild = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            new GameObject("GameRoot").AddComponent<GameRoot>();
        }

        void Awake()
        {
            I = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            Time.fixedDeltaTime = 1f / 60f;        // one physics step per drawn frame: movement stays even
            Physics2D.IgnoreLayerCollision(Layers.Player, Layers.Enemy, true);
            Physics2D.IgnoreLayerCollision(Layers.Enemy, Layers.Enemy, true);
            Physics2D.IgnoreLayerCollision(Layers.Player, Layers.Trigger, true);
            Physics2D.IgnoreLayerCollision(Layers.Enemy, Layers.Trigger, true);
            gameObject.AddComponent<GameInput>();

            Progress.Migrate();
            if (Level < 1) { Level = Progress.Unlocked; Stage = Progress.NextStage(Level); }       // continue where the story stands
            def = Stages.Def(Level, Stage);
            var level = LevelBuilder.NewRoot("Level");
            checkpoint = new Vector2(0f, 0.05f);
            _safeNow = _safePrev = checkpoint;
            player = PlayerController.Spawn(checkpoint);
            cam = CameraRig.Create();
            cam.bounds = Levels.Create(def, level, cam.cam, _spawns, out _gate);
            _gateX = _gate != null ? Mathf.Max(1f, _gate.transform.position.x) : def.length;
            _firstClear = Progress.StageStars(Level, Stage) == 0;
            Hud.Create();
            player.onFx = PlayerSound;
            combat = player.gameObject.AddComponent<PlayerCombat>();
            combat.sword = Level >= Progress.SwordFrom;
            combat.maxHp = combat.hp = Upgrades.MaxHealth;
            cam.target = player;
            cam.SnapTo(checkpoint);
            player.controlEnabled = false;          // nothing moves until PLAY
            Hud.I.gameObject.SetActive(false);
            Settings.Apply();
            NeedsRebuild = false;

#if UNITY_EDITOR
            DebugHarness.Ensure();
#endif
        }

        void Start()
        {
            if (AutoStart) { AutoStart = false; BeginGame(); Hud.I.FadeIn(); }
            else
            {
                var menu = MainMenu.Show(BeginGame);
                if (MapWorld > 0) { menu.OpenMap(MapWorld); MapWorld = 0; }
            }
        }

        /// <summary>The region starts: HUD on, then its story beat.</summary>
        public void BeginGame()
        {
            if (_begun) return;
            _begun = true;
            Hud.I.gameObject.SetActive(true);
            Hud.I.SetCoins(Progress.Coins); Hud.I.SetDiamonds(Progress.Diamonds); Hud.I.SetStage(Level, Stage); Hud.I.SetHealth(1f);
            Sfx.Ambience(def.ambience, 0.35f);
            if (Level == 1 && Stage == 1) StartCoroutine(OpeningScene.Run(this));
            else StartCoroutine(Intro());
        }

        static bool Skip() { return GameInput.I != null && (GameInput.I.Frame.jumpDown || GameInput.I.Frame.pauseDown); }

        IEnumerator Intro()
        {
            var hud = Hud.I;
            Sfx.Music(def.music, def.musicPitch);
            if (!string.IsNullOrEmpty(def.intro))
            {
                // the first stage of a world opens with its line of the story
                hud.Letterbox(true);
                hud.Caption(def.intro);
                for (float t = 0f; t < 3.2f; t += Time.deltaTime) { if (t > 0.35f && Skip()) break; yield return null; }
                hud.Letterbox(false);
                hud.Caption(null);
            }
            else yield return null;
            player.controlEnabled = true;
            SpawnEnemies();
            if (!string.IsNullOrEmpty(def.tip))
            {
                yield return new WaitForSeconds(1.2f);
                hud.Caption(def.tip);
                yield return new WaitForSeconds(5.5f);
                hud.Caption(null);
            }
        }

        /// <summary>Everyone waiting in this region steps out. Also called at the end of the Home Town story scene.</summary>
        public void SpawnEnemies()
        {
            Enemy.Tune = def.might;
            foreach (var s in _spawns) Enemy.Spawn(new Vector2(s.x, s.y + 0.05f), s.kind);
            _spawns.Clear();
            _spawned = true;
            Hud.I.Banner(def.name + "   " + Stages.Label(Level, Stage) + (def.boss != null ? "   BOSS" : ""));
        }

        public void BossEngaged(Enemy boss)
        {
            Hud.I.Boss(boss.kind.title, Mathf.Clamp01(boss.hp / boss.maxHp));
            Sfx.Music("music_boss");
        }

        public void EnemyDown(Enemy e)
        {
            Progress.AddCoins(e.kind.coins);
            Hud.I.SetCoins(Progress.Coins);
            Sfx.Play("pickup", 0.55f);
            combat.Heal(e.kind.boss ? 45f : 6f);
            if (e.kind.boss) Sfx.Play("heal", 0.7f);
            if (!e.kind.boss) return;
            if (_firstClear) { Progress.AddDiamonds(Shop.BossDiamonds); Hud.I.SetDiamonds(Progress.Diamonds); Hud.I.Banner("+" + Shop.BossDiamonds + " DIAMONDS"); }
            Hud.I.Boss(null, 0f);
            if (Level >= Progress.LevelCount) StartCoroutine(Ending());
            else Sfx.Music(def.music, def.musicPitch);
        }

        void Update()
        {
            if (_begun && GameInput.I != null && GameInput.I.Frame.pauseDown) PauseMenu.Back();
            if (player == null || !_begun) return;
            Vector2 p = player.transform.position;
            Hud.I.SetProgress(cleared ? 1f : p.x / _gateX);

            // remember where he last stood safely, so a fall costs some health and a few steps, not the whole region
            if (player.grounded && player.state == MoveState.Normal)
            {
                _safeT += Time.deltaTime;
                if (_safeT > 0.5f) { _safeT = 0f; _safePrev = _safeNow; _safeNow = p + Vector2.up * 0.05f; }
            }
            // the gate opens when the last enemy of the stage is down
            if (_spawned && _gate != null && !defeated)
            {
                int left = Enemy.All.Count;
                Hud.I.SetFoes(_gate.open ? 0 : left);
                if (!_gate.open && left == 0) { _gate.Open(); Hud.I.Banner("THE GATE IS OPEN"); }
            }
            if (p.y < killY && !combat.dead) combat.Slain(0, true);    // out of the world: that is the end of this try
            if (!cleared && !defeated && _gate != null && _gate.open && player.controlEnabled && p.x > _gate.transform.position.x - 0.4f) LevelCleared();
        }

        RectTransform Overlay()
        {
            if (_overlay != null) return _overlay;
            var canvas = UiKit.Canvas("GameOverlay", 55, new Vector2(1513f, 851f), false);
            _overlay = UiKit.Fill(UiKit.Rect("Overlay", canvas.transform));
            return _overlay;
        }

        /// <summary>Stars for a stage: three for coming through with most of his health, two with some, one for getting there at all. The first three-star finish of a stage is worth a diamond.</summary>
        int AwardStars(out int diamonds)
        {
            float left = combat != null ? combat.hp / combat.maxHp : 0f;
            int stars = left >= 0.7f ? 3 : left >= 0.35f ? 2 : 1;
            int had = Progress.StageStars(Level, Stage);
            Progress.SetStageStars(Level, Stage, stars);
            diamonds = stars == 3 && had < 3 ? 1 : 0;
            if (diamonds > 0) Progress.AddDiamonds(diamonds);
            Hud.I.SetDiamonds(Progress.Diamonds);
            return stars;
        }

        void LevelCleared()
        {
            cleared = true;
            player.controlEnabled = false;
            bool hadNext = Progress.WorldOpen(Level + 1);
            int stars = AwardStars(out int gems);
            int bonus = Stages.Reward(Level, Stage, stars);
            Progress.AddCoins(bonus);
            Progress.Save();
            Hud.I.SetCoins(Progress.Coins);
            Sfx.FadeMusic(0.25f, 0.4f);
            Sfx.Stinger("stinger_level_clear");
            bool lastStage = Stage >= Stages.PerWorld, lastWorld = Level >= Progress.LevelCount;
            bool nextOpen = !lastWorld && Progress.WorldOpen(Level + 1);
            string text = "+" + bonus.ToString("N0") + " coins" + (gems > 0 ? "      +1 diamond" : "") + (stars < 3 ? "\nKeep more of your health for more stars." : "");
            if (nextOpen && !hadNext) text += "\n\nWORLD " + (Level + 1) + " IS OPEN:  " + Levels.Get(Level + 1).name;
            else if (!lastWorld && !nextOpen) text += "\n\n" + Progress.WorldStars(Level) + " of " + Progress.StarsToOpen + " stars to open the next world";
            if (!string.IsNullOrEmpty(def.clearNote)) text += "\n" + def.clearNote;
            System.Action next = null; string nextLabel = "NEXT STAGE";
            int w = Level, st = Stage;
            if (!lastStage) next = () => StartStage(w, st + 1);
            else if (nextOpen) { next = () => StartStage(w + 1, 1); nextLabel = "NEXT WORLD"; }
            Panels.StageClear(Overlay(), "STAGE " + Stages.Label(Level, Stage) + " CLEARED", stars, text, nextLabel, next, () => StartStage(w, st), ToMap);
        }

        /// <summary>Automated tests: finish the world on the spot.</summary>
        public void DebugClear() { if (!cleared && !defeated && _begun) LevelCleared(); }

        public void PlayerDefeated()
        {
            if (defeated || cleared) return;
            defeated = true;
            player.controlEnabled = false;
            Sfx.FadeMusic(0.2f, 0.5f);
            Sfx.Stinger("stinger_defeat");
            StartCoroutine(DefeatScreen());
        }

        IEnumerator DefeatScreen()
        {
            yield return new WaitForSecondsRealtime(1.4f);
            Panels.Defeated(Overlay(), () => StartStage(Level, Stage), ToMap, Revive);
        }

        /// <summary>Spend diamonds to get up again with full health, on the last safe ground he stood on.</summary>
        public void Revive()
        {
            if (!defeated || cleared || !Progress.SpendDiamonds(Shop.ReviveCost)) return;
            defeated = false;
            Panels.Back();
            player.Teleport(_safePrev);
            cam.SnapTo(_safePrev);
            _safeNow = _safePrev;
            combat.Revive();
            player.controlEnabled = true;
            Hud.I.SetDiamonds(Progress.Diamonds);
            Sfx.Play("heal", 0.9f);
            Sfx.FadeMusic(1f, 0.4f);
        }

        /// <summary>The masked one is down: the friend is free, the story closes.</summary>
        IEnumerator Ending()
        {
            cleared = true;
            Progress.Finished = true;
            Progress.AddCoins(1000);
            AwardStars(out int gems);
            Progress.Save();
            yield return new WaitForSeconds(2.2f);
            player.controlEnabled = false;
            var hud = Hud.I;
            hud.Letterbox(true);
            Sfx.Music("music_hometown", 0.92f);
            hud.Caption("The masked one falls.");
            yield return new WaitForSeconds(2.6f);
            Vector3 pp = player.transform.position;
            var friend = StickActor.Create("Friend", RigSpec.Friend(), new Vector3(pp.x + 9f, pp.y, 0f), -1);
            hud.Caption("Behind the last door, his friend was waiting.");
            yield return friend.RunTo(pp.x + 1.3f, 6f);
            Sfx.Stinger("stinger_level_clear");
            yield return new WaitForSeconds(1.6f);
            hud.Caption("The little ninja was little no more.");
            yield return new WaitForSeconds(3f);
            hud.Caption(null);
            Panels.Ending(Overlay(), "He found his friend.\nThe search is over.\n\n+1,000 coins", ToMainMenu);
        }

        /// <summary>Freeze-frame on impact. Uses a real-time wait so it always releases.</summary>
        public void HitStop(float seconds)
        {
            if (PauseMenu.Paused) return;
            if (_hitStop != null) StopCoroutine(_hitStop);
            _hitStop = StartCoroutine(HitStopRoutine(seconds));
        }

        IEnumerator HitStopRoutine(float seconds)
        {
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(seconds);
            if (!PauseMenu.Paused) Time.timeScale = 1f;
            _hitStop = null;
        }

        /// <summary>Load a stage and go straight into it.</summary>
        public static void StartStage(int world, int stage)
        {
            Level = Mathf.Clamp(world, 1, Progress.LevelCount);
            Stage = Mathf.Clamp(stage, 1, Stages.PerWorld);
            AutoStart = true;
            Reload();
        }

        /// <summary>Load a world at the stage the player has reached in it.</summary>
        public static void StartLevel(int world) { StartStage(world, Progress.NextStage(Mathf.Clamp(world, 1, Progress.LevelCount))); }

        /// <summary>Back to the stage map of the world just played.</summary>
        public static void ToMap()
        {
            MapWorld = Mathf.Max(1, Level);
            ToMainMenu();
        }

        /// <summary>Tear the region down and come back up at the title screen.</summary>
        public static void ToMainMenu()
        {
            AutoStart = false;
            Reload();
        }

        static void Reload()
        {
            PauseMenu.Close();
            Time.timeScale = 1f;
            Sfx.StopAmbience();
            Enemy.All.Clear();
            Progress.Save();
            if (Hud.I != null) Destroy(Hud.I.gameObject);
            if (I != null) Destroy(I.gameObject);
            I = null;
            SceneManager.sceneLoaded += Reboot;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        static void Reboot(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= Reboot;
            Boot();
        }

        static void PlayerSound(string fx)
        {
            switch (fx)
            {
                case "jump": case "walljump": Sfx.Play("jump", 0.8f); break;
                case "doublejump": Sfx.Play("double_jump", 0.8f); break;
                case "land": Sfx.Play("land_soft", 0.8f); break;
                case "landhard": Sfx.Play("land_hard", 0.9f); if (I != null) I.cam.AddTrauma(0.18f); break;
                case "dash": Sfx.Play("dash", 0.9f); break;
                case "slide": Sfx.Play("slide", 0.9f); break;
                case "ledge": Sfx.Play("ledge_grab", 0.8f); break;
                case "step": Sfx.Play("footstep_" + Random.Range(1, 5), 0.55f, 0.1f); break;
            }
        }
    }
}

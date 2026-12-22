#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace LittleNinja
{
    /// <summary>
    /// Editor-only automated playtest. If ClaudeBridge/autopilot.json exists when play starts, it replaces
    /// device input with the scripted steps, logs telemetry to ClaudeBridge/outbox/telemetry.csv, takes
    /// screenshots at the listed times and then stops play mode. The file is removed afterwards.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class DebugHarness : MonoBehaviour
    {
        [Serializable] class Step { public float t; public string k; public float x; public float y; public float dur; public string s; }
        [Serializable] class Plan { public Step[] steps; public float[] shots; public float quitAt = 8f; public bool joints; public bool noEnemies; public bool keepMenu; public float burstFrom = -1f, burstTo = -1f, burstEvery = 0.034f; public float burst2From = -1f, burst2To = -1f; public bool steady; public bool bot, god, fast, allLevels; public int startLevel; public bool logHits; public float enemiesFrom; public bool manual; public int startStage; public string route; public bool trapProof; }

        Plan _plan;
        string _dir;
        float _t0, _prev = -1f, _nextLog, _prevShot = -1f;
        readonly StringBuilder _log = new StringBuilder();
        readonly StringBuilder _jlog = new StringBuilder();
        float _nextBurst; int _burstN;
        bool _done;
        float _now, _botT, _botAtk, _botJump, _levelT, _maxX, _stuckT;
        bool _shotA, _shotB;
        int _botCombo;
        float _botBack;
        float _botThrow, _botAway;
        float _foes;
        int _botLevel = -1, _routeAt;
        System.Collections.Generic.List<int> _route;
        readonly StringBuilder _botLog = new StringBuilder();
        bool _skipped, _dumped;
        static DebugHarness _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _instance = null; }

        public static void Ensure()
        {
            if (_instance != null) return;
            var go = new GameObject("Harness");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<DebugHarness>();
        }

        void Update()
        {
            if (_plan == null) return;
            if (_plan.fast) { Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0; }
            if (!_plan.keepMenu && !_skipped && MainMenu.I != null)
            {
                _skipped = true; _now = 0f;
                // route: stages to play one after another ("1-2,1-10,3-20"); otherwise startLevel (the world) and startStage
                if (!string.IsNullOrEmpty(_plan.route) && _route == null)
                {
                    _route = new System.Collections.Generic.List<int>();
                    foreach (string part in _plan.route.Split(',')) { var ws = part.Trim().Split('-'); if (ws.Length == 2) _route.Add(int.Parse(ws[0]) * 100 + int.Parse(ws[1])); }
                    if (_route.Count > 0) { _plan.startLevel = _route[0] / 100; _plan.startStage = _route[0] % 100; }
                }
                int wantStage = Mathf.Max(1, _plan.startStage);
                if (_plan.startLevel > 0 && (GameRoot.Level != _plan.startLevel || GameRoot.Stage != wantStage)) GameRoot.StartStage(_plan.startLevel, wantStage);
                else MainMenu.I.Skip();
            }
            // steady: every drawn frame advances the game by exactly 1/60 s, however long the editor takes, so recordings are repeatable
            if (_plan.steady && Time.captureFramerate != 60) Time.captureFramerate = 60;
            _now += PauseMenu.Paused ? Mathf.Min(Time.unscaledDeltaTime, 0.05f) : Time.deltaTime;
            if (!_plan.manual && GameInput.I != null && GameInput.I.Override == null) GameInput.I.Override = Provide;       // manual: the real keys, pad and on-screen buttons
            PlayerCombat.LogHits = _plan.logHits; PlayerCombat.TrapProof = _plan.trapProof;
            if (_plan.god && GameRoot.I != null && GameRoot.I.player != null) GameRoot.I.player.GrantInvuln(1f);      // scripted runs too, not only the bot
        }

        void Start()
        {
            _dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ClaudeBridge"));
            string file = Path.Combine(_dir, "autopilot.json");
            if (!File.Exists(file)) { enabled = false; return; }
            try { _plan = JsonUtility.FromJson<Plan>(File.ReadAllText(file)); File.Delete(file); }
            catch (Exception e) { Debug.LogError("[Harness] bad autopilot.json: " + e.Message); enabled = false; return; }
            if (_plan.steps == null) _plan.steps = new Step[0];
            _t0 = 0f;
            _log.Append("t,x,y,vx,vy,grounded,state,clip,enemies,hp\n");
            if (!_plan.manual && GameInput.I != null) GameInput.I.Override = Provide;
            Debug.Log("[Harness] autopilot running, " + _plan.steps.Length + " steps, quit at " + _plan.quitAt);
        }

        InputFrame Provide()
        {
            if (_plan.bot) return Bot();
            float now = _now - _t0;
            var f = new InputFrame();
            var player = GameRoot.I != null ? GameRoot.I.player : null;
            foreach (var s in _plan.steps)
            {
                bool started = now >= s.t && _prev < s.t;
                bool active = now >= s.t && now < s.t + Mathf.Max(s.dur, 0.0001f);
                switch (s.k)
                {
                    case "move": if (active) f.move += new Vector2(s.x, s.y); break;
                    case "jump": if (started) f.jumpDown = true; if (active) f.jumpHeld = true; break;
                    case "dash": if (started) f.dashDown = true; break;
                    case "light": if (started) f.lightDown = true; break;
                    case "heavy": if (started) f.heavyDown = true; break;
                    case "throw": if (started) f.throwDown = true; break;
                    case "enemy":      // put one enemy into the level: s = Grunt, Swordsman, Brute, Assassin, Guardian or Masked
                        if (!started) break;
                        var kind = s.s == "Swordsman" ? EnemyKind.Swordsman : s.s == "Brute" ? EnemyKind.Brute : s.s == "Assassin" ? EnemyKind.Assassin : s.s == "Guardian" ? EnemyKind.Guardian : s.s == "Masked" ? EnemyKind.Masked : EnemyKind.Grunt;
                        Enemy.Spawn(new Vector2(s.x, s.y), kind);
                        break;
                    case "ui":
                        if (!started) break;
                        switch (s.s)
                        {
                            case "play": if (MainMenu.I != null) MainMenu.I.Click(0); break;
                            case "settings": if (MainMenu.I != null) MainMenu.I.Click(1); break;
                            case "store": if (MainMenu.I != null) MainMenu.I.Click(2); break;
                            case "exit": if (MainMenu.I != null) MainMenu.I.Click(3); break;
                            case "back": Panels.Back(); break;
                            case "world": if (WorldSelect.Live != null) WorldSelect.Live.Select(Mathf.Clamp((int)s.x, 1, Progress.LevelCount) - 1); break;
                            case "diamonds": if (MainMenu.I != null) MainMenu.I.OpenStore(1); break;
                            case "controls": Settings.ControlScale = s.x; break;
                            case "hurt": if (GameRoot.I != null && GameRoot.I.combat != null) GameRoot.I.combat.TakeHit(s.x, -1, 0f); break;
                            case "slay": if (GameRoot.I != null && GameRoot.I.combat != null) GameRoot.I.combat.Slain(-1, true); break;
                            case "stage": if (StageSelect.Live != null) StageSelect.Live.Pick((int)s.x); break;
                            case "pickworld": if (WorldSelect.Live != null) WorldSelect.Live.Pick(); break;
                            case "map": if (MainMenu.I != null) MainMenu.I.OpenMap(Mathf.Max(1, (int)s.x)); break;
                            case "training": if (MainMenu.I != null) MainMenu.I.OpenStore(2); break;
                            case "clear": if (GameRoot.I != null) GameRoot.I.DebugClear(); break;
                            case "revive": if (GameRoot.I != null) GameRoot.I.Revive(); break;
                            case "chapter": if (MainMenu.I != null) MainMenu.I.Pick((int)s.x); break;
                            case "pause": PauseMenu.Pause(); break;
                            case "pausesettings": PauseMenu.Pause(); break;
                            case "resume": PauseMenu.Resume(); break;
                            case "tomenu": GameRoot.ToMainMenu(); break;
                        }
                        break;
                    case "spawn": if (started) Props.Spawn(s.s, null, s.x, s.y); break;      // put one of the Blender props into the level, to test it
                    case "tp": if (started && player != null) { player.Teleport(new Vector2(s.x, s.y)); GameRoot.I.cam.SnapTo(new Vector2(s.x, s.y)); } break;
                }
            }
            _prev = now;
            return f;
        }

        /// <summary>Plays the game badly but persistently: walks right, jumps what is in the way, hits whoever is near.</summary>
        InputFrame Bot()
        {
            var f = new InputFrame();
            var g = GameRoot.I;
            if (g == null || g.player == null || g.cleared || g.defeated) return f;
            var pc = g.player;
            float dt = Time.deltaTime;
            if (_plan.god) pc.GrantInvuln(1f);
            if (!pc.controlEnabled) { _botT += dt; if (_botT > 0.45f) { _botT = 0f; f.jumpDown = true; } return f; }      // skip the story text
            Vector2 p = pc.transform.position;
            Enemy near = null; float nd = 99f;
            foreach (var e in Enemy.All)
            {
                if (e == null || e.dead) continue;
                float d = e.transform.position.x - p.x;
                if (Mathf.Abs(e.transform.position.y - p.y) < 2.6f && Mathf.Abs(d) < Mathf.Abs(nd)) { nd = d; near = e; }
            }
            float reach = g.combat.Armed ? 1.9f : 1.15f;
            _botThrow -= dt;
            // the sword is out there somewhere: call it back once it has had a moment in whatever it hit
            if (g.combat.SwordAway) { _botAway += dt; if (_botAway > 1.1f && g.combat.SwordReady) { _botAway = 0f; f.throwDown = true; } }
            else _botAway = 0f;
            float mx = 1f;
            // standing in a trap: get out of it before anything else
            foreach (var h in Hazard.All)
            {
                if (h == null || !pc.grounded || h is FallingRock || h is SwingBlade || h is ArrowShot || !h.Danger(out Rect area)) continue;
                if (p.x < area.xMin - 0.2f || p.x > area.xMax + 0.2f || area.yMin > p.y + 1.5f || area.yMax < p.y - 0.2f) continue;
                f.move = new Vector2(p.x < area.center.x ? -1f : 1f, 0f);
                if (pc.grounded) { f.jumpDown = true; f.jumpHeld = true; _botJump = 0.3f; }
                return f;
            }
            // someone a few steps off on the same ground: throw the sword at him
            if (near != null && g.combat.Armed && !g.combat.Busy && _botThrow <= 0f && g.combat.ThrowReady >= 1f && Mathf.Abs(nd) > 3.5f && Mathf.Abs(nd) < 9f && Mathf.Abs(near.transform.position.y - p.y) < 0.6f && pc.grounded)
            {
                _botThrow = 4f;
                f.move = new Vector2(Mathf.Sign(nd) * 0.3f, 0f);
                f.throwDown = true;
                return f;
            }
            if (near != null && Mathf.Abs(nd) < reach + 0.4f)
            {
                _botAtk -= dt;
                if (_botAtk <= 0f)
                {
                    // a real player mixes in the heavy blow, which is the only thing that staggers the big ones and
                    // breaks a raised guard, and without a sword now and then picks a man up and throws him
                    _botCombo++;
                    if (near.Guarding || near.Armored) { if (!g.combat.Armed && g.combat.ThrowReady >= 1f && near.Throwable) f.throwDown = true; else f.heavyDown = true; }
                    else if (_botCombo % 9 == 0 && !g.combat.Armed && g.combat.ThrowReady >= 1f) f.throwDown = true;
                    else if (_botCombo % 5 == 0) f.heavyDown = true; else f.lightDown = true;
                    _botAtk = 0.2f;
                }
                f.move = new Vector2(Mathf.Sign(nd) * 0.3f, 0f);
                return f;
            }
            if (near != null && Mathf.Abs(nd) < 7f) mx = Mathf.Sign(nd);
            else if (!g.GateOpen && p.x > g.def.length - 9f)
            {
                // at the barred gate with enemies still about: go back for them
                float bd = 999f;
                foreach (var e in Enemy.All) if (e != null && !e.dead && Mathf.Abs(e.transform.position.x - p.x) < Mathf.Abs(bd)) bd = e.transform.position.x - p.x;
                if (bd < 900f) _botBack = 6f;
            }
            if (_botBack > 0f && !g.GateOpen) { _botBack -= dt; if (near == null || Mathf.Abs(nd) >= 7f) mx = -1f; } else _botBack = 0f;
            // a lever in reach that has not been thrown: hit it (it opens the gate ahead)
            foreach (var l in Lever.All)
            {
                if (l == null || l.on) continue;
                float lx = l.transform.position.x - p.x;
                if (Mathf.Abs(lx) > 1.1f || Mathf.Abs(l.transform.position.y - p.y) > 1.5f) continue;
                _botAtk -= dt;
                if (_botAtk <= 0f) { f.lightDown = true; _botAtk = 0.25f; }
                f.move = new Vector2(Mathf.Sign(lx) * 0.3f, 0f);
                return f;
            }
            // traps: jump the low ones, wait for a swinging blade to clear
            bool trap = false, wait = false;
            foreach (var h in Hazard.All)
            {
                if (h == null || h is FallingRock || !h.Danger(out Rect area)) continue;
                if (area.yMin > p.y + 1.5f || area.yMax < p.y - 0.2f) continue;
                float ahead = mx > 0f ? area.xMin - p.x : p.x - area.xMax;
                bool inside = p.x > area.xMin - 0.3f && p.x < area.xMax + 0.3f;
                if (inside) { trap = !(h is SwingBlade); continue; }
                if (ahead < -0.2f || ahead > 1.8f) continue;
                if (h is SwingBlade) wait = true; else trap = true;
            }
            if (wait && near == null) { f.move = Vector2.zero; return f; }
            f.move = new Vector2(mx, 0f);
            bool pit = pc.grounded && !Physics2D.Raycast(p + new Vector2(mx * 1.1f, 0.4f), Vector2.down, 2.6f, Layers.SolidMask);
            bool wall = Physics2D.Raycast(p + new Vector2(0f, 0.5f), new Vector2(mx, 0f), 0.9f, Layers.GroundMask);
            if (_botJump > 0f) { _botJump -= dt; f.jumpHeld = true; }
            else if ((pit || wall || trap) && pc.grounded) { f.jumpDown = true; f.jumpHeld = true; _botJump = 0.45f; }
            else if (!pc.grounded && wall && pc.Velocity.y < 0.5f) { f.jumpDown = true; f.jumpHeld = true; _botJump = 0.4f; }
            return f;
        }

        void BotWatch()
        {
            var g = GameRoot.I;
            if (g == null || g.player == null) return;
            int key = GameRoot.Level * 100 + GameRoot.Stage;
            if (_botLevel != key) { _botLevel = key; _levelT = 0f; _maxX = -99f; _stuckT = 0f; _shotA = _shotB = false; }
            float dt = Time.deltaTime;
            _levelT += dt;
            float x = g.player.transform.position.x;
            string shots = Path.Combine(_dir, "shots");
            string tag = GameRoot.Level + "-" + GameRoot.Stage;
            if (!_shotB && x > g.def.length * 0.55f) { _shotB = true; ScreenCapture.CaptureScreenshot(Path.Combine(shots, "stage_" + tag + ".png")); }
            // progress = moved on, or hurt someone; no progress for a long time = stuck
            float foes = 0f;
            foreach (var e in Enemy.All) if (e != null) foes += e.hp;
            if (x > _maxX + 0.5f || foes < _foes - 0.5f || !g.player.controlEnabled) _stuckT = 0f;
            if (x > _maxX) _maxX = x;
            _foes = foes;
            _stuckT += dt;
            bool stuck = _stuckT > 20f;
            if (!g.cleared && !g.defeated && !stuck) return;
            string status = g.cleared ? "CLEARED" : g.defeated ? "DEFEATED" : "STUCK";
            _botLog.Append("stage ").Append(tag).Append(' ').Append(status).Append(" time=").Append(_levelT.ToString("F1")).Append(" x=").Append(x.ToString("F1"))
                .Append(" of ").Append(g.def.length.ToString("F0")).Append(" hp=").Append(g.combat.hp.ToString("F0")).Append(" coins=").Append(Progress.Coins).Append(" enemiesLeft=").Append(Enemy.All.Count).Append(" enemies=").Append(g.def.enemies).Append('\n');
            File.WriteAllText(Path.Combine(_dir, "outbox", "bot.txt"), _botLog.ToString());
            if (!g.cleared) ScreenCapture.CaptureScreenshot(Path.Combine(shots, "stage_" + tag + (stuck ? "_stuck.png" : "_dead.png")));
            _botLevel = -1;
            if (_route != null && ++_routeAt < _route.Count) GameRoot.StartStage(_route[_routeAt] / 100, _route[_routeAt] % 100);
            else if (_route == null && _plan.allLevels && (GameRoot.Stage < Stages.PerWorld || GameRoot.Level < Progress.LevelCount))
                GameRoot.StartStage(GameRoot.Stage < Stages.PerWorld ? GameRoot.Level : GameRoot.Level + 1, GameRoot.Stage < Stages.PerWorld ? GameRoot.Stage + 1 : 1);
            else _plan.quitAt = 0f;
        }

        void LateUpdate()
        {
            if (_plan == null || _done) return;
            if (_plan.bot) BotWatch();
            float now = _now - _t0;
            if (!_dumped && now > 1.2f && GameRoot.I != null && GameRoot.I.def != null)
            {
                // where the interactive things of this region are, so a scripted test can walk up to them
                _dumped = true;
                var sb = new StringBuilder("level " + GameRoot.Level + "\n");
                foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                    if (mb is Breakable || mb is Hazard || mb is Climbable || mb is MovingPlatform || mb is BreakableFloor || mb is Lever || mb is Gate)
                        sb.Append(mb.GetType().Name).Append(' ').Append(mb.name).Append(' ').Append(mb.transform.position.x.ToString("F1")).Append(' ').Append(mb.transform.position.y.ToString("F1")).Append('\n');
                File.WriteAllText(Path.Combine(_dir, "outbox", "layout.txt"), sb.ToString());
            }
            var p = GameRoot.I != null ? GameRoot.I.player : null;
            if (p != null && now >= _nextLog)
            {
                _nextLog = now + 0.05f;
                Vector2 pos = p.transform.position, v = p.Velocity;
                _log.Append(now.ToString("F2")).Append(',').Append(pos.x.ToString("F2")).Append(',').Append(pos.y.ToString("F2")).Append(',')
                    .Append(v.x.ToString("F1")).Append(',').Append(v.y.ToString("F1")).Append(',').Append(p.grounded ? 1 : 0).Append(',')
                    .Append(p.state).Append(',').Append(p.anim.Current).Append(',').Append(Enemy.All.Count).Append(',').Append(p.GetComponent<PlayerCombat>().hp.ToString("F0")).Append('\n');
            }
            if (_plan.noEnemies && Enemy.All.Count > 0 && (_plan.enemiesFrom <= 0f || now < _plan.enemiesFrom))     // enemiesFrom: after this time, enemies put in by the script stay
            {
                foreach (var e in Enemy.All.ToArray()) if (e != null) Destroy(e.gameObject);
                Enemy.All.Clear();
            }
            bool inBurst = (_plan.burstFrom >= 0f && now >= _plan.burstFrom && now <= _plan.burstTo) || (_plan.burst2From >= 0f && now >= _plan.burst2From && now <= _plan.burst2To);
            if (inBurst && now >= _nextBurst)
            {
                // a run of consecutive frames, to look at a movement pose by pose
                _nextBurst = now + _plan.burstEvery;
                ScreenCapture.CaptureScreenshot(Path.Combine(_dir, "shots", "burst_" + (_burstN++).ToString("D3") + ".png"));
            }
            if (_plan.joints && p != null)
            {
                // every frame: where the head, hands, feet and hips are relative to the character, to measure how smoothly they move
                if (_jlog.Length == 0) _jlog.Append("t,dt,clip,hx,hy,lhx,lhy,rhx,rhy,lfx,lfy,rfx,rfy,px,py\n");
                var root = p.transform; var rg = p.rig;
                _jlog.Append(now.ToString("F4")).Append(',').Append(Time.deltaTime.ToString("F4")).Append(',').Append(p.anim.Current);
                foreach (var tr in new[] { rg.joints[(int)J.Head], rg.handL, rg.handR, rg.joints[(int)J.FootL], rg.joints[(int)J.FootR], rg.joints[(int)J.Hips] })
                {
                    Vector3 lp = tr.position - root.position;
                    _jlog.Append(',').Append(lp.x.ToString("F4")).Append(',').Append(lp.y.ToString("F4"));
                }
                _jlog.Append('\n');
            }
            if (_plan.shots != null)
            {
                foreach (float st in _plan.shots)
                {
                    if (now >= st && _prevShot < st)
                        ScreenCapture.CaptureScreenshot(Path.Combine(_dir, "shots", "auto_" + st.ToString("F1").Replace('.', '_') + ".png"));
                }
                _prevShot = now;
            }
            if (now >= _plan.quitAt)
            {
                _done = true;
                Time.captureFramerate = 0;
                File.WriteAllText(Path.Combine(_dir, "outbox", "telemetry.csv"), _log.ToString());
                if (_plan.joints) File.WriteAllText(Path.Combine(_dir, "outbox", "joints.csv"), _jlog.ToString());
                UnityEditor.EditorApplication.isPlaying = false;
            }
        }
    }
}
#endif

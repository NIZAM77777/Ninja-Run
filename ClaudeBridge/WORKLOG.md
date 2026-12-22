# Work log — 16 Nov evening request (stages, upgrades, tougher enemies, deadly traps, sword throw, no pistol)

Plan (tasks #37-#44). Tick here as each lands, so a continued session can pick up.

- [x] Progress.cs: per-stage stars (8 x 20), WorldOpen at 30 stars, Upgrades (fist, sword, throw recharge, health)
- [x] Level/Stages.cs: per-stage LevelDef (length, enemies, traps, power), boss kinds per world; Levels.Lay uses def.stage/traps/gapChance
- [x] GameRoot: Stage, StartStage, rewards, stars, death rules (traps and pits kill)
- [x] Enemy: per-stage power, guard/counter/armor, bosses not stun-lockable
- [x] Combat: upgrade multipliers, throw recharge, pistol removed, Slain()
- [x] ThrownSword: stays through the belly (follows hips), manual recall only, rip-out blood
- [x] Hazard: one touch kills
- [x] UI (checked by screenshot): StageSelect (new), WorldSelect cards, LevelClear/Defeated, Store UPGRADES tab, HUD label, Throw button recharge ring, no Fire button
- [x] DebugHarness/ProgressTools: startStage, bot vs guards
- [x] Tests, APK, docs (claude/little-ninja-progress.md, claude/little-ninja-build-plan.md)

## Finished 16 Nov, 19:30

- APK rebuilt: Builds/Android/LittleNinja.apk, 24,420,802 bytes (24.4 MB).
- Last fixes: thrown sword turned broadside to the camera (it was seen edge-on, a hairline) and set at the depth of the enemy's body so the body hides the middle of the blade; advice lines moved to the top of the screen, clear of the stick and buttons.
- Editor save left as a new game (stage 1-1, no coins, no training).
- Not done: play on a phone; difficulty judged by a person; bosses with moves of their own.

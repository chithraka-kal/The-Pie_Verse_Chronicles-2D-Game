# The Pie-Verse Chronicles — Project Log & AI Agent Guide

> **Living journey log for both the developer and AI agents.**

---

## Rules for Using This File (READ FIRST)

1. **Single Living Document:** Do **NOT** rewrite this file from scratch and do **NOT** create separate log/plan files for new phases.
2. **Append-Only Phases:** When a phase finishes or a new phase begins, add a horizontal break line (`---`) at the bottom and start the next phase section (`## Phase N: ...`). Keep all previous history intact.
3. **Tick Off Completed Work:** Use markdown checklists (`- [ ]` → `- [x]`) to track progress within each phase.
4. **Log Every Decision:** Record every architectural, organizational, or design decision (and *why* it was made) under a **Decisions** subsection so future sessions and AI agents never undo or contradict past choices.
5. **Unity Safety Rules (Never Break the Game):**
   - **Always move `.meta` files together with their assets/scripts.** Unity tracks references by GUID inside `.meta`, not by file path.
   - **Never rename `MonoBehaviour` class names or public/`[SerializeField]` field names** without explicitly migrating all scenes and prefabs — doing so breaks Inspector bindings or resets values.
   - **Always verify GUID usage** across `.unity`, `.prefab`, `.controller`, and `.asset` files before deleting any asset or script.

---

## Project Context

- **Engine:** Unity `2021.3.39f1` (URP 2D, New Input System + legacy UI/Input mix).
- **Roadmap:** Targeting **5 levels** total.
- **Current Level Status:**
  - `Level 1 - City`: Half-cooked (in progress).
  - `Level 2 - Underground Tunnels`: Demo release (mostly done, active development).
  - `Level 3`, `Level 4`, `Level 5`, `Level 7`, `GameplayScene`: Copies from previous levels kept as starting templates for future development — do not treat their disabled status in Build Settings as an error.

---

## Phase 0: Initial Deep Scan & Architecture Review (2026-12-14)

### Architecture Assessment

**Strengths**
- **Component-based combat core:** `Damageable`, `Attack`, `TouchingDirections`, and `DetectionZone` are decoupled and reusable (`Knight.cs` is reused cleanly across 12 enemy prefabs such as `Slime Blue`, `TikToker`, `Koha`, etc.).
- **Animator `StateMachineBehaviour`s:** `SetBoolBehaviour`, `SetFloatBehaviour`, `FadeRemoveBehaviour`, and `PlayOneShotBehaviour` keep animation timing cleanly separated from gameplay scripts.

**Weaknesses / Tech Debt**
- **Mixed Input Systems:** `PlayerController` and `UIManager` use `UnityEngine.InputSystem`, while `PauseMenu` and `Elevator` use legacy `Input.GetKeyDown(...)`.
- **Tight coupling in `TouchingDirections`:** Directly depends on both `PlayerController` and `Knight` to determine facing direction.
- **Cross-scene Game Over via `PlayerPrefs`:** `PlayerRespawn.TriggerGameOver()` sets `PlayerPrefs("ShowGameOver", 1)` and loads `MainMenu`, where `MenuManager` waits 2 frames to display the panel. This causes `GameOverUI.Retry()` to reload `MainMenu` instead of the level.
- **Duplicate/overlapping scripts:** `LevelMove.cs` (unused) and `LevelMove_Ref.cs` (used in 5 scenes) are identical copies; `StartGameButton.cs` duplicates `MenuManager.cs`.
- **Console noise:** Leftover `Debug.Log` / `print` calls across gameplay scripts (especially `Attack.cs`).

### File Organization Assessment
- **Flat `Assets/Scripts/`:** 33 scripts sit directly in `Assets/Scripts/` without domain subfolders.
- **Loose root assets in `Assets/`:**
  - `MainMenuButton.controller` and `QuitButton.controller` sit in `Assets/` root (GUID scan confirmed these are referenced by `Level 2 - Underground Tunnels.unity`, while the identically named ones in `Assets/Animations/` are referenced by `MainMenu.unity`).
  - `InputSystem.inputsettings.asset`, `URP.asset`, `URP_Renderer.asset`, and `UniversalRenderPipelineGlobalSettings.asset` sit loose in `Assets/` instead of `Assets/Settings/`.
- **Fragmented folders:** Prefabs spread across `Prefabs/`, `Objects/`, `Managers/`, `UI/`, `Characters/`; audio spread across `Audio/`, `My SFX/`, `SFX/`, `SFX 2/`.
- **Git hygiene:** `.gitignore` properly ignores `Library/`, `Temp/`, `Logs/`, `UserSettings/`.

### Confirmed Bugs Found

**Critical / Broken Logic**
1. **`PlayerController.FlipTorchLight()`:** Inverted null check (`if (torchLight != null) return;`) prevents flipping when assigned and throws `NullReferenceException` when null. Also called *before* `_isFacingRight` is updated.
2. **`PlayerController.onTorchOn()`:** `torchAudioSource.PlayOneShot(...)` runs outside `if (context.started)`, playing the toggle sound 3× per press (`started`, `performed`, `canceled`).
3. **`PlayerRespawn.CustomHitLogic()`:** Replaces `Damageable.Hit()` and bypasses invincibility frames, allowing rapid multi-heart drain (including during the 1.5s respawn delay).
4. **`GameOverUI.Retry()`:** Reloads the active scene (`MainMenu` when triggered via `PlayerRespawn`), instead of retrying the level the player died in.
5. **`PauseMenu.Retry()`:** Static `gameIsPaused` is never reset to `false` on retry, causing the next Escape press after retrying to call `Resume()` instead of `Pause()`.
6. **`UIManager.OnExitGame()`:** Missing `using UnityEngine.SceneManagement;` — fails to compile on WebGL builds.
7. **`DoorTrigger.cs`:** Uses 3D `OnTriggerEnter(Collider)` / `OnTriggerExit(Collider)` in a 2D game (currently unused).

**Medium / Edge-Case Bugs**
8. **`Projectile.cs`:** Missing braces on `if (gotHit)` causes `Destroy(gameObject)` to execute even if the hit was rejected.
9. **`ProjectileLauncher.cs`:** Operator precedence bug `origScale.x * transform.localScale.x > 0 ? 1 : -1` forces scale X to `±1` instead of preserving `origScale.x`.
10. **`DetectionZone.cs`:** Lowercase `awake()` is never called by Unity (`col` is dead code).
11. **`HealthPickup.cs` & `HeartPickup.cs`:** No `CompareTag("Player")` check — enemies with `Damageable` can collect player pickups.
12. **Missing null checks:**
    - `Damageable.cs`: `CharacterEvents.characterDamaged.Invoke(...)` and `characterHealed(...)` lack `?.`.
    - `PlayerRespawn.cs`: `respawnPoint.position` not null-checked (and `CharacterEvents.characterDamaged?.Invoke`).
    - `HealthBar.cs`: `Start()` accesses `playerDamageable` without checking null.
    - `FlyingEye.cs`: `waypoints[waypointNum]` not guarded against empty list; `OnEnable` adds `OnDeath` listener without `OnDisable` removal.
    - `UIManager.cs`: `Awake()` unconditionally overwrites Inspector-assigned `gameCanvas` with `FindObjectOfType<Canvas>()`.
    - `PauseMenu.cs`: `soundObject.SetActive(...)` not null-checked.

---

## Phase 1: Safe Project Cleanup & Bug Fixes (2026-12-14)

### Decisions
- **Preserve all Unity GUIDs and serialized names:** Every moved file is moved together with its `.meta` file. No `MonoBehaviour` class names or serialized field names are changed.
- **Keep unused reusable scripts (`DoorTrigger.cs`, `ProjectileLauncher.cs`):** Fix their bugs and organize them rather than deleting, in case they are used in Levels 1–5.
- **Remove exact unused duplicate `LevelMove.cs`:** Confirmed 0 GUID references across the entire project (`LevelMove_Ref.cs` is the identical script wired into 5 scenes).
- **Do not delete root `MainMenuButton.controller` / `QuitButton.controller`:** GUID scan proved `Level 2 - Underground Tunnels.unity` references them. Move them (with `.meta`) to `Assets/Animations/PauseMenu/` so they don't collide with `Assets/Animations/` MainMenu controllers.
- **Move loose settings assets to `Assets/Settings/`:** Move `InputSystem.inputsettings.asset`, `URP.asset`, `URP_Renderer.asset`, and `UniversalRenderPipelineGlobalSettings.asset` (with `.meta`) into `Assets/Settings/`.
- **Fix `GameOverUI.Retry()` cleanly without changing scene flow:** Save `LastPlayedScene` build index in `PlayerPrefs` inside `PlayerRespawn.TriggerGameOver()` so clicking `Retry` from the MainMenu Game Over screen reloads the level the player actually died in (falling back to the active scene if `Retry` is used in-level).

### Plan
- [x] Create `PROJECT_LOG.md` with rules, project context, Phase 0 review, and Phase 1 plan
- [x] Verify GUID references of loose root files in `Assets/`
- [x] Organize `Assets/Scripts/` into clean domain subfolders (with `.meta` files)
- [x] Move loose root controllers & URP/Input settings assets (with `.meta` files) and remove unused duplicate `LevelMove.cs`
- [x] Fix all confirmed critical and medium bugs in C# scripts
- [x] Clean up leftover `Debug.Log`/`print` spam and formatting for readability
- [x] Verify all edits, check GUID integrity, and update `PROJECT_LOG.md`

### Phase 1 Completed Changes
- **New `Assets/Scripts/` layout** (all `.meta` GUIDs preserved):
  - `Player/`: `PlayerController.cs`, `PlayerRespawn.cs`, `GroundCheck.cs`
  - `Enemies/`: `Knight.cs`, `FlyingEye.cs`, `DetectionZone.cs`
  - `Combat/`: `Damageable.cs`, `Attack.cs`, `Projectile.cs`, `ProjectileLauncher.cs`, `TouchingDirections.cs`, `AnimationStrings.cs`
  - `Environment/`: `Checkpoint.cs`, `DoorTrigger.cs`, `Elevator.cs`, `FallingPlatform.cs`, `HealthPickup.cs`, `HeartPickup.cs`, `LevelMove_Ref.cs`, `ParallaxEffect.cs`, `Traps.cs`
  - `UI/`: `AutoScroll.cs`, `GameOverUI.cs`, `HealthBar.cs`, `HealthText.cs`, `HoverPopUp.cs`, `MenuManager.cs`, `PauseMenu.cs`, `StartGameButton.cs`, `UIManager.cs`
  - `Audio/`: `CarUIClickSound.cs`, `MusicPlayer.cs`, `SoundTrigger.cs`
  - Existing folders kept as-is: `DialogSystem/DBox1/`, `Events/`, `StateMachine/`
- **Root `Assets/` cleanup** (all `.meta` GUIDs preserved):
  - Moved `MainMenuButton.controller` & `QuitButton.controller` → `Assets/Animations/PauseMenu/`
  - Moved `InputSystem.inputsettings.asset`, `URP.asset`, `URP_Renderer.asset`, `UniversalRenderPipelineGlobalSettings.asset` → `Assets/Settings/`
  - Deleted unused duplicate `Assets/Scripts/LevelMove.cs` (+ `.meta`)
- **Bugs fixed (12 total):**
  - `PlayerController.cs`: Fixed inverted null check + facing order in `FlipTorchLight()`; moved torch toggle audio inside `context.started`.
  - `Damageable.cs`: Exposed `IsInvincible` & `TriggerInvincibility()`; added `?.` null checks on `CharacterEvents` and `damageableDeath`.
  - `PlayerRespawn.cs`: Respected invincibility frames + `isRespawning` guard; added `initialPosition` fallback when `respawnPoint` is null; saved `LastPlayedScene` before loading `MainMenu`.
  - `GameOverUI.cs`: `Retry()` now reloads `LastPlayedScene` when invoked from `MainMenu` and resets `PauseMenu.gameIsPaused`.
  - `PauseMenu.cs`: Reset `gameIsPaused = false` on `Retry()`; added null checks on `pauseMenuUI` & `soundObject`.
  - `UIManager.cs`: Added `using UnityEngine.SceneManagement;`; only falls back to `FindObjectOfType<Canvas>()` when `gameCanvas == null`.
  - `MenuManager.cs`: Replaced C# `?.` on Unity `GameObject`s with `!= null` checks; `BackToMenu()` now also hides `gameOverPanel`.
  - `HealthBar.cs`: Guarded `Start()` when `playerDamageable == null`.
  - `Projectile.cs`: Added missing braces around `if (gotHit)`.
  - `ProjectileLauncher.cs`: Preserved `Mathf.Abs(origScale.x)` when flipping projectile direction.
  - `DetectionZone.cs`: Removed dead lowercase `awake()` & unused `col`; null-safe `noCollidersRemain?.Invoke()`.
  - `FlyingEye.cs`: Guarded empty `waypoints` & null `biteDetectionZone`; added `OnDisable()` listener cleanup.
  - `HealthPickup.cs` & `HeartPickup.cs`: Restricted pickup to `CompareTag("Player")`.
  - `DoorTrigger.cs`: Fixed 3D `OnTriggerEnter`/`Exit(Collider)` → 2D `OnTriggerEnter2D`/`Exit2D(Collider2D)` with null check.
  - `Attack.cs`, `Knight.cs`, `LevelMove_Ref.cs`: Removed noisy `Debug.Log`/`print` spam.
- **Verification:** Confirmed 0 missing `.meta` files, 0 orphaned `.meta` files, and 0 brace/paren mismatches. Next step: open Unity Editor to let it auto-generate `.meta` files for the new subfolders and playtest Level 2 & MainMenu.

---

## Phase 2: World Map & Content Bible Setup (2026-12-14)

### Decisions
- **Separate creative content from dev log:** Created `GAME_CONTENT.md` to hold the world map, 5-level progression, story, characters, and dialogue plans, while keeping `PROJECT_LOG.md` focused on engineering phases, tasks, and decisions.
- **Locked 5-level world progression:**
  1. `Level 1 - City` → sewers exit →
  2. `Level 2 - Underground Tunnels` (tunnels → underground cave → climb/ascend out) →
  3. `Level 3 - Jungle` (abandoned ancient Mayan/alien-linked city → temple portal) →
  4. `Level 4 - Alien World` →
  5. `Level 5 - Digital Realm` (finale).

### Plan
- [x] Create `GAME_CONTENT.md` with the 5-level map plan and transition flow
- [x] Add demo story, characters, dialogue quotes, and 9 mysteries (Levels 1–2) to `GAME_CONTENT.md`
- [ ] Add story continuation for Levels 3–5 (Jungle/Ancient City, Alien World, Digital Realm, Chanux Bro arc) when ready


---

## Phase 3: Level 3 — Jungle & Abandoned Ancient City (2026-12-29)

### Decisions
- **Keep scene filename `Assets/Scenes/Level 3 - Forest.unity`:** Preserves existing GUID and Build Settings references while developing the Jungle & Ancient Mayan/Alien City theme.
- **Hybrid Art Pipeline (Existing + Custom Pixel Art):** Reused `ForestTiles` (`Tileset_0..41`), `Decors.png`, `BG1/BG2/BG3`, and `WaterSimple.prefab`, combined with 5 custom 16-bit pixel-art sprites generated into `Assets/Art/pi/Paletts/ForestLevel/` (`mayan_pillar.png`, `temple_arch.png`, `alien_portal.png`, `jungle_vines.png`, `jungle_spikes.png`) configured at 16 PPU / Point filter.
- **Unity Editor Scene Builder (`Assets/Editor/Level3JungleBuilder.cs`):** Built an idempotent menu command (`Tools/Pie-Verse/Build Level 3 (Jungle)`) rather than hand-editing `.unity` YAML, ensuring valid Tilemap/CompositeCollider2D geometry, PrefabInstances, URP 2D Lights, and clean copy of `Canvas DBOX` + `Pause Canvas` from Level 2.
- **Physics-verified platforming:** Set Player `jumpImpulse = 6.5f` (matching Level 2) and bounded all step-ups to ≤ 2 tiles and gaps to ≤ 3 tiles.

### Plan
- [x] Generate custom pixel-art sprites in `Assets/Art/pi/Paletts/ForestLevel/` (`mayan_pillar`, `temple_arch`, `alien_portal`, `jungle_vines`, `jungle_spikes`)
- [x] Add `Assets/Scripts/Environment/PortalPulse.cs` for animated portal bobbing and 2D light pulsing
- [x] Create `Assets/Editor/Level3JungleBuilder.cs` (`Tools/Pie-Verse/Build Level 3 (Jungle)`) covering all 4 zones (Cave Exit, Jungle Canopy & River, Ancient Mayan/Alien City, Temple Interior & Alien Portal), 3 checkpoints, enemies + waypoints, hazards + pit kill-zone, 4 dialogue beats, URP 2D lighting, audio, and Build Settings enablement
- [x] Update `GAME_CONTENT.md` with Level 3 progression and dialogue beats
- [x] Run `Tools -> Pie-Verse -> Build Level 3 (Jungle)` in the open Unity Editor (built cleanly; portal targets Level 4 at build index 2)
- [x] Measured `Level 2 - Underground Tunnels.unity` (646 tiles wide × 131 tiles tall, 5 checkpoints, 16 pickups, 19 water bodies, 93 lights) and scaled `Level3JungleBuilder.cs` to match: **8 full chapters (~660 tiles wide, ~42 tiles of vertical climb/descent)** including vertical cave shaft ascent, 3-tier waterfall river gorge + sunken grotto, Mayan causeway & sunken plaza, 5-tier Stepped Mayan Pyramid + 2-level underground catacombs, abyssal sky-bridge chasm, enclosed Temple Trap Gauntlet, and Grand Sanctum Guardian Arena (`11 MovingPlatforms`, `56 enemies` incl. `24 Koha` squads, `16 HealthPickups`, `7 Checkpoints`, `18 WaterSimple` pools, `~65 URP 2D Lights`, `47 traps/falling bridges`, `5 dialogue beats`)
- [ ] Re-run `Tools -> Pie-Verse -> Build Level 3 (Jungle)` in Unity and playtest the full 8-chapter Level 3


---

## Phase 4: Level 4 — Alien World (2026-12-29)

### Decisions
- **Match Level 2 & Level 3 Epic Scale:** Built an 8-chapter, ~665-tile-wide Alien World (`Assets/Editor/Level4AlienWorldBuilder.cs`, menu `Tools/Pie-Verse/Build Level 4 (Alien World)`) with deep cosmic violet/indigo tilemap & parallax tinting, neon cyan/magenta URP 2D lights shifting to emerald-green in Chapters 7–8 as Chanux Bro's Digital Realm bleeds in.
- **Custom Alien Pixel-Art Assets:** Created 6 crisp 16-bit sprites in `Assets/Art/pi/Paletts/AlienLevel/` (`alien_crystal`, `alien_obelisk`, `alien_flora`, `plasma_spikes`, `crashed_saucer`, `digital_gateway`) at 16 PPU / Point filter.
- **Audio & Build Settings:** Wired `Assets/Audio/sci_fi_platformer02.ogg` as BGM + localized cosmic/reactor ambience; auto-enables `Level 4 - Alien World.unity` and `Level 5 - DIgital Relm.unity` in Build Settings and wires the `DigitalRealmGateway` (`LevelMove_Ref`) directly to Level 5.

### Plan
- [x] Generate 6 custom Alien World pixel-art sprites in `Assets/Art/pi/Paletts/AlienLevel/`
- [x] Create `Assets/Editor/Level4AlienWorldBuilder.cs` (`Tools/Pie-Verse/Build Level 4 (Alien World)`) with 8 chapters, 12 moving plasma platforms, 56 enemies (Koha, Slime Blue, FlyingEye, BatEnemy), 7 checkpoints, 16 pickups, 5 story dialogue beats, and Digital Realm Gateway -> Level 5
- [x] Update `GAME_CONTENT.md` with Level 4 progression and story beats
- [ ] Run `Tools -> Pie-Verse -> Build Level 4 (Alien World)` in Unity and playtest


---

## Phase 5: Level 5 — Digital Realm (Grand Finale) (2026-12-29)

### Decisions
- **Full Scene Rig Bootstrap:** Discovered `Assets/Scenes/Level 5 - DIgital Relm.unity` was a bare 5.5 KB scene containing only `Main Camera`. `Level5DigitalRealmBuilder.cs` automatically bootstraps `Player`, `Main Camera` + `Virtual Camera` (re-wired to `Player`), `GameCanvas`, `UIManager`, `Global Light 2D`, `BG1/BG2/BG3`, `EventSystem`, `Music`, `Canvas DBOX`, and `Pause Canvas` cleanly.
- **Custom Cyber Art + Developer's Existing Pie-Verse Assets:** Generated 6 16-bit cyber sprites in `Assets/Art/pi/Paletts/DigitalLevel/` (`server_tower`, `data_pillar`, `firewall_spikes`, `cyber_gate`, `glitch_block`, `victory_core`) and integrated `Assets/Art/pi/chanux bro.png` (giant holographic arena overseer), `chanux orb.png`, and `cerkit_card.png`.
- **Campaign Completion Loop:** `PieVerse_VictoryCore` (`LevelMove_Ref`) transitions cleanly back to `MainMenu` (enabled in Build Settings alongside Level 5).

### Plan
- [x] Generate 6 custom Digital Realm pixel-art sprites in `Assets/Art/pi/Paletts/DigitalLevel/`
- [x] Create `Assets/Editor/Level5DigitalRealmBuilder.cs` (`Tools/Pie-Verse/Build Level 5 (Digital Realm)`) with automatic bare-scene rig bootstrap, 8 chapters (~670 tiles wide), 12 moving `glitch_block` platforms, 57 enemies (incl. 4-Koha Core Enforcer finale), holographic Chanux Bro, 7 checkpoints, 16 pickups, 5 finale dialogue beats, and `PieVerse_VictoryCore` -> `MainMenu`
- [x] Update `GAME_CONTENT.md` with Level 5 finale progression and story beats
- [ ] Run `Tools -> Pie-Verse -> Build Level 5 (Digital Realm)` in Unity and playtest the full Level 3 -> 4 -> 5 campaign!


---

## Phase 6: Distinct Vivid Tilesets & Backgrounds Across Levels 3, 4 & 5 (2026-12-29)

### Decisions
- **Eliminate shared-tileset look across Levels 3–5** by scanning all existing tile palettes in `Assets/Art/pi/Paletts/` and `Assets/Art/pi/backgrounds/` (all verified 1:1 Unity Grid PPU: `ForestTiles` 16 PPU, `basement_tile` 48 PPU, `indusrialTiles2/Tileset2` 128 PPU):
  - **Level 3 — Jungle & Mayan City**: `ForestTiles` (grass/cave) for Jungle Chapters 1–3, transitioning into **`UndergroundLevel/Basement/basement_tile` mossy ancient stone bricks (`54, 59, 0..3, 40..43, 66..67`)** for the Mayan City, Great Pyramid & Temple Chapters 4–8.
  - **Level 4 — Alien World**: **`UndergroundLevel/Basement/basement_tile` cosmic violet-indigo stone** for Chapters 1–6 + vivid hand-drawn crystals from **`UndergroundLevel/Cystals/`** (`crystal_violet2`, `crystal_blue1`, `crystal_red-pink2`, `crystal_lime2`) + **`Mushroom_Cave_L1/L3/L4`** parallax backgrounds, glitching into **`CityLevel/indusrialTiles2/Tileset2`** bolted cyber-steel plates in Chapters 7–8.
  - **Level 5 — Digital Realm**: Pure **`CityLevel/indusrialTiles2/Tileset2`** bolted cyber-steel mainframe plates (`3..25, 60..62`) for Chapters 1–6 + **`City/BG1..BG3`** parallax backgrounds, switching to **crimson-red hazard-striped Firewall blocks (`Tileset2_33..55, 63..65`)** for Chapters 7–8!
- Added one-click **`Tools/Pie-Verse/Build ALL Levels (3, 4 & 5)`** menu command to rebuild all three scenes in one pass.

### Plan
- [x] Scan all tile palettes, PPU settings, and backgrounds across `Assets/`
- [x] Upgrade `Level3JungleBuilder.cs`, `Level4AlienWorldBuilder.cs`, and `Level5DigitalRealmBuilder.cs` with distinct vivid tilesets, crystals, and parallax backgrounds
- [x] Add `Tools/Pie-Verse/Build ALL Levels (3, 4 & 5)` convenience command
- [ ] Run `Tools -> Pie-Verse -> Build ALL Levels (3, 4 & 5)` in Unity to apply the new tiles across all 3 scenes


---

## Phase 7: Main Menu Level Map Wiring (2026-12-29)

### Decisions
- **Safe State Reset on Level Load:** Updated `MenuManager.LoadLevel(string levelName)` to reset `ShowGameOver`, `Time.timeScale = 1f`, and `PauseMenu.gameIsPaused = false` before loading the selected scene.
- **Persistent Button Wiring (`Assets/Editor/MainMenuLevelMapWirer.cs`):** Added `Tools/Pie-Verse/Wire MainMenu Level Map` to add clickable `Button` components (with hover/press tint and `Button Audio` SFX) to all 5 cards under `LevelSelectPanel` (`Level` → `Level 1 - City`, `Level (1)` → `Level 2 - Underground Tunnels`, `Level (2)` → `Level 3 - Forest`, `Level (3)` → `Level 4 - Alien World`, `Level (4)` → `Level 5 - DIgital Relm`) and enable all 5 levels + `MainMenu` in Build Settings.

### Plan
- [x] Update `MenuManager.LoadLevel(string levelName)` to reset pause and Game Over state cleanly
- [x] Create `Assets/Editor/MainMenuLevelMapWirer.cs` (`Tools/Pie-Verse/Wire MainMenu Level Map`)
- [ ] Run `Tools -> Pie-Verse -> Wire MainMenu Level Map` in Unity and test clicking all 5 levels from the Level Map screen


---

## Phase 8: Level Unlock Progression System (2026-12-29)

### Decisions
- **PlayerPrefs-backed `LevelProgress` (`Assets/Scripts/Environment/LevelProgress.cs`):** Defaults `HighestUnlockedLevel = 1` so only Level 1 is accessible for a new player.
- **Automatic Next-Level Unlock on Completion (`LevelMove_Ref.cs`):** Calls `LevelProgress.UnlockNextLevelForCurrentScene()` when the player enters any level's exit/portal trigger (Level 1 → unlocks 2, Level 2 → unlocks 3, Level 3 → unlocks 4, Level 4 → unlocks 5), working across all 5 levels without extra per-scene Inspector setup.
- **Visual & Functional Lock Enforcement (`MenuManager.cs`):** `RefreshLevelButtons()` runs on `Start()` and `OpenLevels()`, disabling locked cards (`Button.interactable = false`), dimming their artwork, and appending `[LOCKED]` to their labels. `LoadLevel()` also guards against loading any locked scene.
- **Editor Debug Helpers (`MainMenuLevelMapWirer.cs`):** Added `Tools/Pie-Verse/Reset Level Unlocks (Only Level 1)` and `Tools/Pie-Verse/Unlock All Levels (Debug)` for quick testing.

### Plan
- [x] Create `Assets/Scripts/Environment/LevelProgress.cs`
- [x] Hook `LevelProgress.UnlockNextLevelForCurrentScene()` into `Assets/Scripts/Environment/LevelMove_Ref.cs`
- [x] Update `Assets/Scripts/UI/MenuManager.cs` to lock/dim inaccessible cards and guard `LoadLevel()`
- [x] Add `LevelProgress.DevUnlockAll = true` development toggle (flip to `false` for release to enforce sequential 1→5 unlocks)
- [x] Enhance `MainMenuLevelMapWirer.cs` to capture real 1280×720 in-game camera screenshots (`level3 ss.png`, `level4 ss.png`, `level5 ss.png` in `Assets/Art/pi/Main Menu/Level Map/`) matching `level1 ss.png` & `level2 ss.png`, and assign them to the Level Map cards in `MainMenu.unity`
- [ ] Run `Tools -> Pie-Verse -> Wire MainMenu Level Map` in Unity to capture previews and wire all 5 Level Map cards


---

## Phase 9: Reusable Boss Fight System & End-of-Level Boss Arenas (2026-12-29)

### Decisions
- **Same-Scene Boss Arenas:** Placed boss arenas directly at the end of each level (avoiding loading hitches, preserving instant Checkpoint respawns, and keeping Build Settings cleanly 1:1 with the 5 levels).
- **Reusable Boss Framework (`Assets/Scripts/Boss/`):**
  - `BossController.cs`: Multi-phase 2D boss AI (Chase, Telegraph Dash, Leap Slam, and Energy Volley; enters Enraged Phase 2 at ≤ 50% HP with faster attacks & 3-bolt volleys).
  - `BossProjectile.cs`: Aimed energy bolt projectile damaging Player and despawning on Ground/Player.
  - `BossHealthBarUI.cs`: Self-building top-center Boss Health Bar HUD on `GameCanvas` with live HP, name, and `[ENRAGED]` indicator.
  - `BossArenaController.cs`: Locks entrance barrier, switches Cinemachine to `BossVirtualCamera`, plays Boss BGM, hides exit portal (`LevelMove_Ref`) until boss is defeated, and auto-resets Boss HP/barrier/camera/BGM if Kapila respawns outside the arena.
- **5 Bosses Supported:**
  - **Level 3**: *Ancient Mayan Stone Golem* (400 HP, `mayan_golem_boss.png`) — auto-built in Chapter 8.
  - **Level 4**: *Blue Alien Overlord* (500 HP, `alien_overlord_boss.png`) — auto-built in Chapter 8.
  - **Level 5**: *Chanux Bro - Digital Overlord* (650 HP, `chanux bro.png`) — auto-built in Chapter 8.
  - **Levels 1 & 2**: 1-click `Tools/Pie-Verse/Add Boss Arena to Current Scene (City Boss / Rat Boss)` in `Assets/Editor/BossArenaSetupTool.cs` so hand-crafted Levels 1 & 2 can drop in their boss arena without modifying tilemaps.

### Plan
- [x] Create `BossController.cs`, `BossProjectile.cs`, `BossHealthBarUI.cs`, `BossArenaController.cs` in `Assets/Scripts/Boss/`
- [x] Generate `mayan_golem_boss.png`, `alien_overlord_boss.png`, `boss_orb_projectile.png` in `Assets/Art/pi/Bosses/`
- [x] Create `Assets/Editor/BossArenaSetupTool.cs` and wire Boss Arenas into `Level3JungleBuilder`, `Level4AlienWorldBuilder`, and `Level5DigitalRealmBuilder`
- [ ] Run `Tools -> Pie-Verse -> Build ALL Levels (3, 4 & 5)` in Unity, and optionally place the Rat Boss / City Boss in Levels 1 & 2 via `Tools -> Pie-Verse`


---

## Phase 10: Level 2 Post-Boss Area Completion — Rat Boss & Cave Exit Climb (2026-12-29)

### Decisions
- **Preserve All Hand-Crafted Level 2 Tilemaps:** Scanned exact walkable floor coordinates after the Boss Fight Enter Door (`x = -328.5, y = -59.0`) through the multi-tier ascent (`x = -288..-184`, `y = -62..-6`) up to `Interactions/LevelMove` (`-199.7, -3.6`) and placed all content non-destructively under `Level2_PostBossContent`.
- **The Rat Boss (`rat_boss.png`, 380 HP):** Built a full `BossArenaController` right after the boss door (`x = -328..-289, y = -62`) with locking entrance barrier, `BossVirtualCamera`, toxic/amber refinery lighting & props, and `BossDefeatGateUnlocker` blocking the climb-out until The Rat Boss falls.
- **Seamless Level 2 → Level 3 Handoff:** Cleared Demo `isFinalDialogue` on `END DT`, populated every climb tier with glowing crystals, spider webs, barrels/crates, rat resistance & bat/eye squads, 3 checkpoints, 4 health pickups, 2 post-boss dialogue beats, jungle roots/vines + warm daylight at the top, and wired `Interactions/LevelMove` directly to `Level 3 - Forest.unity`.

### Plan
- [x] Generate 64×64 pixel-art `Assets/Art/pi/Bosses/rat_boss.png`
- [x] Create `Assets/Scripts/Boss/BossDefeatGateUnlocker.cs`
- [x] Create `Assets/Editor/Level2PostBossFinisher.cs` (`Tools/Pie-Verse/Complete Level 2 (Rat Boss & Exit)`)
- [x] Replaced Easter-egg `chanux orb.png` on all checkpoints across Levels 2, 3, 4 & 5 with a proper 16×32 `Assets/Art/pi/Bosses/checkpoint_beacon.png`
- [x] Fixed Level 2 post-boss prop visibility by placing props on `"Above2 Layer"` (in front of the dark cave background tiles)
- [x] Replaced post-Rat-Boss rat enemies with a thrilling **Self-Destruct Escape Run** (`EscapeSequenceController.cs` 75s countdown + flashing crimson alarm lights, `FallingCeilingHazard.cs` shaking ceiling rocks, 16 floor spike traps, 6 collapsing bridges) leading straight to `LevelMove` -> Level 3
- [ ] Run `Tools -> Pie-Verse -> Complete Level 2 (Rat Boss & Escape Run)` (and optionally `Build ALL Levels (3, 4 & 5)` to swap the checkpoint sprite there too)


---

## Phase 11: Level 1 — Post-Rooftop City District & City Boss Arena (2026-12-29)

### Decisions
- **Preserve All Existing Street & Rooftop Sections:** Scanned exact walkable floors after the rooftop (`x = 612..858`, street floor `y = -11`, overpass `y = -9`) and populated `Level1_PostRooftopContent` non-destructively while cleaning up the misaligned `City_Tech_Enforcer_ArenaRoot` (`y = -21.3`).
- **Street Tech Enforcer Boss (`city_boss.png`, 320 HP):** Built a full `BossArenaController` on the flat plaza (`x = 762..802, y = -11`) locking `LevelMove` (`804.5, -8.5`) until defeated, then unlocking and transitioning directly into `Level 2 - Underground Tunnels.unity`.
- **Authentic City Props on `Above2 Layer`:** Reused `Shop1..3`, `128x64` neon billboards, `digital bar`, `Bench`, `Barrel`, `Box`, `Fence`, `Screen1`, and `Public Bus` with neon streetlights, 2 checkpoints (`checkpoint_beacon.png`), traps, `TikToker`/`SakkiliMouse`/`FlyingEye` encounters, 3 health pickups, and 2 dialogue beats.

### Plan
- [x] Generate 64×64 pixel-art `Assets/Art/pi/Bosses/city_boss.png`
- [x] Create `Assets/Editor/Level1CityFinisher.cs` (`Tools/Pie-Verse/Complete Level 1 (Post-Rooftop & City Boss)`)
- [x] Update `GAME_CONTENT.md` Level 1 status
- [ ] Run `Tools -> Pie-Verse -> Complete Level 1 (Post-Rooftop & City Boss)` in Unity and playtest from Rooftop to Level 2!


---

## Phase 12: Canon Story Lock — Chanux Bro, TipTop Virus & Missing SES Teammate (2026-12-29)

### Decisions
- **Locked Developer Canon in `GAME_CONTENT.md` and across all level builders:**
  - **Chanux Bro** is the **Alien Ruler** of Level 4 (`Alien World`), invading Earth via tech and releasing the **TipTop Virus** to brainrot humanity.
  - **All bosses serve under Chanux Bro EXCEPT The Rat Boss**, who steals tech gadgets to defend *his own kind* (not humans) from Chanux Bro.
  - **Missing SES Team Member:** A *current* member of Kapila's SES Team went missing underground (not a former member).
  - **Level 1 (`Level1CityFinisher.cs`)**: Added incoming **TipTop Virus** clues on city billboards/terminals + Street Tech Enforcer explicitly serving Chanux Bro.
  - **Level 2 (`Level2PostBossFinisher.cs`)**: Updated post-Rat Boss dialogue to reveal the Rat Boss was fighting *against* Chanux Bro and tie in the missing SES teammate.
  - **Level 4 (`Level4AlienWorldBuilder.cs`)**: Promoted **Chanux Bro — Alien Ruler** (`chanux bro.png`, 550 HP) to Level 4 Boss; after defeating him, Kapila sees the city already brainrotted by the TipTop Virus and enters the Digital Realm Gateway.
  - **Level 5 (`Level5DigitalRealmBuilder.cs`)**: Created custom 64×64 **`tiptop_virus_boss.png`** (**The TipTop Virus — Overmind**, 650 HP) as the serious epic Final Boss, ending with the **twist**: as the virus is purged and the city is freed, an encrypted distress packet from the **missing SES Team member** pulses from a deeper sector.

### Plan
- [x] Lock canon story in `GAME_CONTENT.md`
- [x] Generate `Assets/Art/pi/Bosses/tiptop_virus_boss.png`
- [x] Sync bosses & dialogue across `Level1CityFinisher.cs`, `Level2PostBossFinisher.cs`, `Level4AlienWorldBuilder.cs`, and `Level5DigitalRealmBuilder.cs`
- [ ] Re-run `Tools -> Pie-Verse` builders in Unity to apply the final canon bosses & dialogue across Levels 1–5


---

## Phase 13: SES Team Member NPCs & Progressive Tool Upgrades (2026-12-29)

### Decisions
- **End-of-Level SES Teammate Hand-offs:** Placed an SES Team Member NPC (`SESTeammateNPC.cs`, `ses_teammate.png`) at the end of Levels 1–4 right beside the exit/portal, granting a real gameplay upgrade for the next level + showing a `"SES TOOL ACQUIRED"` banner:
  - **End of Level 1 (Nimal — SES Tech):** Grants **High-Beam Torch** (`SESToolType.Torch`) for the dark sewers of Level 2.
  - **End of Level 2 (Kasun — SES Scout):** Grants **Kinetic Double-Jump Boots** (`SESToolType.DoubleJumpBoots`) for the jungle cliffs & pyramid of Level 3.
  - **End of Level 3 (Ruwan — SES Engineer):** Grants **Plasma Dash Module** (`SESToolType.PlasmaDash`, tap Run/Shift for burst dash + brief invincibility) for Level 4's Alien World.
  - **End of Level 4 (Dinesh — SES Hacker):** Grants **Anti-Virus Overclock** (`SESToolType.AntiVirusBlade`, +50% weapon damage) to destroy the TipTop Virus Core in Level 5.
- **Level-Aware `PlayerTools.cs`:** Persists unlocked tools in `PlayerPrefs` AND auto-enables earlier-level tools when jumping straight into Levels 2–5 from the Level Map.

### Plan
- [x] Create `Assets/Scripts/Player/PlayerTools.cs` and `Assets/Scripts/Environment/SESTeammateNPC.cs`
- [x] Upgrade `Assets/Scripts/Player/PlayerController.cs` with Double Jump, Plasma Dash, and Anti-Virus Overclock damage boost
- [x] Generate `Assets/Art/pi/Bosses/ses_teammate.png` and wire all 4 SES Teammates into Levels 1, 2, 3, and 4 builders

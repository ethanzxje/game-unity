# Architecture (always on for code)

Scope now: the Foundation (rowing + water). Puzzle modules are added in the Gameplay phase. Unity 6 LTS (exact
version pinned at project setup), URP, OpenXR + Meta XR SDK, Input System, Test Framework.

## Conventions

- Logic in plain C# classes with EditMode tests; MonoBehaviours are thin bridges (read input → call logic → apply).
- Systems talk through ScriptableObject event channels (`MyVrGame.Core.Events`), assets in `Assets/_Game/Data/Events`.
- One asmdef per module under `Assets/_Game/Scripts/<Module>/`; dependencies point to `Core`.
- Only `GameFlow` loads/unloads scenes, always behind the `ScreenFader`.
- Controllers are read only through `InputGateway` (module Controls; `INPUT_GATEWAY` set in the profile at project setup).
- Only `RigFollower` writes the camera rig transform (`RIG_WRITERS`): rigid copy of the interpolated boat pose in
  `LateUpdate`, plus the height/recenter offset applied behind a fade (`07-comfort.md`).
- Scenes, prefabs and data assets are built by idempotent builders in `Assets/_Game/Editor/Builders`.
- Physics in `FixedUpdate`, starting point `fixedDeltaTime` = 1/72 s; if the joint-driven paddle jitters, 1/144 s (decided in the paddle spike, decision log). Max allowed timestep = 2 steps per frame. Boat, paddle and hands use interpolation.
- Zero allocations per frame: preallocated buffers, no LINQ, no per-frame strings.

## Modules

| Module | Owns | Depends on | Events raised / listened |
|---|---|---|---|
| Core | event channels, `ScreenFader`, `GameFlow`, save, settings, pause on focus loss | Oculus.VR for Quest fixed foveation | raises `PauseChanged`, `FadeRequested`, `SettingsChanged`; listens `CutFadeRequested` |
| Controls | `InputGateway` (controller poses, grip/trigger, haptics out); `HandSurfaceMath` (plain C#: sweep, skin, slide, ghost rule) + `HandVisualClamp` (rig, LateUpdate after the gateway: shifts the hand visuals out of colliders on layer `HandSurface`, ghost hand past 30 mm; never moves the rig or the tracked pose) | Core | listens `HapticRequested` |
| Water | `WaveSet` (SO), `WaveSampler` (height, normal, orbital velocity at x, z, t; 2 inverse iterations), `WaterLevel` (per-basin level at x, z — constant in Foundation, driven by sluices in Gameplay), `CurrentField` (velocity at x, z; gradient / ramp limits from `07-comfort.md`), `WaterSurfaceApplier` (pushes WaveSet + levels into the material) | Core | listens `WaterLevelChanged` (Gameplay) |
| Boat | `HullForces` (plain C#: buoyancy + drag from the hull proxy), `BoatBody` (rigidbody bridge), `BoatLimits` (comfort safety net), `RigFollower` (rig follows boat position + yaw, motion setting) | Core, Water | raises `BoatCollided(impulse)`; listens `SettingsChanged` |
| Paddle | `BladeForces` (plain C#: drag + lift per blade sample), `PaddleBody`, `PaddleGrip` (two-hand joints, reaction on the seat), `PaddleFeedback` (haptic bite/drag, ripple and drip spawns) | Core, Controls, Water, Boat | raises `BladeEnteredWater(side, speed)`, `StrokeCompleted(side, impulse)`, `HapticRequested` |
| Environment | `TimeOfDayPreset` (SO: one look per chapter), `EnvironmentState` (plain values + `Lerp`, linear colors), `SunMath`, `EnvironmentWriter` (sky material, sun light, RenderSettings), `EnvironmentApplier` (one per content scene, the only runtime writer of sky / sun / fog / ambient / environment reflection; writes RenderSettings only while its scene is active; runtime copy of `M_Sky`) | Core | — (preset per scene; live blend through `EnvironmentApplier.SetBlend`) |
| Comfort | vignette, recenter, first-launch comfort panel values | Core, Boat | listens `SettingsChanged` |
| UI | pause menu (`MenuModel`, `PauseMenuView`: ray + trigger, B back), settings page (`SettingsEdits`), Controls page, guide cards (`GuideCardQueue`, `GuideCardDirector`, `CardFollow`; data `GuideCardSet` G01–G09), `GuideTrigger` stand-in | Core, Controls | listens `MenuOpenChanged`, `GuideRequested`, `GuideDone`, `PauseChanged`; raises `RecenterRequested`, `LoadSceneRequested`, `HapticRequested` |
| Core/Flow (Chapter 1) | `ChapterFlow` (plain C# state machine: `ChapterState` × `ChapterSignal` → `ChapterTransition` with scene action and fade), `GameFlow` host (the only scene changer, always behind `ScreenFader.FadeTo(target, seconds)`), `ChapterStateVisibility` | Core | listens `CutFadeRequested` (FloatEventChannel, `Data/Events/CutFadeRequested.asset`: 1 = black, 0 = clear, 0.4 s; ignored while a scene change runs), `IntroFinished`, `TutorialFinished`, `BoatDocked`, `LightIsLit`, `LightSequenceFinished`, `KeepsakeSeen`, `KeepsakeOpened`, `MemoryFinished`, `EndingFinished`; raises `ChapterStateChanged(int)`, `SceneLoaded`. Scene 6→7: `KeepsakeSeen` (the box in view ~1 s, raised by `KeepsakeController`, `ChapterSignal.KeepsakeSeen`) moves FindKeepsake → Keepsake. Hands: `SceneBuilder.HideHandsInCutScenes` puts a `ChapterStateVisibility` on each rig hand visual, so the hands are hidden in Intro only |
| Puzzle | `LampPuzzle` (steps 0–7, mix-up lines, damp match), `MirrorAim`, `RingStack` (panel socket capture + slide), `LensPanelPicker` (seeded random pick of the 3 missing lens panels), `GrabReach`, `LensAim`, `StrokeDetector`, `ReturnToPlace`, `TraySlide`, `KeepsakeLogic`, `GrabFollow` (plain C#); `PuzzleTuning` (SO, every §5 number + haptics); bridges `Grabbable`, `HandGrabber` (grab on `InputGateway`, no ISDK interactors — decision log), `LampPuzzleController`, `LampRoomLighting`, `KeepsakeController` | Core, Controls | raises `PuzzleStepChanged(int)`, `LightIsLit`, `LightSequenceFinished`, `KeepsakeSeen`, `KeepsakeOpened`, `RadioLineRequested(id)`, `HintContextChanged(step)`, `HapticRequested`; listens `LightIsLit`, `ChapterStateChanged` |
| Radio | `HintSystem` (§10: on request, 3 levels, check-ins 20 s / 40 s), `LinePicker`, `IIntentClassifier` + `ISpeechToText` with stubs; `IntentResolver` (Wit.ai intent names → `Intent`, confidence floor 0.6, ranked by `IntentPriority`; Meta Voice SDK 85.0.1 installed, bridge not yet wired, `radio/README.md`); `RadioLineTable` (SO from `Data/Radio/father_lines.tsv`), `FatherRadio` (persistent: line queue, static, push-to-talk on A), `RadioSpeaker` + `RadioSpeakerAnchor` (the radio of the loaded scene) | Core, Controls | listens `RadioLineRequested`, `HintContextChanged`, `ChapterStateChanged`, `RadioFadeRequested`; raises `HapticRequested` |
| Story | `RowingTutorial`, `DockingCheck`, `CueTimeline` + `ChapterTimelines` (intro 20 s, memory max(15 s, narration + 2 s), ending 30 s, credits 12 s), `CutSceneMath` (cuts happen only in black), `ShipTurn` (plain C#); `SeaJourneyDirector` (also raises `GuideRequested("G01")` when the rowing tutorial finishes, wired by `Sea1Builder`), `IntroDirector` and `IntroHandsDirector` (one head-tracked viewpoint, scripted hands, radio and voice on one pausable timeline), `MemoryDirector` (spatial tune and narration in LampRoom), `CreditsDirector` (12 s credits after the title → `CreditsFinished`), `EndingDirector` | Core, Controls, Boat, Rowing, Water | raises `TutorialFinished`, `BoatDocked`, `IntroFinished`, `CutFadeRequested` (float: 1 = black, 0 = clear), `MemoryFinished`, `EndingFinished`, `RadioFadeRequested`, `RadioLineRequested`, `HintContextChanged`; listens `StrokeCompleted`, `ChapterStateChanged` |

```mermaid
flowchart LR
  Controls --> Paddle
  Water --> Boat
  Water --> Paddle
  Paddle -- reaction --> Boat
  Boat --> RigFollower[RigFollower: camera rig]
  Paddle -- events --> Audio[Audio / VFX later]
```

## Scenes

In a chapter, `PauseMenuView` sends a confirmed `RestartCheckpointRequested` or `NewJourneyRequested` to
`GameFlow`. The state machine reuses the entry transition to the current scene or to Intro.
It recreates scene-owned objects behind the fade, clears stale prompts and voice playback and keeps settings.
Only a new journey clears learned cards. Both requests are ignored during another scene load.

| Scene | Built by | Contents | Loaded when |
|---|---|---|---|
| `Persistent` | SceneBuilder | XR rig, fader, audio listener, game flow, `SettingsService` (loads `settings.json`, live settings in `GameSettingsAnchor`; appliers `BoatSettingsApplier` on the rig, `RowingSettingsApplier` on the boat), `PauseMenu`, `GuideCardDirector` + `GuideCard` (MenuBuilder) | always (first in the build list) |
| `RowingPool` | SceneBuilder | flat-water test lagoon 100 × 100 m, a current lane; no dressing (cleared 2026-12-12 for the user's redraw); fixed capture cameras | Foundation spike (paddle + water) |
| `Sandbox` | SceneBuilder | karst lagoon + channel + cave mouth in base art | after the rowing check |
| `StartScreen` | `StartScreenBuilder` | start screen at sea at sunset, lighthouse ahead; the menu (Start / Settings / Graphics / Quit) opens in start mode | game start and after the credits (GameFlow, fade) |
| `Intro` | `IntroBuilder` | Fixed first-person viewpoint at the father's desk. `IntroDirector` schedules the three radio presses and voice. `IntroHandsDirector` moves the hands and radio together. `RigFollower` follows the viewpoint with head tracking. | Start or New Journey, 0.5 s fade |
| `Sea1` | `Sea1Builder` | Rowing water and `BoatRig`, both jetties, the keeper's island, bell, reef, `SeaJourneyDirector` and a radio speaker on the rig. | After the intro or a restart at sea, 0.5 s fade |
| `LampRoom` | `LampRoomBuilder` | Lamp puzzle, keepsake, radio, story lighting, ship and credits. `LampRoomFinishBuilder` imports Sea1's far scenery in tower coordinates. An unanchored `WaterSource` sets the waterline for the buoy, and `WaterSurfaceApplier` continues the shared clock without generating a wave mesh. | Dock or restart in the room, 0.5 s fade |
| Memory (state) | `LampRoomBuilder.InstallMemory` | Amber fill, box tune and spatial voice in LampRoom. Memory360 remains archived outside the build. | full turn → `MemoryFinished` |

## Save data

Two JSON files in `Application.persistentDataPath`, each with an integer `version` (current: 1), both written
atomically (temp file + rename, previous file kept as `<name>.bak`; `AtomicFile`):

| File | Class / store | Holds |
|---|---|---|
| `settings.json` | `GameSettings` / `GameSettingsStore` | comfort (boat motion, vignette, paddling mode), graphics quality tier (`09-performance.md` Quality tiers; per device), audio volumes, accessibility, language. Written on change |
| `save.json` | `SaveData` / `SaveStore` | Reserved for progress in the full game. The demo uses scene entry checkpoints for this session only and leaves this file untouched. |

Settings v1 rules: `turnMode` is always `None` (no stick turning in v1, `07-comfort.md`; `Sanitize` forces it), vignette
default Off, paddling default Physical, `qualityTier` default **Auto**. `Auto` is resolved once at first load by
`QualityTierDefaults.ForDevice(headsetModel)` (pure function; Quest 3 → Medium, Quest 3S → Medium, unknown → Medium) and
the concrete tier is written back; High on a Quest 3S is capped to Medium (`09-performance.md` Quality tiers). `QualityTier.Auto` is appended to the enum so saved values keep their meaning.

### Migration rule (both files)

1. `version` is written on every save. A file without `version` reads as 0.
2. Load applies a chain of steps `v(n) → v(n+1)` in order until `version == CurrentVersion` (`SaveMigrations.Upgrade`,
   one `case` per old version; a step changes data and raises `version` by one). A save never skips a step.
3. Bump `CurrentVersion` and add a step only when a field changes meaning or is removed. Adding a field needs no bump:
   a missing field takes its default.
4. Unknown fields are ignored on load (JsonUtility drops them) and are not preserved on the next write.
5. A missing field takes the default from `CreateDefault()` / the field initializer; a value out of range is clamped
   (`GameSettings.Sanitize`), never rejected.
6. **Newer version** (player downgraded): `SaveStore.TryLoad` returns the new `SaveLoadResult.NewerVersion`, checked
   **before** the `.bak` fallback (an older `.bak` must not hide it). Before the first write the newer file is copied to
   `save.json.newer` (`settings.json.newer` for settings); settings use defaults in memory meanwhile. Never silently
   overwritten, never deleted.
7. **Corrupt main file** (malformed JSON, empty): during load the main file is renamed to `<name>.corrupt` (one copy,
   kept, never deleted) **before any write**, so the next `Save` cannot copy the corrupt main over the good `.bak`. Then
   `save.json` loads the `.bak` (`RecoveredFromBackup`), else `Corrupt` with nothing loaded. `settings.json` also tries
   the `.bak` first, and only then the defaults with `LastLoadWasReset = true` so the UI can tell the player.

Code follows these rules for the settings and save stores (checked by the tests below); the doc is the requirement if they drift.

Tests (EditMode, temp folder). Existing in `SaveStoreTests`: `TryLoad_NoFile_ReturnsNone`,
`SaveThenLoad_RoundTripsFields`, `TryLoad_CorruptMainFile_UsesBackup`, `TryLoad_CorruptWithoutBackup_ReturnsCorrupt`,
`TryLoad_Version0File_IsMigrated`, `Upgrade_NewerVersion_Throws`; in `GameSettingsTests`: `Load_NoFile_ReturnsDefaults`,
`SaveThenLoad_RoundTrips`, `Sanitize_OutOfRangeValues_AreClamped`, `Load_CorruptFile_ResetsAndReports`. To write when the
rules are built:

| Rule | Test |
|---|---|
| 2 chain | `SaveStoreTests.Upgrade_OldVersion_RunsEveryStepInOrder` (needs a v2 step; until then `Upgrade_Version0_ReachesCurrentVersion`) |
| 3, 5 missing fields | `SaveStoreTests.TryLoad_MissingFields_TakeDefaults`, `GameSettingsTests.Load_MissingFields_TakeDefaults` |
| 4 unknown fields | `SaveStoreTests.TryLoad_UnknownFields_AreIgnored`, `GameSettingsTests.Load_UnknownFields_AreIgnored` |
| 6 newer version | `SaveStoreTests.TryLoad_NewerVersion_ReturnsNewerVersionAndKeepsFile`, `GameSettingsTests.Load_NewerVersion_UsesDefaultsAndKeepsFile` |
| 7 corrupt | `SaveStoreTests.TryLoad_CorruptMain_RenamedBeforeNextSave_KeepsGoodBackup`, `GameSettingsTests.Load_CorruptSettings_UsesBackup`, `GameSettingsTests.Load_CorruptFile_KeepsCorruptCopy` |
| v1 turn | `GameSettingsTests.Sanitize_V1_ForcesTurnModeNone` |
| quality tier | `GameSettingsTests.SaveThenLoad_RoundTripsQualityTier`, `QualityTierDefaultsTests.ForDevice_Quest3_ReturnsMedium`, `ForDevice_Quest3S_ReturnsMedium`, `ForDevice_Unknown_ReturnsMedium`, `GameSettingsTests.Load_TierAuto_AppliesDeviceDefaultOnce`, `GameSettingsTests.Sanitize_HighOn3S_CapsToMedium` |

## Test seams

| Feature | Seam (public member used by scenarios) |
|---|---|
| Waves / parity | `WaveSampler.Sample(x, z, t)` vs the shader formula at fixed points |
| Current | `CurrentField.VelocityAt(x, z)` |
| Hull | `HullForces.Compute(pose, velocity, sampler, t, results)` |
| Blade | `BladeForces.Compute(bladePose, bladeVelocity, sampler, current, results)` |
| Stroke without a headset | `PaddleGrip.DriveHands(leftPose, rightPose)` fed by a synthetic stroke pattern (`StrokeScript`: side, rate, depth, power) |
| Boat state | `BoatBody.Speed`, `BoatBody.YawRate`, `BoatBody.Pose` |
| Rig comfort | `RigFollower.CameraPitchRoll` (must be 0 with motion setting None); rig yaw delta = boat yaw delta, position offset constant |
| Water level | `WaterLevel.LevelAt(x, z)` |
| Pause menu | `PauseMenuView.SimulatePointer(origin, direction, trigger)`, `TryGetControlPoint(id)`, `TryGetSliderPoint(id, v)`, `Model`, `Hovered` (`PauseMenuFlowTests`) |
| Guide cards | `GuideCardDirector.Request(id, force)`, `Done(id)`, `Tick(dt)`, `CurrentCard`, `SeenCount` |
| Chapter flow | `GameFlow.SimulateChapterState(state)`, `ChapterFlow.JumpTo` / `Handle(signal)` |
| Lamp puzzle | `LampPuzzleController.SimulateLookAtTable / OpenTray / TakeMatch / Strike / AimMirrorAtWick / PlaceRing(i) / AimLensAtSea` |
| Keepsake | `InputGateway.SimulateHead(pos, rot)` (gaze), `KeepsakeController.SimulateTurnKey(deg)` |
| Radio | `InputGateway.SimulateHand(..., primaryButton)` (A = talk), `FatherRadio.Ask(intent)`, `FatherRadio.SimulateChapterState` |
| Whole chapter | `Chapter1ScenarioTests` (PlayMode): rows with `RowingScenarioRunner`, solves with the seams above, prints `CHAPTER` lines |
| Time of day | `EnvironmentApplier.SetPreset` / `SetBlend(from, to, t)` + `ApplyNow()`; Editor captures: `ViewCapture.CaptureViewsPreset(scene, dir, preset)` |

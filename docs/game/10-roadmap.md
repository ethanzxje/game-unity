# Roadmap

**Current phase: 1**

How to read this file (parsed by the kit's `tools/pipeline/status.py` and `docs_check.py` — keep the shapes):
- One `## Phase N — Name` section per phase; items are `- [ ]` / `- [x]` lines; each phase ends with one
  `**Gate N:**` line. The line `**Current phase: N**` above is the phase agents work on. A phase whose name ends in
  `(optional)` is done only when the user asks for it.
- The gate line lists its automatic checks after `checks:` (`status.py --gate` runs them): `items` (every item
  ticked), `concept-approved`, `target-set`, `verify` (last verify.sh passed on the current code), `perf-measured`
  (a row in the performance doc's measurements table), `playtest` (session notes exist), `no-s1`, `no-s2` (no open
  bugs of that severity), `assets-final`, `release-checklist`. Everything else on the gate line is judged by the
  user with the evidence (skill `game-pipeline`). Phases can be reordered, added or dropped: the checks go with them.
- Tags at the start of an item: `[Windows]` needs the Link PC (skill `pcvr-link`), `[Quest]` needs a headset in
  standalone (skill `quest-standalone`), `[User]` needs the user (a decision, a play session, a sign-in). Done on the
  wrong machine → leave `- [ ]` and write `PENDING Windows` / `PENDING Quest` / `PENDING User` with the evidence so far.
- Tick `- [x]` only with evidence on the same line: test names, `docs/captures/…`, `docs/playtests/…`, a commit.
- A gate is passed when its checks pass and the user accepts the rest: write `passed YYYY-MM-DD` and the evidence
  paths on the gate line, then raise "Current phase".

## Phase 0 — Concept

Goal: agree on what game we make, the world it happens in and how it should feel — short; story and detailed
gameplay come later. Skill `game-concept`.

- [x] [User] Pitch, 3 design pillars, the world and the mood, target player and play posture in `docs/game/01-concept.md` — user answers + approval 2026-12-11
- [x] The core action the player does most (e.g. rowing, climbing, throwing) and why it is good in VR — `01-concept.md` "Core action" + "Why VR", decision log 2026-12-11
- [x] [User] Target platform and refresh rate set in `.claude/project.env` (TARGET, REFRESH_HZ; STORES stays `none` until release is wanted) — TARGET=quest, REFRESH_HZ=72, user answer 2026-12-11
- [x] Scope of the first complete version (v1): rough content size and what is left for later — `01-concept.md` "Scope of v1", user answer 2026-12-11
- [x] [User] Concept approved by the user (decision log row) — `01-concept.md` Status approved 2026-12-11

**Gate 0:** concept approved; world, core action, target and v1 scope written · checks: items, concept-approved, target-set · passed 2026-12-11 — `docs/agent/gates/gate-0.md` (`docs/game/01-concept.md`, status.py --gate GATE READY)

## Phase 1 — Foundation (world and core feel)

- [ ] [Sea1 Showcase](../captures/sea1-showcase/README.md) · light, water, rocks, planting, models and sky. PENDING [Quest] until every fixed view and rapid head turns pass on the unplugged headset.

Goal: the whole base of the game — the player stands or sits in the real world of the game, it looks like the art
direction, the core action feels right, and it holds the frame rate. No story or goals yet. Skills `project-setup`,
`game-design-docs`, `vr-environment`, `level-design`, `vr-locomotion`, `vr-hands`, `audio`, `performance`.

Order (user, 2026-12-11): rowing and water first — the two highest risks (paddle feel, water at 72 Hz on Quest).

- [x] Foundation docs: comfort limits (boat speeds, yaw, currents), architecture, performance budgets per element; art direction for water first — `07`, `08`, `09`, `04`, `12`, `03` reviewed twice by `design-reviewer` (2026-12-11: BLOCKING/SHOULD FIX applied incl. quality tiers with per-tier GPU table summing to 12.5 ms, current cue in every tier, settings/save migration rules, beacon 300 m acceptance + V6, hero asset LOD caps, references with licenses), docs_check 0 errors
- [x] Unity project set up (skill `project-setup`): packages, XR, render pipeline, core framework, scene builder, `VERIFY OK` — Unity 6000.3.29f1 URP, OpenXR 1.16.1 (Android, Meta Quest, multiview), Meta XR Core/Interaction 210.0.0, `XRRig.prefab` by `RigBuilder` (OVRCameraRig + InputGateway + RigFollower + ScreenFader), first XR capture through the Meta XR Simulator `docs/captures/setup-first-xr/xr/` (6 views, both eyes, 0 console errors), first Android development APK `Builds/android/MyVrGame.apk` (70 MB, profiler on), VERIFY OK 2026-12-11 (44 EditMode tests)
- [x] Player rig (seated, boat-mounted), comfort basics (fade, recenter, pause on focus loss); locomotion = paddling only — `RigFollower` (rigid LateUpdate copy of the interpolated boat position + yaw, no smoothing, pitch/roll/heave only via the Boat motion setting), recenter/height only at start / recenter / resume behind the 0.2 s fade, `PauseController` on focus loss, `InputFocusGate`; tests `RigFollowerTests` (7 PlayMode: yaw delta = boat yaw delta, offset constant, no tilt, recenter occasions, queued recenter, no fade fight, disable mid-fade, Subtle ≤ 2°), `RigPoseMathTests`, `InputFocusGateTests`, `PauseStateTests`; `vr-code-reviewer` 0 BLOCKING (8 SHOULD FIX applied); VERIFY OK 2026-12-11 (99 EditMode)
- [x] Boat + two oars in oarlocks (push rowing, facing the bow, always held → since 2026-12-12 held only while Grip is held, `AlwaysHeldOarsTests` grip cases; decision log 2026-12-12) physics, feel tuned to the concept numbers (stroke +0.5–0.7 m/s, cruise 1.2–1.8 m/s, cap 2.5 m/s, glide 1.5 → 0.75 m/s in 2.5–4 s and → 0.1 m/s in 8–12 s, 15–25°/stroke, yaw cap 30°/s) — `physics-engineer`, kit extra `boat-physics` — DONE 2026-12-12 on `RowBoatEdit1` (3.42 m visual, hull proxy 188 tris from `RB2_Boat_LOD2` via `HullSections`, oars RB2_Oar_L/R on pins ±0.665 m; BoatTuning v4 / OarTuning v7; bumper brakes to a touch speed): `RowingScenarioTests` 16/16 — 1 stroke +0.648 m/s, cruise 1.256–1.259, hard max 2.305, glide 2.81 s / 10.99 s, one oar 17.1°/stroke, pivot 21.0 °/s, rock wall 2.35 (0.1 s) / 2.75 (single step) m/s², draft 0.106 m, rest on waves 0.025 m/s / 1.26 °/s, roll ≤ 0.39°, 0 limiter clamps, 0.17 ms/step, 0 B GC; `vr-code-reviewer` 0 BLOCKING (SHOULD FIX fixed); VERIFY OK --playmode 2026-12-12 (EditMode 595, PlayMode 62 + 1 old inconclusive, xr-visibility 8, oars-in-hands 12). Headset feel → [User] line below
- [x] `RowingPool` scene by builder + `StrokeScript` scripted paddling scenarios (stroke table in `02-gameplay.md`) — `RowingPoolBuilder` (lagoon, current lane + reed/rope/post cues, rock wall, buoys, crates, V1–V5), `StrokeScript` + `PaddleScenarioRig` print `SCENARIO <name> value band PASS|FAIL` for speed, yaw, roll, coast-down (`PaddlingScenarioTests`, `BoatBuilder.RunScenarios`); runtime scenario `tools/scenarios/rowingpool-runtime.sh` 9/9 PASS; VERIFY OK 2026-12-12
- [ ] Water surface: calm ripples, shallows tint and depth, currents visible (skill `vr-environment`), physics parity with the boat
- [ ] Paddle–water feedback: blade ripples, drips, wake, haptic bite and drag, placeholder paddle sounds (≤ 28 ms latency) — `PaddleFeedback` + `PaddleFeedbackLogic` (entry haptic 0.4–0.8 / 40 ms, drag 0.1–0.4 ∝ force, exit 0.15 / 20 ms, splash + drips, 3 plunks + drip + rush loop placeholders), `WaterRipples` (one dynamic mesh, pool 64, 1.5 s), `BoatWake` (> 1 m/s), audio DSP buffer 256; `PaddleFeedbackLatencyTests` (real FixedUpdates): haptic, ripple and plunk ≤ 2 frames after the blade crosses; `PaddleFeedbackLogicTests`, `RippleFieldTests` (0 B GC), `BoatWakeLogicTests`; `vr-code-reviewer` 0 BLOCKING, 2 SHOULD FIX applied; VERIFY OK 2026-12-12. PENDING Quest (on-device latency, audio crackle)
- [ ] [Quest] Development APK builds, installs over adb and runs `RowingPool` on the Quest 3
- [ ] [Quest] Rowing pool holds 72 Hz on Quest 3; GPU ms of the water in the performance doc
- [ ] [User] Rowing + water feel check in the headset: approved or changes listed
- [ ] Sky, sun and time of day (skill `vr-environment`) — 2026-12-12: 4 presets (Dawn / Morning / Afternoon / Night, `TimeOfDayBuilder`, `Data/Environment/TOD_*`), `EnvironmentApplier` per content scene (sun, sky, fog = horizon, trilight ambient, per-preset sky-only reflection), sky shader with relit cloud mask (`tools/art/cloud_mask.py`), sun/moon disk, belt of Venus, stars, dither, still 1 cube sample; mono captures `docs/captures/sky-tod/after2/`; tests EnvironmentState/SunMath/TimeOfDayPreset/SkyMaterial (EditMode) + EnvironmentApplier (PlayMode, 0 B blend, inactive-scene, Configure-after-Awake). OPEN for the tick: [Quest] sky + clouds GPU ms vs 09 (0.4 + 0.4 ms), XR captures both eyes (Mac/Quest), star shimmer + ASTC cloud edges checked in the headset
- [ ] Clouds, mist / height fog and the horizon (skill `vr-environment`)
- [ ] Sandbox world scene: a karst lagoon + channel + cave mouth in base art, lit (skill `level-design`)
- [ ] Base audio: ambience and the paddling sounds and haptics (skill `audio`)
- [ ] Graphics quality tiers for the world (skill `vr-graphics-settings`)
- [ ] [Quest] Sandbox holds 72 Hz on Quest 3; GPU ms per element in the performance doc
- [ ] [Quest] GPU ms + draw calls for Lighthouse_Quest3 view and LampRoom scene (lens opaque vs transparent)
- [ ] [Quest] Physics.Simulate ms while rowing hard with oar solver iterations 32 (Mac Editor 0.14 ms/step; try 24 or oars-only if over budget) and fixed step exactly 1/72
- [ ] [Quest] GPU ms + draw calls for the RowingPool landmarks (WoodHouse 6.0 k tris / 21 draws + 2 point lights, Ship1 18.0 k / 17 draws at LOD0) from V1 and up close at the dock
- [ ] On-foot walking ashore (`02-gameplay.md` 4b): step ashore / back in with A at a landing spot, left-stick walk 1.4 m/s, ledge guard, stair ramp, vignette Low on foot, boat moored while ashore; first at the WoodHouse dock in `RowingPool`
- [ ] [Quest] On-foot walk at the WoodHouse: comfort (vignette Low, stairs), eye height, door fits, no hitch on stepping ashore / back in
- [ ] [User] Feel check: the user plays the sandbox; look and core action approved or changes listed

**Gate 1 (Foundation):** world looks as the art direction says, core action feels right to the user, budget met · checks: items, verify, perf-measured · open

## Phase 2 — Gameplay

Goal: what the player does in the world and why — goals, challenges, rewards, progression — playable in the
sandbox. Skills `game-design-docs` (gameplay doc), `prototype` (fast greybox tries of mechanics), `game-feature`,
`playtest`.

- [ ] Gameplay doc: core loop (30 s / 5 min / session), mechanics with numbers, the fun hypothesis
- [ ] Core loop playable in the sandbox (scripted scenario drives it without a headset)
- [x] Chapter 1 GameFlow: `ChapterFlow` plain C# state machine Intro → IntoBoat → RowToLighthouse → Docking → Puzzle → LightOn → FindKeepsake → Keepsake → Memory → Ending → Title; EditMode test per transition (and per ignored event); only `GameFlow` loads scenes, each behind the `ScreenFader` (0.5 s out / 0.5 s in at chapter changes, `07-comfort.md`); channels `BoatDocked`, `PuzzleStepChanged`, `LightIsLit`, `KeepsakeOpened`, `MemoryFinished` — DONE 2026-12-12: `ChapterFlowTests` (EditMode), `Chapter1ScenarioTests` state order; VERIFY OK --playmode (EditMode 410, PlayMode 46)
- [x] Chapter 1 lamp puzzle (`02-gameplay.md` §5): `LampPuzzle` plain C#, steps 0–7, 1–3 and 4–6 in either order, step 7 only with wick lit + 3 rings; damp match = 2 strikes → sun line; order mix-up lines; `PuzzleTuning` SO: mirror dwell 2 s, hit radius 3 cm, ring 1.5 cm / 10°, lens 10°, spark 1 s, return-to-place 3 s; Grip / Trigger per the controls table; haptics per the feedback matrix (tray 0.2/30 ms, strike 0.3/40 ms, wick 0.2/40 ms, ring near 0.15/20 ms, lock 0.6/50 ms, lens 0.4/40 ms, lit 0.3/600 ms); placeholder sounds — DONE 2026-12-12: `LampPuzzleTests`/`PuzzleTuning`; own `HandGrabber` instead of ISDK (decision log; open question); scenario puzzle → light 18.0 s; VERIFY OK --playmode
- [x] Chapter 1 light → keepsake (`02-gameplay.md` §6): beam sweeps the sea after Light is lit; the music box is hidden and not grabbable before; in view ~1 s → scene 7; "remember" line, "wind it up" 3 s later; one full key turn (notch click 0.15/15 ms) → tune → fade to the memory ~5 s later — DONE 2026-12-12: scenario keepsake seen → memory 6.7 s, tune before memory 5.5 s (band 4.5–7); VERIFY OK --playmode
- [x] Chapter 1 father's radio (`02-gameplay.md` §9–10): hints only on request (A), 3 levels per step, reset on a new step, level 3 repeats in other words (≥ 2 wordings), idle check-in at 20 s and once more 40 s later (max 2 per step), music box asks → level 3 at once, never the same line twice in a row; intent classifier behind `IIntentClassifier` with a stub (no Voice SDK, no LLM call); placeholder lines per intent and step — DONE 2026-12-12: `HintSystemTests`, `RadioQueueTests`, `RadioIdsTests`, `FatherLinesTableTests` (10: 8 columns, status FINAL/SHEET/DRAFT, Vietnamese `text_vi` one wording per variant, ≥ 2 wordings at level 3); string table `father_lines.tsv` 98 lines (FINAL 8, SHEET 53, DRAFT 37); rowing step 1 has no hint block (oars always held); static before each line; scenario: 7 puzzle check-ins at 20.4 s each; VERIFY OK --playmode 2026-12-12 (EditMode 595, PlayMode 62 + 1 old inconclusive, xr-visibility 8, oars-in-hands 12). Voice → [User] line below
- [ ] Progression and difficulty (one line per mechanic or system, written when the gameplay doc is done)
- [ ] Interactions and feedback for every player action (feedback matrix, skill `game-feel` basics)
- [ ] [User] Play session round 1 (skill `playtest`): fun hypothesis answered, comfort OK
- [ ] [User] Decision logged: keep / change / cut each mechanic

**Gate 2 (Gameplay):** the core loop is fun in the user's play sessions, no comfort blockers · checks: items, verify, playtest · open

## Phase 3 — Story and content (to a complete playthrough)

Goal: the game is complete from start to end: story, every level or chapter, onboarding, menus, save. Content may
still be base art. Skills `game-design-docs` (content doc), `level-design`, `vr-ui`, `audio`, `game-feature`.

- [ ] Content doc: story premise, characters, beats per chapter/level, how the story is told in VR
- [ ] (one line per chapter / level / story beat, written when the content doc is done)
- [x] Chapter 1 sea journey (`03-content.md` §2): `Sea1` scene by builder, boat start at the home jetty, lighthouse 1 110 m ahead, bell on its jetty (3D, louder when closer, no marker), reef cluster at 55 m / 6 m left; tutorial beats 1–5 (grip → ~3 straight strokes → turn ≥ 30° → praise after ~6 strokes → turn-around line after ~10 s facing away), crossing beats 6–10; auto-dock when bow ≤ 1.5 m from the jetty and speed ≤ 0.8 m/s → jump effect (0.5 s fade, 0.3/40 ms + 0.5/60 ms) → `LampRoom`; rowing physics unchanged — DONE 2026-12-12: `RowingTutorialTests` (+ `BowToJetty_*`), scenario crossing 68.0 s (band 60–90), dock 1.1 s at 0.80 m/s; VERIFY OK --playmode
- [x] Chapter 1 intro + memory (user decisions 2026-12-12: intro = Unity cut scene, third person; memory 15 s): scene `Intro` (`IntroBuilder`, `IntroDirector`, `ChapterTimelines.Intro` 48 s: porch → room → floor crack, 2 viewpoint cuts only while black via `CutFadeRequested`, head always tracked, no camera motion; click 13 s, 3 lines at 15 / 20 / 31 s, jump pulse 45 s); `Memory360` 15 s (still placeholder until `memory_360.mp4`); hands hidden in Intro and Memory — DONE 2026-12-12: `TimelineTests` (cuts in black incl. float boundary), scenario intro 48.5 s with exactly 2 cuts at alpha ≥ 0.99, memory 15.0 s; VERIFY OK --playmode 2026-12-12 (EditMode 595, PlayMode 62 + 1 old inconclusive, xr-visibility 8, oars-in-hands 12). Intro character model + memory video → open question / [User] line
- [x] Chapter 1 ending (`03-content.md` §5): Ship1 heads for the ending reef 150 m out, turns away when the beam reaches it, two horn blasts, the father's last line, radio fades, title; 30 s — DONE 2026-12-12: scenario ending 30.0 s (band 28–32); VERIFY OK --playmode
- [x] `LampRoom` scene: dock entry through a fade (GameFlow), lens relighting, logbook / oil can / matchbox / MusicBox interactions — DONE 2026-12-12: Matchbox / Matchstick / Mirror models over the greybox (puzzle logic unchanged; `MirrorStandPose` + `MirrorStandVisual`, `MirrorStandPoseTests`); logbook (Grip hold, trigger turns pages: `PageTurner`, `PageTurnerTests` 9) and oil can (`DecorProp`) on the repair table; dock → LampRoom through the GameFlow fade (scenario dock 1.1 s); scenario puzzle 145.8 s, light 18.0 s; VERIFY OK --playmode 2026-12-12 (EditMode 595, PlayMode 62 + 1 old inconclusive, xr-visibility 8, oars-in-hands 12)
- [ ] Main menu, pause, settings (comfort, graphics, audio), save/load and checkpoints — 2026-12-12 (pulled forward, decision log): pause menu + Settings (4 volumes, Rowing, Boat motion, Walking vignette, Calibrate) + Controls page + confirm, written to `settings.json` and applied live; guide cards G01–G09 (G01 live via a stand-in trigger) — `MenuBuilder`, `Scripts/UI/`; tests `MenuModelTests`, `SettingsEditsTests`, `PanelMathTests`, `GuideCardTests` (EditMode), `PauseMenuFlowTests` (PlayMode, 7); `vr-code-reviewer`: 1 BLOCKING (New Journey fade fight) + 3 SHOULD FIX fixed; capture `docs/captures/ui-menu/`. OPEN: main menu, graphics page, save/load; [Quest] ray feel, text readability, GPU ms of the overlay UI; audio mixer for Music / Effects / Voice
- [ ] Onboarding teaches the core action and the loop without text walls
- [ ] Ending and credits
- [ ] Full playthrough scenario (scripted) passes start to end
- [x] Chapter 1 full-chapter PlayMode scenario: drives intro → ending headless (simulated rowing + puzzle input), asserts the event order and per-scene durations in the bands (intro 45–50 s, tutorial ≤ 45 s, crossing 60–90 s, dock ≤ 10 s, puzzle 2–3 min, light 15–20 s, keepsake ≤ 30 s, memory 14.5–16.5 s, ending 28–32 s; total 6–8.5 min) — DONE 2026-12-12 (re-run after the intro cut scene, memory 15 s, RowBoatEdit1): `Chapter1ScenarioTests` at timeScale 1: intro 48.5 (2 cuts in black), into the boat 25.4, crossing 74.4, dock 1.1, puzzle 145.8, light 18.0, keepsake 12.5, tune 5.6, memory 15.0, ending 30.0, TOTAL 371.8 s (band 360–510) — all PASS; first-time player model: stuck once per new action (rings 2–3 follow the praise; with a wait before every ring the puzzle measured 184.5 s, decision log); VERIFY OK --playmode 2026-12-12 (EditMode 595, PlayMode 62 + 1 old inconclusive, xr-visibility 8, oars-in-hands 12)
- [ ] [Quest] Chapter 1 runs start to end on the Quest 3 at 72 Hz, with the memory video, the father's voice and the music duck, the radio with a real key (`radio-keys.json` + Wit asset), and the Graphics tier changing `XRSettings.eyeTextureWidth` (PENDING Quest; evidence so far: Editor run 431.5 s; in the Editor with the Meta XR Simulator the width stayed 1344 after scale 0.8, so the tier may need URP `renderScale` — check on device)
- [ ] [Quest] Lamp puzzle step 3 on the headset (playtest fix 2026-12-18, decision log): the mirror turns easily by dragging its rim (top/bottom and side grabs), no jitter in the spot, the wick is lit in ≤ 10 s by a first-time player; shaft, beam, spot on the lens, aim halo and dwell ring readable in both eyes with no sorting artifacts; GPU cost of the extra transparent quads and the wider beam measured unplugged — PENDING [Quest]. Editor evidence: `MirrorGimbalTests`, `SunsetMirrorInteractionTests.RimDrag_TwistIgnored_MissResetsDwell_NoisyHandLightsWickWithinTenSeconds` (noisy hand 2.7 s), XR captures `docs/captures/mirror-light-2026-12-18/after/xr/`
- [ ] Chapter 1 radio and audio feel (goal 2026-12-13, decision log): turn-around context ends when the bow is back, rowing is progress (no check-in while rowing), `row.stuck` / `row.circle`, "follow the bell" ×3 with 3 wordings, halfway / almost from the crossing's start distance, ≤ 1 automatic crossing line per 15 s, static ≤ 0.35 s, one line at a time, GameMix mixer with the voice duck (−6 dB, 0.2 / 0.6 s), A = step while a step is offered, Wit result null checks, Claude / Wit paths tested with fakes; new lines and the 4 cut-scene lines recorded (VoiceStudio profile C). Evidence: `RowingTutorialTests`, `RadioVoicePipelineTests`, `RadioMixTests`, `RadioAiTests`, `FatherLinesTableTests`, `Chapter1ScenarioTests` (sea line order: takeoars → straight → turn → praise → bell → halfway 53 m → almost 26 m, no turn-around on course, no check-in while rowing; total 362.8 s) — VERIFY OK --playmode 2026-12-13 (EditMode 882, PlayMode 83 + 1 old inconclusive, xr-visibility 7, oars-in-hands 12); `vr-code-reviewer` 0 BLOCKING, 3 SHOULD FIX fixed. Open: [User] approve DRAFT lines, memory narration 26.5 s vs 15 s, live Claude/Wit test with a real key; [Quest] hear the voice and the duck, logcat `[Radio]`, 72 Hz
- [x] Chapter 1 demo complete, one unbroken run (goal 2026-12-13, decision log 2026-12-14): start screen (Start / Settings / Graphics / Quit) → intro = real-time cut scene `Intro` (35 s, 2 viewpoint cuts only in black, the 3 lines subtitled; a 360° video version was dropped by the user 2026-12-14) → … → scene 4 room line `lamp.arrive` after the lamp-room fade, before `puzzle.wickout` → memory max(15 s, narration + 2 s) → ending (reef 150 m out on the ship's course, title "THE SEVEN LIGHTS" as text) → credits 12 s → fade back to the start screen; guide cards G02–G09 from puzzle/keepsake events; world-anchored subtitles (toggle); radio AI mode logged (Offline / Wit / WitAndClaude). **Final evidence 2026-12-14:** `verify.sh --playmode` VERIFY OK in one run, after the last review fixes (lint 0, EditMode 947, PlayMode 88 + 1 inconclusive no-XR test, xr-visibility 7, oars-in-hands 12; vr-code-reviewer 0 BLOCKING); `Chapter1ScenarioTests` TOTAL 449.8 s (band 345–510), 2 intro cuts in black, lamp.arrive #10 before puzzle.wickout #12, guide cards G01 + G04; the Editor crash was fixed by not setting the eye texture scale in the Editor (`QualityTierValues.SetsEyeScale`). Evidence after the revert (2026-12-14, real-time intro): PlayMode 88 passed / 0 failed / 1 inconclusive (no-XR test), `Chapter1ScenarioTests` TOTAL 428.8 s; after the review fixes (Video360Player resume after end, `LampPuzzle.InLampRoom`, `EndingSceneTests` reef 150 m + title text): EditMode 945 VERIFY OK, `Chapter1ScenarioTests` TOTAL 439.4 s, `Video360PlayerTests` pass, scenarios 7 + 12 checks pass with 2 intro cuts in black; `xr-visibility` and `oars-in-hands` SCENARIO OK; `verify.sh` VERIFY OK (lint 0, EditMode 940). Note: Unity 6000.3.29f1 crashes in `XRDisplaySubsystem::Shutdown` (Meta XR Simulator runtime) when the PlayMode test run exits Play mode, so `verify.sh --playmode` ran in parts (tests → TestResults.xml, then the scenarios after an Editor restart). Earlier run with the 360° intro: `Chapter1ScenarioTests` 2026-12-14 (StartScreen → Intro 35.8 → into the boat 25.1 → crossing 104.7 with the off-course branch (follow-the-bell 16.9 s after leaving the course) → dock 1.1 → puzzle 159.4 with a radio question (I04 → hint.puzzle.0.1) → light 18.0 → keepsake 13.3 → memory 28.5 → ending 30.0 → credits 12.0 → StartScreen; TOTAL 428.9 s, band 345–510, all PASS); `Video360PlayerTests` (memory), `VideoSyncTests`, `CreditsDirectorTests`, `FatherSubtitlesTests`, `PuzzleGuidesTests`, `StartScreenMenuTests`, `SubtitleTimerTests`, `RadioAiModeTests`, `LampPuzzleTests`, `TimelineTests`, `ChapterFlowTests`. Open: [User] record `lamp.arrive` (placeholder tone in the build), approve DRAFT lines, render `memory_360.mp4`, voice language (03 says English, the script is Vietnamese), lamp-room walking; [Quest] the chapter at 72 Hz incl. the videos, voice + duck, radio with a real key
- [ ] [User] Decide the voice language (03-content.md says English, the script is Vietnamese) and whether the player walks in the lamp room (PENDING User; open questions in 11-open-questions.md)
- [ ] [User] Chapter 1 voice lines recorded (98 lines; DRAFT wordings approved by Ngân / the user first) and `memory_360.mp4` (15 s) rendered; headset feel of the RowBoatEdit1 rowing and hand height (hands 0.13–0.24 m below the eye) (PENDING User/Quest; placeholders in the build)

**Gate 3 (Complete playthrough):** playable start to end with story and all content, 0 open S1 bugs · checks: items, verify, no-s1 · open

## Phase 4 — Polish (game v1 complete)

Goal: the first complete version — final art and audio, game feel, stable, within budget. This is the finish line
of the game; release is a separate, optional phase. Skills `art-pipeline`, `audio`, `game-feel`, `performance`,
`playtest`, `vr-ui`.

- [ ] Every asset in `docs/game/13-assets-list.md` is `final` (license recorded)
- [ ] Game feel pass: every player action has visual + audio + haptic feedback (feedback matrix)
- [ ] Comfort and accessibility options from the UI/UX and comfort docs
- [ ] Player-facing text in string tables (languages as the UI/UX doc says)
- [ ] [Windows] or [Quest] Performance at budget on the minimum target hardware, every level, 0 GC per frame
- [ ] [User] Play session round 2+ with fresh players: findings fixed or logged
- [ ] Bug pass: 0 open S1/S2; S3/S4 triaged

**Gate 4 (Game v1 complete):** complete, polished, stable and within budget on the target · checks: items, verify, no-s1, no-s2, assets-final, playtest · open

## Phase 5 — Release (optional)

Done only when the user decides to ship: set STORES in the profile first. Skill `release` (store checks verified on
the official pages at that time, never from memory).

- [ ] Store requirements for every store in STORES verified on the official pages; self-check passes
- [ ] Release candidate build; QA full pass on every target; 0 open S1/S2
- [ ] Store page, rating questionnaire, privacy policy
- [ ] [User] Submission; review feedback answered

**Gate 5 (Release):** approved by every store in STORES · checks: items, no-s1, no-s2, release-checklist · open

## Phase 6 — Live (optional)

- [ ] Feedback and crash triage loop (bugs file)
- [ ] Patch plan from player feedback

**Gate 6:** — (ongoing) · checks: items · open

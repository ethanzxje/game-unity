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

Goal: the whole base of the game — the player stands or sits in the real world of the game, it looks like the art
direction, the core action feels right, and it holds the frame rate. No story or goals yet. Skills `project-setup`,
`game-design-docs`, `vr-environment`, `level-design`, `vr-locomotion`, `vr-hands`, `audio`, `performance`.

Order (user, 2026-12-11): rowing and water first — the two highest risks (paddle feel, water at 72 Hz on Quest).

- [x] Foundation docs: comfort limits (boat speeds, yaw, currents), architecture, performance budgets per element; art direction for water first — `07`, `08`, `09`, `04`, `12`, `03` reviewed twice by `design-reviewer` (2026-12-11: BLOCKING/SHOULD FIX applied incl. quality tiers with per-tier GPU table summing to 12.5 ms, current cue in every tier, settings/save migration rules, beacon 300 m acceptance + V6, hero asset LOD caps, references with licenses), docs_check 0 errors
- [x] Unity project set up (skill `project-setup`): packages, XR, render pipeline, core framework, scene builder, `VERIFY OK` — Unity 6000.3.29f1 URP, OpenXR 1.16.1 (Android, Meta Quest, multiview), Meta XR Core/Interaction 210.0.0, `XRRig.prefab` by `RigBuilder` (OVRCameraRig + InputGateway + RigFollower + ScreenFader), first XR capture through the Meta XR Simulator `docs/captures/setup-first-xr/xr/` (6 views, both eyes, 0 console errors), first Android development APK `Builds/android/MyVrGame.apk` (70 MB, profiler on), VERIFY OK 2026-12-11 (44 EditMode tests)
- [x] Player rig (seated, boat-mounted), comfort basics (fade, recenter, pause on focus loss); locomotion = paddling only — `RigFollower` (rigid LateUpdate copy of the interpolated boat position + yaw, no smoothing, pitch/roll/heave only via the Boat motion setting), recenter/height only at start / recenter / resume behind the 0.2 s fade, `PauseController` on focus loss, `InputFocusGate`; tests `RigFollowerTests` (7 PlayMode: yaw delta = boat yaw delta, offset constant, no tilt, recenter occasions, queued recenter, no fade fight, disable mid-fade, Subtle ≤ 2°), `RigPoseMathTests`, `InputFocusGateTests`, `PauseStateTests`; `vr-code-reviewer` 0 BLOCKING (8 SHOULD FIX applied); VERIFY OK 2026-12-11 (99 EditMode)
- [ ] Boat + two oars in oarlocks (push rowing, facing the bow, always held; decision log 2026-12-12 — the single-paddle evidence below is superseded and must be re-measured with `RowingScenarioTests`) physics, feel tuned to the concept numbers (stroke +0.5–0.7 m/s, cruise 1.2–1.8 m/s, cap 2.5 m/s, glide 1.5 → 0.75 m/s in 2.5–4 s and → 0.1 m/s in 8–12 s, 15–25°/stroke, yaw cap 30°/s) — `physics-engineer`, kit extra `boat-physics` — 2026-12-12: `PaddlingScenarioTests` (PlayMode, shipped BoatRig prefab, 1/72 s) all bands PASS: 1 stroke +0.634 m/s, cruise 1.450–1.456, hard peak 1.82 (0 releases), 18.7°/stroke, sweep 21.9 °/s, glide 2.86 s / 11.33 s, rock wall 2.40 m/s² (≤ 3; bumper physics-scene bug fixed), current yaw 2.53 °/s, roll ≤ 1.5°, 0 limiter clamps, 0.08 ms/step, 0 B GC; at rest on lagoon waves 0.028 m/s / 1.54 °/s / drift 0.003 m/s after the calmer-long-waves decision; Tuning table filled (`02-gameplay.md`); `vr-code-reviewer` 0 BLOCKING; VERIFY OK 2026-12-12 (172 EditMode, 28 PlayMode). PENDING User (feel on the headset)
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
- [ ] `LampRoom` scene: dock entry through a fade (GameFlow), lens relighting, logbook / oil can / matchbox / MusicBox interactions
- [ ] Main menu, pause, settings (comfort, graphics, audio), save/load and checkpoints — 2026-12-12 (pulled forward, decision log): pause menu + Settings (4 volumes, Rowing, Boat motion, Walking vignette, Calibrate) + Controls page + confirm, written to `settings.json` and applied live; guide cards G01–G09 (G01 live via a stand-in trigger) — `MenuBuilder`, `Scripts/UI/`; tests `MenuModelTests`, `SettingsEditsTests`, `PanelMathTests`, `GuideCardTests` (EditMode), `PauseMenuFlowTests` (PlayMode, 7); `vr-code-reviewer`: 1 BLOCKING (New Journey fade fight) + 3 SHOULD FIX fixed; capture `docs/captures/ui-menu/`. OPEN: main menu, graphics page, save/load; [Quest] ray feel, text readability, GPU ms of the overlay UI; audio mixer for Music / Effects / Voice
- [ ] Onboarding teaches the core action and the loop without text walls
- [ ] Ending and credits
- [ ] Full playthrough scenario (scripted) passes start to end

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

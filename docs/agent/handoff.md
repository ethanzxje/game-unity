## Now
- Phase: 1 — Foundation (Gate 0 passed 2026-12-11). Goal from the user (2026-12-11): finish Phase 1 to Gate 1 review,
  paddling + water first; parallel tracks A physics, B water, C rig, D art (user FBX), E docs.
- Done this session (2026-12-11, VERIFY OK 44 EditMode tests before the tracks started):
  - Setup: `XRRig.prefab` by `RigBuilder` (OVRCameraRig FloorLevel, InputGateway, RigFollower, ScreenFader);
    InputGateway (Controls) with `SimulateHand` seam; first Android dev APK built (`Builds/android/MyVrGame.apk`,
    70 MB, 20:59) — not installed yet (no Quest on adb at 21:00).
  - Water contracts (main): `IWaveField`, `IWaterLevel`, `ICurrentField`, `WaveSample`, `WaterPoint`, `WaterQuery`,
    `ConstantWaterLevel`, `WaterTime` (600 s wrap, `_WaterTime`), `WaterAnchor`; `WaterQueryTests`.
  - `RowingPoolBuilder` + `RowingPoolLayout` (lagoon 100 m, current lane z=10 0.6 m/s 6 m ramps, rock wall, buoys,
    views V1–V5) calling `WaterSurfaceBuilder` (track B) and `BoatBuilder` (track A); `GameFlow.firstScene` = RowingPool.
- Review fixes (vr-code-reviewer, 0 BLOCKING, 8 SHOULD FIX — all applied 2026-12-11): InputGateway samples in
  LateUpdate at order 200 (after RigFollower) + `HandState.RigLocalPosition/Rotation`; `InputFocusGate` (no hands,
  menu, haptics without focus; seeded at enable); RigFollower: no fade fight with a black scene fade, queued recenter,
  alpha restored on disable, heave from a 2 s mean, recenter ignored before the initial one; `SetRef` throws on null;
  `WaterQuery` requires a level; RigBuilder FloorLevel by name. GameSettings defaults now match 07-comfort.md (turn
  None, vignette Off, boat motion None, paddling Physical, handedness Auto, quality Medium). Tests: RigFollowerTests
  (7 PlayMode), InputFocusGateTests, GameSettingsTests, WaterQueryTests — all pass.
- Decisions 2026-12-11: boat stays 3.0 × 0.85 m (user narrows the Rowboat model later; placeholder hull meanwhile),
  radio kept; auto-decimated LOD game copies (`wip`); Lighthouse = far beacon, Lamp Room + lenses = close-up.
- Track E done: quality tiers (09), settings migration rule (08; code drift noted: GameSettingsStore has no migration
  chain / newer-version check / corrupt copy yet), references (12), hero assets (04), beacon line (03).
- Track D: models imported (`ArtImportBuilder`, called from BuildAll); now decimating to budget + LODs.
- Scenario list `tools/scenarios/scenarios.txt` (xr-visibility.sh), SCENARIOS set in the profile.
- Running in background: track A (`physics-engineer`: hull/blade/paddle grip/StrokeScript/scenarios/tuning) and track
  B (water: WaveSet/WaveSampler parity, shader, mesh, CurrentField, WaterSource, captures V1–V5 before/after).
- Editor lane: `/private/tmp/claude-502/s/785424530181/scratchpad/editor-lane.sh <label> <cmd>` (mkdir lock) and
  `build-all.sh` (recompile + SceneBuilder.BuildAll). Scratchpad = session only; recreate if lost.
- Known: OpenXR package NRE in `MetaQuestFeature` validation rule during Android builds (package bug, build still
  succeeds) — clear the console after builds.

## Next
1. Integrate A + B results; `vr-code-reviewer`; tick roadmap lines with evidence.
2. Rig PlayMode test (RigFollower: yaw delta, constant offset, pitch/roll 0, recenter only at start/recenter/resume).
3. Paddle–water feedback (item 6) after A and B land.
4. [Quest] install APK over adb, 72 Hz / 0 missed frames 60 s / 15-min soak, GPU ms per element.
5. STOP for [User] paddling + water feel check; then sky, clouds/mist, Sandbox, audio, tiers.

## Open decisions (asked 2026-12-11)
- Meta XR Simulator install (needed for XR captures) — user.
- User FBX models (~/Desktop/drive-download-20261211T134833Z-1-001): source/license, boat role, lighthouse as beacon.
- Quest 3 on USB for [Quest] items; git worktrees per track (default: shared tree + Editor lane).
- Final game name; Localization package; deferred Meta setup items (Target API 34, hand tracking, SpaceWarp).

## Machines
- Mac (author) with the user's Quest 3 on USB: all [Quest] items can be done here. adb is at
  `/Applications/Unity/Hub/Editor/6000.3.29f1/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb` (not on PATH).

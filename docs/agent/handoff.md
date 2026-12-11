# Handoff

Updated: 2026-12-12 · machine: mac (Meta XR Simulator) · branch: feat/phase-1

## Mac 2026-12-12 — CORE ACTION CHANGED to oarlock rowing (read first)
- CHECKPOINT: playable rowing build (physics-engineer, stopped for the user's Simulator test): compiles, BuildAll OK,
  tools/scenarios/oars-in-hands.sh OK (pin drift ≤ 1.2 mm, 1 double stroke +0.545 m/s, closed system 0.012 m/s),
  fixed step now persisted 1/72. NOT verified: verify.sh + EditMode/PlayMode suites never run on the new code.
  Left: OarMathTests/RowingScriptTests + NaN test, full suites, tune all bands (cruise, hard, turn, pivot, coast,
  stability, collision, waves; hull drag still canoe values), docs tables + geometry deviation (grip 0.40 m from the
  pin, oar mesh slid 0.37 m outboard, lift −32…+12°), lint, unused assets.
- User decision: two oars pinned in oarlocks (model Oar_L/Oar_R, pivots ±0.66 m), facing the bow, PUSH rowing,
  left hand = left oar / right = right, always held, boat unscaled 3.3 × 1.4 m, single paddle removed. Design written:
  02-gameplay "Rowing (core action)" (numbers + stroke + scenario bands), 01-concept, 04, 13, 10 roadmap line, 11
  (2 questions closed), decision log. docs_check OK.
- Implementation delegated to `physics-engineer` (background, drives the Editor; don't touch the Editor meanwhile):
  OarRig + RowingScript + OarTuning, builders (unscaled visual, oars follow physics, new water lid, seat 0.35 m aft
  of pins), retarget tests + tools/scenarios/paddle-in-hands.sh, fill Tuning/Measured tables. Then: vr-code-reviewer,
  verify, user feel test (Quest controllers via Simulator data forwarding recommended — keyboard can't row).
- Simulator note: the user's Simulator had the right controller parked above the head (tracking space y 2.04 vs
  head 1.70) — that, not a bug, made the old paddle point at the sky.

## Mac 2026-12-12 — paddle always in hands (superseded by the row above)
- Bug: `PaddleGrip` never reached `InputGateway` (persistent scene) → controllers could not paddle. Fix: runtime
  anchor `Controls/InputGatewayAnchor` (Data/Anchors/InputGatewayAnchor.asset), wired by RigBuilder + BoatBuilder.
- User request: paddle always held. `PaddleTuning.alwaysHeld` (default on): tracked hands hold, no grip button; snap
  into hands (top = higher hand), free hand auto-closes ≤ 0.12 m, regrip after 0.5 s, snap cooldown 0.25 s, holder only
  when untracked. Docs: 02-gameplay, decision log, open question "switch sides" (11).
- BuildAll run on Mac (post-merge regen done). VERIFY OK (198 EditMode); PlayMode 33 pass + 1 inconclusive (NoXr test,
  expected with Simulator); scenarios paddle-in-hands (new) + xr-visibility OK. Kit verify.sh --playmode reports
  "could not read results" on Mac (`test status` without `--id`) — kit bug, results read directly.
- Boat visual = nested `Prefabs/Art/Rowboat_Visual.prefab` in BoatRig (BoatBuilder); placeholder hull mesh +
  M_BoatPlaceholder deleted. VERIFY OK, PlayMode 33/34, paddle-in-hands + xr-visibility OK. Simulator note: the
  default right controller sits 0.34 m above the eyes, so the held paddle points over the head (no hand visuals yet).
- Not committed. Staged lamproom/water packs below still not applied.

## WIP pause 2026-12-12 (user switching to code)
- Merged origin/feat/phase-1 (`519e243`: sky port, BoatWaterMask, water/builder changes). Conflicts: scenes
  RowingPool/Persistent + BoatRig.prefab taken from remote → **run SceneBuilder.BuildAll** to regenerate with the
  Quest3 art; Water.shader / WaterSurfaceBuilder auto-merged, never compiled. The staged water fix was written
  against the pre-merge Water.shader: re-check its diff before applying.
- Quest3 model packs (modeler, Drive "Bản sửa lại cho Quest 3": RowBoat, Radio, LightHouse, LampRoom, MusicBox)
  imported to `Assets/_Game/Art/Models/Quest3/`, materials `Art/Materials/Quest3/`, builder
  `Editor/Builders/Quest3ArtBuilder.cs` (+ ArtImportBuilder changes), prefabs Radio/MusicBox/LampRoom_Interior,
  Rowboat_Visual (squeezed to 3.0 × 0.85 m, oars hidden) and Beacon_Lighthouse rebuilt, tests `Tests/EditMode/Art/`.
  Agent stopped mid-run: **verify NOT passed yet** — run BuildAll + verify.sh --playmode first.
- User decisions 2026-12-12 (decision log): squeeze boat + hide oars; raised budgets, measure on Quest; LampRoom = own
  scene via fade (GameFlow). Docs updated (03, 04, 10, 11, 13, README).
- Staged, NOT applied, never compiled (kept outside Assets): `docs/agent/staged/lamproom/` (LampRoom module, GameFlow
  EnterLampRoom/ReturnToPrevious, spawn anchor, LampRoomSceneBuilder, ~41 tests; apply with `git apply CHANGES.diff`)
  and `docs/agent/staged/water/` (fix for the glossy/plastic water: distance roughness, GGX glint, lit body + crest
  scatter, macro normal, new normal maps; tests). Each has a README. Then recapture V1–V5 + art-reviewer.
- LampRoom defaults proposed (not yet user-confirmed): lens/beacon dark until BeaconLit; 0.5 s chapter-end fade;
  tracked eye height (seated); return point / exit / door direction → Story phase.

## Now
- Phase: 1 — Foundation (gate: open), 6/17 items. Goal: Phase 1 to Gate 1 review, paddling + water first.
- Done 2026-12-12 (VERIFY OK --playmode: 172 EditMode, 28 PlayMode, rowingpool-runtime 9/9): boat + paddle physics
  (collision 2.40 m/s² after the BoatBumper physics-scene fix; Tuning table filled), RowingPool + StrokeScript,
  paddle–water feedback (PaddleFeedback, WaterRipples pool 64, BoatWake, placeholder WAVs, DSP buffer 256,
  latency ≤ 2 frames test). Calmer long waves (5/4 mm) + "at rest on waves" band (decision log 2026-12-11).
- Water item (not ticked): code/tests pass (parity ≤ 5 mm, mesh 34.8 k tris, no depth texture); V3 got reed lines,
  float rope, upstream post, flow-aligned foam streaks (track B). Needs: recapture V1–V5 with the calmer waves
  (`ViewCapture.CaptureViews` / `CaptureViewsTier`, mono on Linux) and a fresh `art-reviewer` score (V3 failed before).
- Linux fixes: ScreenFader fade step cap (hitch could skip the fade), InputGateway no OVR reads without XR,
  `Editor/Machine/LinuxEditorXrGuard`, SceneBuilder load order (NewScene unloaded channels), kit verify.sh reads
  TestResults.xml when `test status` fails. Editor lane: scratchpad `editor-lane.sh` / `build-all.sh` (session only).

## Next
0. Goal PAUSED by the user 2026-12-12. V3 (current lane) failed art review a 5th time (docs/captures/water-l1/after3,
   stop rule hit): options asked — fix per reviewer + judge V3 in XR/headset, or keep mono criteria, or PENDING.
1. Water line stays unticked until V3 is decided.
2. Sky + time of day, clouds/mist/horizon (vr-environment), Sandbox scene (level-design), base audio, quality tiers
   (no runtime tier switch exists yet; `WaterLeaves.ApplyTier` is unused).
3. Review NITs left: WaterMarker `clip` hard edge on Quest MSAA, one-shot AudioSource moved while playing.

## Needs the other machine
- Mac + Quest 3 (user decided 2026-12-12: [Quest] items on the Mac later): install APK, 72 Hz / 0 missed frames
  60 s / 15-min soak, GPU ms per element (09), audio crackle at DSP 256, XR captures V1–V5 + XR scenario.

## Open decisions
- Alternating-stroke yaw wording "mean |yaw| ≤ 3" vs test "net yaw" (11-open-questions) — waiting for the user.
- Bumper on non-convex colliders — for the Sandbox level rule.
- [User] paddling + water feel check — PENDING (after the Quest build on the Mac).
- Final game name, Localization package — open.

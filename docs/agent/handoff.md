# Handoff

## Mac 2026-12-16 — Research-driven Sea1 water optics replacement

- `Sea1Pelagic.shader` is now the Sea1 material, not a small alteration to the old coast variant. Range 0.49 m at a
  sampled submerged shelf, 1.79 m by the start, 26 m offshore; authored shelf/bed map from 8,790 coastline
  intersections plus 67,197 rock source triangles. Two Snell-based bottom lookups only in nearby shallows,
  color absorption along the path, rough Fresnel and 64-pixel off-axis harbor cubemaps. No SSR, URP depth/opaque
  texture, realtime probes, or FFT. Boat control, contacts, 35,137-triangle water mesh, island/wood, and radio unchanged.
- 8 Sea1 EditMode + 7 CPU/HLSL parity tests passed, and 8 same-angle Simulator images at t=12 passed with no console
  errors. S12 shows a distinct bottom; S11 has shallow-to-deep and shore reflections; S13 no longer has dark grazing tears.
  Highest estimated peak of tested views 139,787 (S2). This is not GPU timing, Quest stereo or 72 Hz acceptance.
- Technical rationale and references: [sea1-pelagic-research.md](sea1-pelagic-research.md).
  Verified captures index: [sea1-pelagic](../captures/sea1-pelagic/README.md).
  The new source is uncommitted; no device install/deploy. Previously verified alternate APKs remain unchanged.

## Mac 2026-12-16 — The house sits on an island; solid pier and stone pass

- New keeper island (`Art/blender/keeper_home_island.py`, 43,612 / 12,412 / 4,272 triangles) and retaining terrace
  under the actual house. In Sea1 only the house moves 2.5 m inland and 1.20 m up, with seven 0.183-m stone rises,
  a timber rail and a level landing meeting the old prefab ramp. Scene-local steps add eight walk surfaces; no new
  terrain colliders in the rowing channel. The Intro house, jetty anchors, bell, boat/control/renderer water and radio remain.
- Both pier decks are now 92-mm closed, capped and beveled plank sections, never a planar proxy/one-sided distant slab.
  `Art/blender/solid_pier.py` deliberately does not edit the pre-existing `sea1_props.py` and asserts closed
  manifold source shells. Near and far prefabs additionally test visible undersides and end grain in Unity.
- `Sea1Slate.shader` combines triplanar grain from one 1024 local photo (Poly Haven `rock_face_03`, CC0),
  restrained color at the scale of bedding/joints, grain-derived relief and a darker wet band. Scope: Sea1 rock instances
  only, shared prefab atlases untouched. The Unity integration required an explicit synchronous shader import; this was
  verified by reviewing the replacement images after two failed interim material previews.
- Before/new image index: `docs/captures/sea1-home-island/README.md`. Five same-pose screenshots and zero console
  errors; after 7 Sea1 tests + 11 Jetty tests. Highest estimated triangles in those five views: 139,787 (S2, 610,213
  below the nominal ceiling); S6 104,845. Headset timing, comfort and stereo are pending (no adb device).
- The previous independent APK is preserved: `Builds/android/TheSevenLights-Sea1-Realism-2026-12-16.apk`
  (202 MiB, signed package verified). The newer local build is
  `Builds/android/home-island-2026-12-16/TheSevenLights-HomeIsland-Wood-Slate-2026-12-16.apk`
  (212,714,171 bytes, v2 signature and archive integrity checked). The older package hashes match their pre-build values.
  Neither the newer nor either older APK was installed, released or used for a headset measurement in this pass.

## Mac 2026-12-16 — Sea1 realism revision after direct visual feedback (working tree)

- The first revision was too subtle. In the same saved S2/S6/S5 poses, with the expected active sunset, I isolated the
  bright stripes: S2 no-sun-glint matches S2 baseline byte for byte, while removing reflection removes the bright comb
  and leaves only weaker wave-normal stripes. Source and evidence: \`Water.shader\` Sea1-only coast variant,
  \`docs/captures/sea1-sea-art-v2/diagnostic/\`.
- The latest water uses a broad horizon-safe sky reflection with one cubemap tap, separate nonparallel visual wave
  scales, roughness transfer, and a local wash/contact-darkening strip baked from 8,863 intersections. CPU wave geometry,
  rowing feedback and controls do not change. The camera, time-of-day preset, and current-lane decision stay the same.
- New visible ledges: \`Art/blender/sea1_headlands.py\` exports HomeWavecutHeadland (26,352/9,312/2,976 triangles)
  and KeeperSeawardShelf (32,940/11,640/3,720). A second pass lowered the central shelf to keep the lighthouse entrance
  readable and drew the home headland away from the dock. Scene-only siding, timber and glass finishes have a small
  textured sky fill without a second light or edits to the Intro prefab. No collision geometry was added.
- \`Sea1WorldTests\` 7 PASS, lint/docs/game console 0 errors. Final capture fixed only the water render clock to 12 s
  at \`docs/captures/sea1-sea-art-v2/final/\`; the diagnostic toggles froze within each comparison, not with a logged exact
  match to the final wave phase. XR Simulator does not certify right-eye presentation, animation, APK behavior or
  device frame time. APK generation/Quest acceptance are separate; no install or release is authorized.

## Mac 2026-12-16 — Chapter 1 graphics pilot (working tree, not committed)

- Paddle effects are tied to world-space blade/wave contact: quiet ballistic entry droplets, an oriented pull wake in the
  existing ripple batch, and brief drips from the wet edge. No physics, control, haptic, audio, or radio change. VFX-only
  milestone: `VERIFY OK --playmode`, EditMode **985**, PlayMode **90 + 1 existing inconclusive**, XR visibility **7**,
  oars-in-hands **12**. New tests cover blade/plane contact and ballistic lifetime.
- Sea1 gets its own water material, using the SunsetCool scene reflection. The builder measures the actual exposed
  coast geometry into a local 1024-pixel contact mask and transfers unresolved distant detail to roughness. No currents
  or ocean floor restored. No changes to wave phase or contact physics. Before/after XR: `docs/captures/world-look/after/Sea1`
  and `docs/captures/sea1-docking-pilot/after-water`. Tests and XR for coast/POV/room are filed in the same pilot folder.
- Separate Blender scripts in `Art/blender/`: `keeper_coast.py`, `keeper_terrace.py`, `jetty_joinery.py`,
  `table_joinery.py`, `boat_pov.py`, and `keeper_memory.py`. They keep the existing prop originals and texture
  atlases. LampRoom tables keep their footprints and top colliders; the Intro desk attaches the old center rail to its
  left legs. Boat legs/boots are visual-only while seated; sleeves follow visible, valid Meta wrists and still hide
  when the hands are hidden to hold the oars. The current train of captures is XR Simulator only.
- LampRoom puzzle rays use narrow, soft shells; instructions move above-left of the manipulation area. Guide text,
  timeouts, puzzle state, fades, lens geometry and radio remain the same. The actual 3840 × 1920 Blender still now
  replaces the empty Memory360 fallback. No `memory_360.mp4` was installed or rendered and the existing narration stays.
- The 750k visible-triangle ceiling is not a target to fill with arbitrary subdivisions. The editor command
  `tools/scenarios/sea1-graphics-budget.sh` estimates camera-frustum union after predicted LOD, counting each renderer
  once; the XR profiler's submitted triangles are a separate counter. The 8-view Simulator run peaked at **104,753**
  on S2_Jetty (17,012 coast, 52,604 world, 35,137 water), with **645,247** below the geometry ceiling. This is not a
  device or peak-frame guarantee; see `docs/captures/sea1-docking-pilot/mesh-budget.tsv` for per-view and per-category counts.
  The mandatory Quest 3/3S A/B at 72 Hz (GPU time, stale frames, 15 min thermals, stereo water/reflections and sleeve
  comfort) is **PENDING Quest**: no headset on adb.
  Keep the tier and render scale unchanged until that measurement. Do not stage or commit without the owner's request.
- Scope still open: animated Memory360 video; broad Intro/LampRoom materials and lighting; geometry revisions for the
  central tower/lantern, Fresnel puzzle pieces and the boat/oars (reused here); full-chapter geometry sweeps beyond
  Sea1. A full body and high-density visual tier were not added. The radio remains out of scope.

Updated: 2026-12-13 · machine: mac (+quest on adb) · branch: feat/radio-voice-tools

## Mac 2026-12-15 — World look pass (plan approved by the user; NOT committed)
- Plan: `/Users/ethan/.claude/plans/h-y-nghi-n-c-u-c-ch-glistening-lagoon-of-1710ea65-2dd0-41ad-af2a-60c8d0771156.md`
  (steps 0 standard+baseline → 1 sky/light → 2 water → 3 Blender redraws → 4 VR layout → 5 close). User answers: art bible =
  open sea + lighthouses; every model may be redrawn (team originals kept); Sea1 = Sunset but colder.
- Done step 0: `04-art-direction.md` rewritten (style, "World scale (VR)", palette, SunsetCool row, asset rows, "Chapter 1
  views"); decision log row 2026-12-15. New views Sea1 S3–S6, LampRoom L5. Baseline `docs/captures/world-look/before/`;
  art-reviewer 4–6/10. User approved the A/B/C model list: A = home island (missing), sea rocks + reef, both jetties,
  lamp-room wall/floor rust texture, big Fresnel lens + spare pieces; B = islet base, lighthouse stripes, flat plinths
  (mirror/keepsake stands), intro wall boards/pillar; C = radio, smoke, bow planks.
- Done step 1 (sky): preset `SunsetCool` (TimeOfDayBuilder, Sea1 uses it; tests TimeOfDayPresetTests), photo cloud cube
  ASTC 6×6 → 4×4 (SkyBuilder.PhotoCloudCube; SkyMaterialTests). Captures `world-look/step1/Sea1`.
- Deferred: URP MSAA 4→2 / shadow 50→25 m (no builder owns the RP asset; decide after a Quest measurement); lightmap bake
  of Intro/LampRoom after the models are final.
- Gotchas: Intro_Crack capture is black because the 35 s intro timeline ends during capture (camera.png shows Sea1) —
  pause the intro for after-captures. Partial builder runs must end with `AudioMixBuilder.RouteAll` (memory).
- No Quest on adb: every 72 Hz / GPU ms check is PENDING Quest.
- Step 2 water: glint kept (user-tuned 2026-12-12, test-guarded); waterline contact is baked into the rock texture instead
  of a Sea1 shore mask. Lamp-room sea plane still B.
- Step 3 (A) rocks DONE: `Art/blender/sea_rocks.py` v2 → SeaRocks_A/B/C + Reef (Reef moved out of sea1_props.py),
  shared baked material `SR_Rock` (Quest3ArtBuilder: SeaRockTextures, PlaceProp(Material)); reef ≤ 0.75 m and within 4 m
  of its centre (existing gameplay tests); S3_Midway view moved to 45 m so the reef is in frame. Tests:
  OwnPropsPrefabTests.SeaRocksAndReef_ShareTheBakedSeaStone_WithinBudget; photo HDRIs 4×4 in RowingGameLooksTests;
  texture count 192. VERIFY OK (EditMode 950) after BuildAll. Captures `world-look/step3c/Sea1`.
- Step 3 (A) jetties + home DONE: sea1_props.py build_jetty adds fascia boards, a tip ladder, a bell post; build_bell
  (LH_Iron, Quest3ArtBuilder.BuildJetty assigns it); Sea1Builder.BellOnJetty puts SFX_Bell in the bell. Home "island" =
  the father's WoodHouse (stilt house of the Intro) at the home jetty root (Sea1Builder.BuildHomeHouse, lights off).
  Tests: Quest3ArtPrefabTests.Jetties_HaveATipLadder_TheLighthouseOneAnIronBell, Sea1WorldTests. VERIFY OK (EditMode 952).
  Captures `world-look/step3d/Sea1` (S1 75 draw calls / 134 k tris). STOP POINT 2: show the user Sea1 before/after.
- User 2026-12-15 /goal "finish the whole plan" (= OK past stop point 2). User review: "rocks not realistic; side on from the
  jetty a cluster reads as one piece" → sea_rocks.py v3 (sculpted HIGH → decimated LOW, baked selected-to-active; platform +
  scree; IslandRim outcrops round the lighthouse islet in Beacon prefab, SR_Rock, MeshCollider). Captures `world-look/step3f/Sea1`.
- Lamp room A DONE: rust strength per pack in weather_textures.py (RUST LampRoom 0.4, dull brown; test
  LampRoomWallsAndFloor_HaveNoOrangeRustBlotches), LR_LensGlass / FL_Glass dark grey-green metallic 0.72/0.65 (test
  LensGlass_IsDarkGreyGreen_Reflective). B plinths DONE: Art/blender/pedestal.py → Pedestal.prefab, LampRoomBuilder.Pedestal
  (mesh hand surface; FurnitureColliders no longer lists the *StandTop boxes). Captures `world-look/step3e/LampRoom`.
  VERIFY OK (EditMode 958).
- User 2026-12-15: "use free online materials / models for realism; one level only, < 750 k tris" → decision log row;
  09-performance "Chapter 1 level <= 750 k". sea_rocks.py v3.1: Poly Haven CC0 `rock_face_03` + `mossy_rock` box-projected
  in the bake (sources `Art/textures/polyhaven/`), UVs through a smoothed proxy (few large islands), SR_Rock albedo+normal
  4096 / MS 2048 (Quest3ArtBuilder.SeaRockTextureSize), LOD0 7/10/11 k, reef 5 k, rim 16 k. Islet loose stones 26 → 16, smaller.
- B DONE: lighthouse stripes faded (FADE), Intro wood chips no longer pale blobs (weather_textures damage; test
  WoodTextures_HaveNoPaleChipBlotches), lamp beam 2 nested shells + BeamFade, Intro EyeClearance 0.6 (0.7 finds no room shot).
- BUG found by art + code review: lamp-room sea on M_Water_Opaque z-fought the floor (Water.shader pins vertices to the
  global _WaterLevel). Now a glossy Lit plane at SeaY; test Sea1WorldTests.LampRoomSea_IsAPlaneBelowTheGallery_NotTheWaterShader.
- Step 4 tests: Story/WorldLayoutTests (Sea1 route 5 m clear, reef 1.5–8 m beside it; lamp-room tops >= 5 cm apart →
  KeepsakePolar radius 1.08 → 1.04). Review fixes: Assume → Assert in the new scene tests, HomeHouse lights checked on the
  loaded scene, stacked <summary> fixed.
- Step 5: after-captures `docs/captures/world-look/after/{Sea1,LampRoom,Intro}` (max 99 draw calls / 252 k tris);
  art-reviewer before→after: S3 6.0→7.2, S4 5.6→7.4, S6 6.4→7.6, others held; its blocking A1 (teal through the lamp-room
  floor) fixed and recaptured. verify --playmode VERIFY OK (EditMode 967, PlayMode 89 + 1 inconclusive, xr-visibility 7,
  oars 12) before the last fixes; final `verify.sh` VERIFY OK (EditMode 967) after them.
- Stop-hook round (goal not finished): plan step 1 leftovers DONE — `RenderQualityBuilder` (first step of BuildAll) puts
  Mobile_RPAsset on the Medium tier (MSAA 2x, shadows 25 m × 1; test RenderQualityTests); `LightBakeBuilder` (last step of
  BuildAll) bakes Intro (2 maps) and LampRoom (1 map), Baked Indirect, non-directional, 10 texels/m, sun (+ lamp-room Fill)
  Mixed, story lights realtime, 1 m probe grid; lightmap UVs generated for LampRoom/WoodHouse/FloorCrack (Package.Lightmapped);
  tests LightBakeTests. B2 DONE: `Art/blender/jetty_dressing.py` → JettyDressing/HomeDressing (crates, lobster pot, rope
  coil, float; Quest3ArtBuilder.AddDressing; test Jetties_CarryFishingGear_AwayFromTheDockingTip). B4 curtain: builder copy
  `WH_House_LODn_SoftCloth.asset` with averaged fold normals per sheet face (Quest3ArtBuilder.SoftenCurtain; test
  WoodHouseCurtain_FoldsShadeSoft). Step 4: WorldLayoutTests.Intro_NothingWithinHalfAMetreOfTheEye (closest LOD0 triangle
  to seat + SeatedEye). Gotcha: Intro `Shot_*` transforms are the seat on the floor, the eye is SeatedEye (1.2 m) above.
- BUG fixed 2026-12-16: CreditsDirector counted the deltaTime of the frame the Title state was raised in, so after a long
  scene-change frame the credits ended at 11.99 s < CreditsSeconds (Chapter1ScenarioTests credits band FAIL x3). Now that
  frame advances 0 s; test CreditsDirectorTests.Title_TheEnteringFramesDeltaIsNotCounted. Final `verify.sh --playmode`
  VERIFY OK: EditMode 977, PlayMode 90 + 1 inconclusive, xr-visibility 7, oars 12; chapter bands all PASS.
- C items DONE (step 0 review): radio RD_Screen amber emissive + RD_LED lit (test Radio_ScreenGlowsAmber_LedLit); bow planks
  pale chips gone with the wood recipe fix (test WoodTextures_HaveNoPaleChipBlotches now covers RB2_Wood/WoodIn); the "smoke
  puff" is a cloud in the photo sky cube, softer since ASTC 4×4 (step 1). Final `verify.sh --playmode` on this state:
  VERIFY OK — EditMode 980, PlayMode 90 + 1 inconclusive, xr-visibility 7, oars 12. adb: no device (Quest checks blocked on the user).
### Next
1. [Quest] GPU ms / 72 Hz for Sea1, LampRoom (beam overdraw, lightmaps), Intro; memory pass (4K SR_Rock, lightmaps). PENDING Quest.
2. Left (not blocking): Intro_Room side wall (small house, 0.6 m clear), WoodHouse siding texel density, lens glass darker
   than the reviewer likes, C items if the user wants them. Optional: Poly Haven `coast_rocks_05` scan for scree, photo wood
   for the jetties (UV rework).
3. Nothing committed: commit only when the user asks.

## Mac 2026-12-14 — /goal Chapter 1 demo complete (code DONE; NOT committed)
- User decision: intro back to the real-time `Intro` cut scene; Intro360 / intro_360.mp4 / IntroVideoRenderer / IntroVideoPlan removed
  (decision log 2026-12-14). Video360Player = memory only (VideoSync kept).
- Last checks: `verify.sh` VERIFY OK (lint 0, EditMode 940); PlayMode 88 passed / 0 failed / 1 inconclusive (TestResults.xml 08:59);
  `xr-visibility` + `oars-in-hands` SCENARIO OK; Chapter 1 scenario TOTAL 428.8 s (band 345–510), 2 intro cuts in black.
- FINAL: `verify.sh --playmode` VERIFY OK in one run (EditMode 947, PlayMode 88 + 1 inconclusive, scenarios 7 + 12); Chapter 1
  TOTAL 449.8 s; review 0 BLOCKING (tier retried once XR is up; scenario line recorder uses `LineStarted`). Crash fixed: eye texture scale set in players only (`QualityTierValues.SetsEyeScale`). Roadmap line ticked.
- Build 2026-12-14 13:35: `Builds/android/MyVrGame.apk` (dev, 222 MB) after VERIFY OK --playmode (EditMode 947, PlayMode 89 + 1
  inconclusive, Chapter 1 447.6 s). XR previews in `docs/captures/build-2026-12-14/`. Fixed from the previews: hidden volume
  sliders' row labels hidden too (PauseMenuFlowTests); `WalkBody.Step` skips while its controller is off (WalkBodyTests).
  Known: gap on the Settings page where the 3 sliders were; one lamp-room table untextured; subtitles English.
### Next
1. [User] approve DRAFT lines; record `lamp.arrive`; render `memory_360.mp4`; voice language; lamp-room walking.
2. [Quest] full chapter at 72 Hz, voice + duck, radio with a real key.

## Mac 2026-12-13 — /goal "Chapter 1 audio + father's radio" (DONE, VERIFY OK --playmode; NOT committed)
- Phase 1 slice, roadmap line "Chapter 1 radio and audio feel" (10-roadmap.md). Last verify: VERIFY OK --playmode 2026-12-13 —
  lint 0, EditMode 882, PlayMode 83 + 1 old inconclusive, xr-visibility 7, oars-in-hands 12; Chapter 1 total 362.8 s.
- Built: `RowingTutorial` (hint context restore after turn-around, `Progressed` → `HintProgress` channel, `row.stuck` / `row.circle`
  re-armed after 5 m, follow-the-bell ×3 every 30 s, halfway/almost from the crossing start distance, 15 s crossing cooldown;
  numbers in `SeaRules`); `FatherRadio` (+`PushToTalkGate`: A = step while `StepOffered`, frame latch; `VoiceAsker`; `SpeakingGate`
  → `RadioSpeaking`); `RadioMixDucker` + `AudioMixBuilder` (`Audio/Mix/GameMix.mixer`, internal mixer API by reflection, 28
  sources routed); `WitRadioVoice` null checks; `SceneBuilder` no longer needs the (git-ignored) Wit asset.
- Recorded (VoiceStudio profile C): row.stuck 1–2, row.circle 1–2, sea.followbell 2–3, VO_Intro_01–03, VO_Memory_01 (26.5 s!).
- Tests: RowingTutorialTests (+22), RadioVoicePipelineTests (fake IVoiceInput), RadioMixTests, FatherLinesTableTests, RadioAiTests;
  Chapter1ScenarioTests logs "CHAPTER sea lines" and fails on out-of-context lines; its "walking frozen after memory" check now
  waits for the room to reappear (Ending is applied behind the fade — test raced it).
- Docs: radio/README, 02-gameplay §2–3 §9–10, 05-audio Mix/Voice, 11-open-questions, 13-assets-list, decision log (5 rows).
### Next
1. [User] approve DRAFT lines (row.stuck, row.circle, sea.followbell 2–3 + older DRAFTs); decide memory narration 26.5 s vs 15 s.
2. [User] live Claude/Wit test with a real key (`radio-keys.json` + Wit asset, outside the repo) — agents only test with fakes.
3. [Quest] hear the voice and the duck, logcat `[Radio]` (debug builds), 72 Hz.
### Open
- Review suggestions not done: corrective lines can go stale in the queue during the tutorial (no expiry); static uses
  max(setting, clip length) so no overlap — the 0.35 s cap is guarded by `RadioMixTests` on the clip.

## Mac 2026-12-12 — session "Lỗi xoay gương và radio" (code DONE, VERIFY OK EditMode 801; not committed; NOT on the Quest yet)
- Mirror (user: "không nắm được"): stand moved 0.66 → 0.49 m from the stand point (`LampRoomLayout.MirrorStandPolar` 114°, r 1.02;
  `MirrorReachLimit` 0.52), rim reach 6 → 8 cm (`MirrorRimReach`, builder sets `Grabbable.rimReach`). BuildAll run 17:25.
- Rowing (user: "ẩn hết tay khi chèo"): the hand that holds an oar is not drawn, no ghost (`InputGateway.SetVisualHidden`,
  `HandVisualClamp` forceRenderingOff, `OarRig.hideHandVisuals` + `ApplyHandVisuals()`); pinning kept behind `pinHandVisuals` (off).
- Radio: Wit `/message` returns NO intents for any text (even training phrases) → every question was I17. Added `IntentChain`:
  Claude Haiku 5.5 (`ClaudeIntentRequest`, UnityWebRequest in `WitRadioVoice.AskClaude`, timeout 3 s) → Wit → `LocalIntentMatcher`
  (234 phrases in `IntentUtterances`, generated from wit-utterances.en.json). Key file `radio-keys.json` {"anthropic_api_key"} in
  persistentDataPath (Quest) or `~/.config/the-seven-lights/` (Mac): NOT present → Claude path untested live. Offline match: 9/11 samples.
- Verify: EditMode 801 pass (RadioAiTests 19, LampRoomLayout mirror reach); PlayMode HandVisualClamp 5/5, AlwaysHeldOars 9/9. Full
  --playmode NOT green: `Chapter1ScenarioTests` "walking still frozen after the memory" (not from this session; peer "Intro và phần
  guide" changed timelines, Intro/Sea1 need its rebuild), scenarios xr-visibility / oars-in-hands failed with eval errors while
  peers recompiled — re-run when the Editor is quiet. `WeatheredTextures_...` timed out once under load, passed on re-run.
- Next: [User] Claude key file; [Quest] build APK, check mirror grab, hidden hands, radio (logcat `[Radio]`); vr-code-reviewer pass
  not done. Open user question: replace the solid hands by ghost-only hands everywhere (recommended yes, opacity ~0.5 + depth prepass).
- Leftovers not mine: staged `Assets/InitTestScene*.unity` (3 files from interrupted test runs).

## Mac 2026-12-12 — session "Chóng mặt khi di chuyển" (walking comfort DONE in code; lamp room no-walk NOT started)
- Done (not committed): quantized walk 1.4 m/s (stick start 0.35/stop 0.2, 30 m/s²), back/side 60 %, ramp vertical ≤ 0.5 m/s
  (`WalkMath.SlopeSpeedCap`), eye glide ≤ 0.6 m/s lag ≤ 0.35 (`RigPoseMath.FollowHeight` in RigFollower), vignette Low 30→45 /
  High 22→36 full while walking, setting Walk direction Look/LookAtStart (`WalkSettingsApplier`, menu row in MenuBuilder).
  Docs: 07-comfort, 02-gameplay 4b, 06-ui-ux, decision log. Reviewer fixes applied. BuildAll run; dev APK (with lens v4) on Quest 15:58.
- Verify: EditMode 752 pass; PlayMode WalkBodyTests 11/11 (ramp max vertical 0.50 m/s); full --playmode run in progress (scratchpad verify_pm2.log).
- NEW user decision (2026-12-12): **no stick walking anywhere** (dock too); lamp room keeps all 7 steps, player stands fixed in front
  of the lens hole (hole: polar 90°, r 0.72, h 1.86), matchbox/repair table, mirror, pieces L/M/S moved within arm's reach.
  Mirror aim uses sun.forward only (no occlusion) → mirror can move. Next: WalkBody stick off (keep code), drop Walk direction
  menu row, stand ≈ (0,0,1.2) yaw 180, re-place props in LampRoomLayout/LampRoomBuilder + tests, docs §5/4b/07, BuildAll, verify.
- Coordination: peer `game-unity-b7` owns lamp room v4; asked it to stay off LampRoomLayout/Builder/Editor until told.
- Peer notes: hole yaw random at load (`PuzzleTuning.lensHoleRandom`, `LampPuzzleController.PlaceHole`, `LensHoleYaw.Pick`) →
  set false or face the stand; capture 0.15 m, ghost 0.30 m; grab reach 0.15 m to nearest point; update
  `Quest3ArtPrefabTests.LampRoom_V4_*` (SpareLensHomes) and keep `Chapter1ScenarioTests` (SimulatePlaceRing, SimulateAimLensAtSea).
- build.sh launch fails: APP_ID com.mystudio.myvrgame ≠ real package com.UnityTechnologies.com.unity.template.urpblank (user decision).

## Mac 2026-12-12 — session "Radio AI: Wit STT + Claude Haiku 5.5" (research done, code NOT started)
- Done: `tools/radio/wit_upload.py` (user ran it: Wit app has 22 intents + 234 utterances; /message returned no
  intent yet = training pending). `Assets/WitConfiguration.asset` exists (client token, untracked; app info empty).
  README radio step 3 points to the script. Lint 0. No C#/asset change → no verify needed for this session.
- User decisions: intent classifier = **Claude Haiku 5.5** (`claude-haiku-5-5`); Wit = STT (+ its intent as fallback).
  Key file outside repo (Mac `~/.config/the-seven-lights/radio-keys.json`, Quest `persistentDataPath` via adb push).
- Plan: (1) plain C# `ClaudeIntentRequest` (build JSON body: system = character sheet + diary + 22 intents, cached;
  user = transcript + step + lamps lit + last 3 Q/A; `output_config.format` json_schema enum of the 22 Wit names;
  parse → Intent) + `RadioKeys` parser + `RadioAskFlow` (timeout 3 s → Wit intent via IntentResolver → I02); EditMode
  tests. (2) `ClaudeIntentClient` = UnityWebRequest POST https://api.anthropic.com/v1/messages, headers x-api-key,
  anthropic-version 2026-10-21 (no SDK: IL2CPP unsure). (3) `WitVoiceBridge`: `Oculus.Voice.AppVoiceExperience`
  Activate() on A down / Deactivate() on release; `VoiceEvents.OnFullTranscription(string)`, `OnResponse(WitResponseNode)`
  → `GetTranscription()`, `GetIntents()` (WitIntentData name/confidence), `OnError`; asmdef refs VoiceSDK.Runtime,
  Meta.WitAi, Meta.WitAi.Lib. (4) IIntentClassifier async; builder wires AppVoiceExperience in Persistent. (5) decision
  log (README radio says "no LLM at play time" → changed), verify, vr-code-reviewer.
- Open: gitignore `Assets/WitConfiguration.asset`? (asked); Claude API key from Console (user); A also = step ashore.
- Not mine: working tree has the lamp-room session's changes (deleted LampRoom_Wide/LR_Cloth…) — unverified.

## Mac 2026-12-12 — session "Bố cục hải đăng, texture Blender" (DONE, VERIFY OK; not committed)
- Grip-to-hold oars: `OarRig.ReadInput` tracked = Tracked && GripHeld; easy reverse/brake = Trigger only. Tests: AlwaysHeldOarsTests (+NoGrip, +GripReleasedMidStroke), oars-in-hands.sh expects no oar held without Grip. Docs: 02-gameplay build + controls row, roadmap note, decision log.
- Intro: 3 dark lighthouses (`LighthouseLayout` + `LighthouseScatter`, random each load, #1 nearest 105–140 m, others 200–300 m, ≥ 90 m from #1); LighthouseLayoutTests.
- Blender (scripts in Art/blender, re-runnable): `sea_rocks.py` → SeaRocks_A/B/C (3/5/8 rocks) placed in Sea1 30–38 m off the route; `rowboat2_weathering.py` → RB2_* weathered (originals in Art/textures/RowBoatEdit1/original); `repair_table.py` → RepairTable.fbx + RT_Wood set (Cycles bake ~2 min), replaces the greybox table in LampRoom (same top 0.74 m + BoxCollider). OwnPropsPrefabTests; Quest3ArtPrefabTests texture count 189.
- Open: no XR capture / art-reviewer pass of the new art yet; Quest APK built by b7 predates these changes; Trigger reverse has no hysteresis (review suggestion).

## Mac 2026-12-12 — Chapter 1 /goal (session game-unity-b7; DONE — VERIFY OK --playmode 2026-12-12)

### Now
- Phase 1 (Foundation) + Chapter 1 slice. Goal "Chapter 1 plays intro → ending, every non-headset item done" — done.
- Last verify: VERIFY OK --playmode 2026-12-12 12:29 — lint 0, docs 0, EditMode 595, PlayMode 62 + 1 old inconclusive,
  xr-visibility 8, oars-in-hands 12. `Chapter1ScenarioTests`: intro 48.5 (2 cuts in black), boat 25.4, crossing 74.4,
  dock 1.1, puzzle 145.8, light 18.0, keepsake 12.5, tune 5.6, memory 15.0, ending 30.0, total 371.8 s (360–510).
- Ticked (10-roadmap): boat RowBoatEdit1 line, father's radio, intro + memory (cut scene, 15 s), LampRoom, full-chapter scenario.
- User decisions: intro = Unity cut scene, third person; memory 15 s; total 6–8.5 min (decision log).
- User decisions (end of goal): keep the puzzle player model (rings 2–3 without a wait); goal scope = Chapter 1 items only
  (Foundation lines Water surface, Paddle–water feedback, Progression, On-foot walking stay open, outside this goal).
- Done this goal: model delivery merged (Matchbox/Matchstick/Mirror over the greybox; mirror + hand prefabs turned 180° to
  face +Z); `Intro` scene (IntroBuilder/IntroDirector/CutSceneMath, GameFlow `CutFadeRequested`); hands hidden in Intro/Memory;
  father_lines.tsv 8 columns (98 lines, DRAFT scenes 1–3) + FatherLinesTableTests; logbook/oil can; RowBoatEdit1 swap +
  re-tune (physics-engineer) + bumper touch speed; vr-code-reviewer rounds: 0 BLOCKING, SHOULD FIX fixed.
### Next
1. [User] approve DRAFT lines (16-scene-script.md, father_lines.tsv status DRAFT), record voice, render memory_360.mp4 (15 s).
2. [Quest] Chapter 1 start → end at 72 Hz; headset feel of RowBoatEdit1 rowing; hand height (hands 0.13–0.24 m under the eye).
3. Human playtest: puzzle with a check-in per ring = 184.5 s (11-open-questions); scene 2 lower bound.
### Open decisions
- Intro character model (greybox `Figure_Placeholder` now); narration fits 15 s?; ISDK grab vs HandGrabber; bumper double event.
- Peer session "Bố cục hải đăng" wants to change OarRig (grip-to-hold, against the "always held" decision), IntroBuilder
  lighthouses (3 random) and add SeaRocksBuilder: told to wait for this verify and merge, not overwrite.

## Mac 2026-12-12 — second model delivery (drive-download-20261212T015528Z-1-001; session "Model thiếu"; IN PROGRESS)
- Check: 8 packs already in `Assets/_Game/Art/Models/Quest3` are identical to the drive (only skipped `*_Roughness`,
  `*_Metallic`, FloorCrack's `WH_Floor` copy). Missing = 7: Hands (Hand_L/R), OilLantern, Matchbox, Matchstick, Mirror,
  Rock1, RowBoatEdit1. Extracted to `/private/tmp/claude-502/s/990971483651/scratchpad/dl/`.
- User decisions 2026-12-12: (1) REPLACE the player boat with RowBoatEdit1 (re-tune rowing: physics-engineer);
  (2) LampRoom: real Matchbox / Matchstick / Mirror over the greybox, puzzle logic unchanged; (3) OilLantern, Rock1:
  prefabs only; Hands: prefabs only, rig wiring belongs to session "Bật tay ảo" (it edits only RigBuilder.cs).
- NOTHING of this session is in Assets/ (moved out 2026-12-12 so other sessions' BuildAll / verify stay green).
  Staged in `/private/tmp/claude-502/s/990971483651/scratchpad/`: `stage/Editor/Builders/Quest3ArtBuilder.cs` (8 new
  packages + prefabs OilLantern, Matchbox, Matchstick, Mirror, Rock1, Hand_L, Hand_R, RowBoatEdit1; `AllClips` hand
  poses, `ClampTextures` MS_Wood, skinned tris in Describe) and `stage/Tests/EditMode/Art/Quest3ArtPrefabTests.cs`:
  whole-file copies over git HEAD (md5 of HEAD in `q3.orig.md5`: if Assets differs, merge, don't overwrite);
  `stage/Scripts/Puzzle/MirrorStandPose.cs` + `MirrorStandVisual.cs`, `stage/Tests/EditMode/Puzzle/MirrorStandPoseTests.cs`
  (new files); LampRoomBuilder = anchored patch `python3 -I reapply_lamproom.py <repo>/Assets/_Game/Editor/Builders/LampRoomBuilder.cs`
  (the audio session edits that file too: never copy a whole LampRoomBuilder over it).
- Next when no other session holds the Editor (hands + audio sessions send "done"): `copy_packs.sh` → staged files → BuildAll → verify → boat swap brief
  to physics-engineer (BuildRowboatVisual: RB2_* nodes, oar mesh frame, Radio_Mount without a socket, hull proxy,
  OarTuning pins at the model's oarlocks ±0.665 m, RowboatVisual tests' 3.3 m → 3.42 m) → docs (13-assets-list rows,
  decision log) → vr-code-reviewer.
## Linux 2026-12-12 — pause menu + Settings + guide cards (read first)
- User asked: build the settings menu from `Menu1.png` (Drive) and the guide cards of sheet tab "guide", matching the
  references. Answers: Map → Controls (seen cards), Turn Type → Rowing Easy/Realistic, input = controller ray +
  trigger (B back), LiberationSans only, docs + build now (G01 live, G02–G09 data only). Design: `06-ui-ux.md`
  (Visual language, Screens and panels, Placement, Guide cards); decision log row; open questions 4 new rows.
- Built: module `Scripts/UI/` (MenuModel, SettingsEdits, PanelRayMath, PanelPlacement, TriggerEdge, GuideCardQueue,
  CardFollow, HoldReleaseDetector, PauseMenuView, GuideCardDirector/View, GuideTrigger, data SOs); Core
  `SettingsService` + `GameSettingsAnchor` (settings.json now loaded/applied at runtime), `PauseController.menuOpenChanged`;
  `BoatSettingsApplier`, `RowingSettingsApplier`; `HandState.Secondary` (B/Y); `RigFollower.recenterApplied` channel;
  shaders `MyVrGame/UIPanel`, `MyVrGame/UIText` (ZTest Always, Overlay+20); `MenuBuilder` (sprites, materials,
  G01–G09 data, `Prefabs/UI/PauseMenu|GuideCard.prefab`), wired by SceneBuilder/RigBuilder/BoatBuilder/RowingPoolBuilder.
  TMP Essential Resources imported (`Assets/TextMesh Pro`). Captures `docs/captures/ui-menu/`.
- Evidence: UI tests VERIFY OK (EditMode 43, PlayMode `PauseMenuFlowTests` 7 incl. New Journey fade test). Full
  verify before the review fixes: VERIFY OK (474 EditMode, 68 PlayMode). vr-code-reviewer: 1 BLOCKING (New Journey
  fade fight) + 3 SHOULD FIX — all fixed. Full verify AFTER the fixes NOT green: EditMode 474 pass, PlayMode 68/69 —
  `BoatMooringTests.FixedUpdateStepping_MoorAndRelease…` times out (180 s) because the Editor runs play mode at ~1 fps
  (measured: 37 frames in 37 s; machine swapping 10 GB). It passed in the earlier full run; re-run after restarting
  the Editor / freeing RAM. xr-visibility console error = Input System USB keyboard device (machine), not code.
- Nothing committed. PENDING [Quest]: ray feel, text readability, overlay UI GPU ms; [User]: open the menu on focus loss?

## Linux 2026-12-12 — merge main (Chapter 1) into radio + pause menu branch (read first)
- User asked to merge into main. main had its own radio (`FatherRadio`, `HintSystem`, `father_lines.tsv`, stubs for STT
  and intents). User chose: keep main's radio, add only the Wit part. Dropped my `RadioBrain`, `RadioLineBook`,
  `RadioTopics`, `RadioStep`, `LampPuzzleSteps`, `RadioIntent`; kept `IntentResolver`, now returning main's `Intent`
  (Wit names ↔ I01–I22, floor 0.6, ranked by `IntentPriority`). My ~300 English takes moved to
  `docs/game/radio/father-lines-draft.en.txt` (script draft for the voice recording, not loaded by the game).
- `HandState.PrimaryButton` (main) and `HandState.Primary` (UI branch) were the same button: unified to `Primary`.
- Scenes and prefabs rebuilt by the builders after the merge (no YAML hand-merge).
- Verify after the merge: EditMode 538/538, PlayMode 69/70. NOT green: `Chapter1ScenarioTests` times out (30 min) on this
  Linux box only: the Editor runs play mode at ~1 fps (measured 1 game-s per ~50 real s; not paused, focus true).
  PENDING [Mac]: run `verify.sh --playmode --filter Chapter1ScenarioTests`. Merged to main on the user's OK anyway.
- Voice SDK `com.meta.xr.sdk.voice` 85.0.1 stays installed. NEXT: [User] Wit app (English) + server token outside the
  repo + import `docs/game/radio/wit-utterances.en.json`; then a Wit `ISpeechToText`/classifier behind `FatherRadio`.
  Open: A is both talk (radio) and step ashore (`ShoreController`).

## Mac 2026-12-12 — RowingGame sky / fog / light port, all 7 looks (session sky-port; IN PROGRESS)
- User asked: take RowingGame's sky, fog and light over as they are, every scene (day and night), no changes to the sky.
- Plan: presets `Rain`, `Fog`, `Wind`, `Storm`, `ClearNight`, `StarryNight` = RowingGame `WeatherBuilder.Region02…07`
  (region 1 = existing `Sunset`); one HDRI cloud sky per preset (`TimeOfDayPreset.CloudSky`; copy `Noon (Overcast)`,
  `Noon (Cloudy)`, `Night`, `NightGalaxy` .exr from `../RowingGame/Packages/xyz.staggartcreations.skyboxes/Skyboxes/HDRI`
  to `Art/Textures/Sky/Sky_NoonOvercast|NoonCloudy|Night|NightGalaxy.exr`); `EnvironmentState` + `CloudSpeed`,
  `CloudHideDir/Radius/Fill` (paint over the HDRI's own sun/moon, shader `_CloudHole*`), `StarDome`, `MoonDisc`;
  new `NightSky` component + `MyVrGame/SkyProp` shader + `StarDome.fbx`, `Moon.fbx` (→ `Art/Models/Sky`), palette
  (→ `Art/Textures/Sky/Sky_Palette.png`) from RowingGame, group scaled 0.6 (far plane 600 m); `Sea1` preset
  Afternoon → Sunset (03-content §2 says sunset; one line in `Sea1Builder`, re-read it first: model-fix session edits it).
  `LampRoom` stays Afternoon (mirror puzzle needs sun 20° / az 270°, f1's answer). `RowingPool`: `Install(…, nightSky: true)`.
- State: all code staged OUTSIDE the repo in `/private/tmp/claude-502/s/163462112692/scratchpad/stage/Assets/_Game/…`
  (same relative paths; originals' checksums in `…/scratchpad/orig.md5`), nothing written under `Assets/` yet: session
  f1 holds the Editor (PlayMode run) and sends "done" when free. Then: copy staged files + assets in, lint, BuildAll,
  verify (EditMode + `MyVrGame.Environment` PlayMode), XR captures of the 7 looks via `TimeOfDayBuilder.Preview(name)`
  (restore with `Preview("Sunset")`), `vr-code-reviewer`, docs (04 mood table, decision log, 13-assets-list, roadmap note).
- Not ported (not sky / fog / light): rain particles, lightning flash + thunder, ambience loops, sea colors and waves per
  region, the Poly cloud banks + birds (`SkyDressingBuilder`: paid pack, 800 m out = past the far plane).

## Mac 2026-12-12 — weathering + knocks pass, NOT YET IN THE GAME (session model fix; read first)
- User asked (2026-12-12): models must look old, with traces of time (stains, bleached wood, moss, rust) and knocks
  (dents, chips, gouges). Done in Blender only, outputs under `Art/` (outside Assets):
  `Art/blender/weather_textures.py` → `Art/textures/<Pack>/*_Albedo|_Normal|_MetallicSmoothness.png` (43 materials of
  LightHouse, WoodHouse, Ship1, LampRoom, MusicBox, Radio, FloorCrack; deliveries kept in `Art/textures/<Pack>/original/`);
  `Art/blender/rowboat_albedo.py` → `Art/textures/RowBoat/RB_Atlas_Albedo.png` + `RB_Atlas_Normal.png` (geometry-aware
  wear, chips on 0.8 % of the atlas); `Art/blender/sea1_props.py` re-exported the jetties with missing / snapped /
  warped planks and split pile heads (`Art/models/export/Jetty.fbx`, `JettyHome.fbx`).
- PENDING, in this order, when the Editor is free (session f1 held it for PlayMode runs; wait for its "done"):
  1. `python3 -I /private/tmp/claude-502/s/379787443462/scratchpad/apply_weather_patch.py` from the repo root (generalises
     `Quest3ArtBuilder.ImportOwnArt` to copy every `Art/textures/<Pack>/<file>.png` over the pack texture of the same
     name + adds `WeatheredTextures_InAssetsAreTheOnesMadeInArtTextures`). If the scratchpad is gone: redo that from
     this description.
  2. `SceneBuilder.BuildAll` → `verify.sh` until VERIFY OK.
  3. XR captures of Sea1, RowingPool, LampRoom (`capture-xr.sh --out modelfix/weathered-<scene>`), look at them, tune
     the strengths in `weather_textures.py` (tables `DAMAGE`, recipe amounts) if a material reads as noise in VR.
  4. Decision log row + `13-assets-list.md` rows (textures weathered, originals kept), then `art-reviewer`.
- Not checked: normal-map green direction of the packs (dents assume Unity / OpenGL +Y); if dents look like bumps in
  the captures, flip the sign of `sy` in `bend_normal`.

## Mac 2026-12-12 — Sea1 art pass + lighthouse "flying" fix (session model fix; read first)
- Lighthouse "flying": real cause = RowingPool current lane (shared `T_WaterLagoon`) drawn as a pale stripe across Sea1.
  Fix: shader global `_WaterCurrent` pushed by `WaterSurfaceApplier` (`WaterSource.HasCurrent`). Decision log 2026-12-12.
- Blender MCP art (scripts `Art/blender/rowboat_albedo.py`, `sea1_props.py`; exports in `Art/models/export`): rowboat
  albedo repaint; `Jetty.prefab`, `Jetty_Home.prefab`, `Reef.prefab`; island apron + boulders in `Beacon_Lighthouse.prefab`.
  `Quest3ArtBuilder.ImportOwnArt` copies them in. Lighthouse 1 moved to (50.25, 50.25) (jetty tip unchanged).
- Evidence: VERIFY OK (EditMode 410) after BuildAll; XR captures `docs/captures/modelfix/after/xr` (S1_Start, S2_Jetty).
- PlayMode (run by session f1 after BuildAll with these changes): VERIFY OK, EditMode 410, PlayMode 46 passed + 1 old
  inconclusive, xr-visibility 9, oars-in-hands 12; Chapter1Scenario docked at the new jetty after 86 s of rowing
  (crossing 68 s, band 60-90); the home-jetty pile colliders do not hold the boat at the start.
- NOT run: art-reviewer, [Quest] GPU ms (island +5 k tris at LOD0). Nothing committed.
- Incident: this session's patch of `Sea1Builder.cs` deleted the f1 session's `BuildHomeJetty` (two sessions edited the
  file at once); restored as the same placement (tip `HomeJettyTip`, yaw +180°) but with the 6 m jetty model instead of
  the greybox. f1 session: check it still matches what you intended.

## Mac 2026-12-12 — open sea, RowingGame sunset sky, water anti-repetition (session water/sky; read first)
- User asked (all done, decision log rows 2026-12-12): no lagoon bed/bank (open sea, baked depth 30 m everywhere,
  `WaterSurfaceBuilder`); no drifting leaves/flecks (`WaterLeaves` not added); no orange `HandleMarker` ball on the oars
  (`BoatBuilder`); RowingGame sunset sky = new preset `Sunset` (`TimeOfDayBuilder`, RowingPool only) + `SkyGradient`
  variant `_CLOUDS_PHOTO` sampling `Sky_Sunset.exr` (+~2.8 MB); water rim 80 → 580 m (`WaterMeshSettings`, distant
  objects floated); ripple anti-repetition in `Water.shader` (2nd layer per cascade, fetches 9 → 13 / 17 → 25).
- VERIFY OK 2026-12-12: EditMode 394; PlayMode filter `MyVrGame.Rowing.Tests` 27 + xr-visibility + oars-in-hands.
  Unfiltered --playmode gave "Unknown error" (long Chapter1ScenarioTests of the f1 session). Captures (scratch, not kept).
  BuildAll ran before the last Water.shader edit (shader only, no rebuild needed). Nothing committed.
- Open: user has not seen the anti-repetition result in the headset; macro layer (17 m) may still read as a pattern.
  Sea1 shows RowingPool's current-lane stripe (shared T_WaterLagoon) though its lane is off — told f1, not fixed.
  M_Sky is shared: Editor views show the last-built preset; runtime applier is correct (capture with CaptureViewsPreset).
- PENDING [Quest]: water GPU ms with 13/25 fetches; Sunset HDRI cost.

## Mac 2026-12-12 — Chapter 1 vertical slice (session game-unity-f1; read first)
- Goal (/goal): Chapter 1 playable start→end. Plan + progress: `docs/agent/chapter1-plan.md`; roadmap Phase 2/3 Chapter 1 lines (6 ticked, 2 code-done with PENDING User).
- Built (uncommitted): modules Puzzle / Radio / Story + Core/Flow `ChapterFlow`; builders `ChapterAssetsBuilder`,
  `LampRoomBuilder`, `Sea1Builder`, `Video360Builder` (scenes Intro360, Sea1, LampRoom, Memory360; Persistent runs the chapter);
  shader `MyVrGame/Skybox360`; `tools/audio/make_placeholders.py`; `Data/Radio/father_lines.tsv` (94 lines).
- Evidence: VERIFY OK --playmode 2026-12-12 after BuildAll (incl. model-fix session's jetty/reef/lighthouse): EditMode 410,
  PlayMode 46 + 1 old inconclusive, xr-visibility 9, oars-in-hands 12. `Chapter1ScenarioTests` (timeScale 1): intro 48.5,
  crossing 70.1, dock 1.1, puzzle 166.4, light 18.0, keepsake 12.5, tune 5.5, memory 25.0, ending 30.0, TOTAL 397.8 s (6–7.5 min) — all
  PASS with a first-time player model (obeys each line; each puzzle step at the 20 s idle check-in). Scene 2 = 25.1 s, under the
  30 s doc estimate → open question (needs a human playtest); test bands only its 45 s upper bound.
- Fixes this round: test loads Persistent additively (Single load killed the CLI test bridge → "Unknown error"); GameFlow adopts
  only chapter scenes; docking measures bow → jetty deck segment (`DockingCheck.BowToJetty`, tests); Sea1 reef at 55 m / 6 m left,
  home jetty; Video360Player sets the sky only while its scene is active, no audio while paused.
- vr-code-reviewer round 2: 0 BLOCKING; SHOULD FIX skybox → fixed; light music after memory → not applicable (music under
  Logic, one-shot); ChapterStateVisibility has no EditMode test (covered by the scenario: visible at Memory, hidden once the overlay loads).
- Peers: run only ONE Editor driver; a parallel verify wipes a PlayMode run's results (happened once).
### Next
1. Human playtest: confirm scene 2 (30–45 s) and the puzzle (2–3 min) with a real first-time player.
2. [Quest] 72 Hz run + lamp room ≤ 48 k tris on device. [User] father's voice lines, intro/memory `.mp4`.
### Open decisions
- ISDK grab vs own HandGrabber; memory 25 s vs 15 s; Sea1 route — all in 11-open-questions.

## Mac 2026-12-12 — 4 more Quest3 model packs in the game; rowing tests (read first)
- User asked: bring all models from `~/Desktop/drive-download-20261211T205341Z-1-001 2` (9 zips) into the game, arranged
  sensibly, and fix errors. The 5 known packs were byte-identical (only Roughness/Metallic PNGs extra, not imported).
  New: WoodHouse, FloorCrack, Ship1, FresnelLens → `Assets/_Game/Art/Models/Quest3/<Name>/{Models,Textures}` (Albedo/
  Normal/MetallicSmoothness only; FloorCrack's WH_Floor copy skipped, reuses WoodHouse's material). `Quest3ArtBuilder`
  builds `WoodHouse.prefab` (FloorCrack 4 stages inside, stage 0 shown; 2 realtime point lights, no shadows),
  `Ship1.prefab`, `FresnelLens_L/M/S.prefab`. `RowingPoolBuilder.BuildLandmarks` places WoodHouse (-38,0,36) yaw 135 and
  Ship1 (20,0,30) yaw -70 (`RowingPoolLayout`), batching-static except movable parts (door, floor stages, boom, rudder).
  FresnelLens NOT swapped into LampRoom (budget: 46 k → ~59 k > 48 k) — open question. Docs: 13-assets-list (4 rows),
  decision log, roadmap [Quest] landmark GPU line, 11-open-questions (2). vr-code-reviewer: 0 BLOCKING, 3 SHOULD FIX
  (static on movable parts + builder leak on throw fixed; realtime house lights left for the Quest measurement).
- Fixed on the way: duplicate refs in `MyVrGame.EditorTools.asmdef` (merge leftover, blocked compile); hull test exact
  float compare → 1e-4. physics-engineer fixed the 4 EditMode rowing tests (OarMath test convention, RowingScript
  145→144 steps per stroke carry fix, stroke-table note + decision-log row "Oar geometry as built" — pending user feel).
- physics-engineer then tuned the 7 PlayMode failures by numbers (no band changed): blade normalCoefficient 1.0→1.25,
  handSpring 20000→30000, yaw damping linear 320 / quadratic 0, yaw inertia 60→40, oar solver iterations 16→32, Easy
  grip fades 1.9→2.4 m/s (`OarAssist.GripAtSpeed`), collision scenario launches the oars with the boat,
  `InputGateway.StopSimulation` untracks at once; BoatTuning v3, OarTuning v6; 02-gameplay Tuning/Measured filled;
  open: yaw feel (inertia 40 is a feel value), thin pivot margins, Easy has no design section (11-open-questions).
- User then asked: remove every object not imported from the user's Blender files → `KarstPlaceholder` towers no longer
  placed in RowingPool (code kept, unused); world reflection = sky only; water surface + lagoon bed kept (asked the user
  whether to drop the bed too). Decision log row added.
- **VERIFY OK 2026-12-12 with --playmode** (EditMode 295, PlayMode 45 + 1 inconclusive, xr-visibility, oars-in-hands)
  after BuildAll; rowing vr-code-reviewer 0 BLOCKING, fixes applied (StopSimulation clears Grip/Trigger, new
  `RowingTuningAssetTests` assist top speed < comfort cap), re-VERIFY OK (EditMode 296); solver-32 cost → [Quest] roadmap line. Nothing committed. PENDING
  [User]/[Quest]: rowing feel on the headset, GPU ms of landmarks + house lights.

## Mac 2026-12-12 — CORE ACTION CHANGED to oarlock rowing
- 03:50 user asked to pull: WIP committed (42b3acd, NOT verified) + merged origin fdba6da (water rebuild, sky presets)
  as 038f37a. Scenes/BoatRig.prefab kept from the rowing side → **run SceneBuilder.BuildAll first**, then compile,
  verify. Lint 0 errors. Editor was hung (no answer since 03:30, after Simulator session exit) — user to restart it.
  Rowing state: Easy reverse/brake/entry ramp/haptics done (checkpoint 4); 4 EditMode rowing tests fail (OarMath
  LiftForBladeDepth, 3 RowingScript); Realistic cruise 1.13 m/s and hand separation 33 mm fail; oars-in-hands haptic
  check not yet run; PlayMode suite, verify.sh and docs pending.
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
- Phase: 1 — Foundation (gate: open). Item: Water surface (roadmap, unticked) — REBUILD approved by the user
  2026-12-12 after research; first version is in the main checkout (uncommitted), built and captured.
- Landed: `Water.shader` (world cubemap `_WorldReflection` with box projection + 3-tap vertical stretch, Bruneton-style
  rough Fresnel on the geometric+macro normal, per-channel absorption body lit by real irradiance, GGX sparkle glint,
  no UV warp, no per-facet body light), `LagoonBed.shader` (caustics), looping spectrum ripple arrays
  (`RippleSpectrum.cs`, baked in `WaterSurfaceBuilder`: A 96×128², B 48×256²), `KarstPlaceholderBuilder` (10 towers +
  256² world cubemap), `WaterOptics.cs`, `WaterAbsorption.cs`, `KarstTowerMesh.cs`, tests. Palette one step lighter
  (shallow `#71BCAC`, deep `#266B6D`); ripple rings/wake toned down ~40 % (`PaddleFeedbackBuilder`, `WaterRipple.shader`).
- Captures: `docs/captures/water-rebuild/after1/` V1–V5 (before: `docs/captures/sky-tod/after2/`, `water-now-2026-12-12/`).
  Gone: marble swirls, grid dots, stacked white glint blobs, candy gloss. NOT yet good: tower reflections not visible
  (V1), body flat/dull and not brighter, bed + caustics not visible in the shallows (V5), towers look like loaves.
- Last verify: VERIFY OK 2026-12-12 (256 EditMode, after `SceneBuilder.BuildAll`); PlayMode not run by this session.
- User feedback 2026-12-12 to keep satisfying: no vertical columns of dots, no candy gloss, boat-pass effect less
  strong, colour a bit brighter. User has not yet seen `after1`.
- Other session "Phần còn lại của code" owns Sky + time of day (`TimeOfDayBuilder`, `Scripts/Environment/`, sky-only
  per-preset cubemap in `RenderSettings.customReflectionTexture`). Message it before driving the Editor.
- Worktree `.claude/worktrees/agent-a9bfe122c6061e5de` (branch `worktree-agent-…`) = source of the rebuild; everything
  is copied to the main checkout, it can be removed when the user agrees.

## Next
1. Reflection not visible — leads: towers are pale cream against a pale peach sky (low contrast; darker/mossier
   towers), rough Fresnel factor ≈ 0.5 at grazing for σ ≈ 0.08, towers at 65–260 m vs capture box ±150 m. Check
   `_ReflectionParams`, `_IrradianceRef`, the baked cubemap PNG itself, then recapture V1.
2. Body: brighter (user), visible depth gradient; bed + caustics in shallows (check `_BedColor`, `_BedEstimate`,
   alpha = 1 − mean transmittance, `_Absorption`); recapture V2/V5.
3. Review items open: shortest ripples get 3.9 frames per period (flicker risk → ≥ 8), slice-order test for the
   flipbook import, C#↔HLSL parity test (source-grep tests are interim), foam `noise2` / reflection taps as first
   fetch cuts (9 fetches still water, 17 in lanes).
4. `art-reviewer` on after1 vs before; update `04`/`09` if numbers change; then user headset check.
5. Still staged, not applied: `docs/agent/staged/lamproom/`.

## Needs the other machine
- Mac + Quest 3: GPU ms of the new water (budget 2.0 ms; unmeasured), XR captures V1–V5 both eyes, 72 Hz check,
  shimmer of the ripple arrays in the headset.

## Open decisions
- V3 current-lane art review (failed 5 times, goal paused) — waiting for the user.
- Remove the worktree; commit the rebuild — waiting for the user.
- LampRoom defaults; alternating-stroke yaw wording; final game name; Localization — open.

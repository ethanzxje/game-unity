# Quest 3 gameplay review · 18 December 2026

The working tree includes the existing work staged on top of `269af76`. Comparisons use that working version before these changes, unless a row explicitly names a different baseline. Game paths below start at `Assets/_Game/`. Scene and prefab changes were made through Unity and reflected in their builders. No save migration, new package, refresh-rate change or global collision-layer change was made.

## 1. Start Game and Continue

**Finding.** The menu already cleared the in-memory guide queue when Start was pressed. A start event sent directly to chapter flow could bypass that reset. No persisted “tutorial completed” skip was found. A fresh Sea1 constructs the tutorial at Grip. The old first recording told players their hands were already on the oars even though the shipped BoatRig requires both Grip buttons. The first visible card arrived only after the rowing lesson.

**Change.** A StartScreen → Intro transition clears guide history even when the button is bypassed. The original button path closes the menu before the transition, so it resets once. At Grip, G00 explains both buttons for six seconds using the existing guide queue. The old line remains available for automatic pickup. Straight, turn, praise and the radio card still follow. Controls has ten rows instead of nine. Continue resumes the current paused game. It does not load a checkpoint from disk. Checkpoint restart retains learned cards. No changes to save or settings writers.

**Evidence and cost.** The pause-menu tests seed learned cards, exercise the pointer and chapter event routes, and check Continue preserves history and the settings save count. The full chapter test exercises the transition into the boat and the crossing. This adds one small card asset and one Controls row, with no new frame loop.

**Files.** `Scripts/UI/PauseMenuView.cs`, `Scripts/Story/{SeaJourneyDirector,SeaLineIds}.cs`, `Editor/Builders/MenuBuilder.cs`, `Data/UI/GuideCards.asset`, `Data/UI/GuideCards/G00.asset` and its metadata, `Prefabs/UI/PauseMenu.prefab`, `Tests/PlayMode/UI/PauseMenuFlowTests.cs`, `Tests/PlayMode/Story/Chapter1ScenarioTests.cs`.

## 2. Hull and environment contact

**Finding.** Several visible surfaces were purely decorative. The pier decks began 44 cm above water. The older bumper sampled eight points and used axis-aligned bounds for concave mesh colliders. Those bounds can contain open water and miss the actual face and its normal. The blades can also reach a wall before the hull. A maximum-speed broadside test exposed another problem when water resistance and bumper deceleration added together.

**Survey.** Inspected the built Sea1 in the Editor, comparing active collider and renderer bounds across the waterline from −0.6 to +1.1 m, grouping visual LODs. The table covers the playable sea, including off-route features. RowingPool is a physics test scene. Interior and cinematic scenes have no playable boat.

| Group | Existing coverage and changes |
|---|---|
| Boat | Convex hull proxy approximately 3.42 × 1.40 m, shaft capsules, blade boxes and articulated oarlocks. The water mask, bow fittings and lantern remain visual. |
| Main shore | Kept Island, Lighthouse, IslandBoulders, IslandRim, Reef, SeaRocks A/B/C, basalt headland, tidal arch and keeper layered rock colliders. Added IslandApron, arch scree and sand pocket. |
| Home, landing and fishing village | Kept stair treads. Added KeeperHomeIsland, KeeperQuaySteps, HamletTimber and HamletSkiffs using LOD1 meshes. |
| Jetty and HomeJetty | Kept six pile capsules per pier. Deck box centre Y 0.50 → 0.16 m and height 0.12 → 0.80 m. Deck top stays +0.56 m, bottom drops to −0.24 m. Added both structural meshes, both dressing float meshes and the keeper catwalk. |
| Floating landmarks | Added kinematic capsules following the existing buoy and sail motion. Buoy radius 0.64 m and height 1.50 m. Sailboat radius 0.94 m and length 6.16 m. |
| Visual detail | Strata overlays, wood trim, railings, fittings, cottage details and rope rely on the underlying solid. Water and ripples, wildlife, vegetation, lights and the three scenic horizon layers have no independent blocker. Fine protrusions and the distant backdrop can intersect the player if taken outside normal routes. |

The survey led to 12 additional shared mesh colliders and two moving proxies, with 61 active World colliders after the change. The additions only accept Boat and Oar. Default (0) and Boat (6) already collide. The bumper mask remains Default and Props (8), value 257. Oar is layer 7. HandSurface (9) stays out of hull response. The hull and oars keep Continuous Speculative detection and interpolation at a 1/72 s physics step with at most two steps per frame.

**Response and cost.** Inside the 3.5 m search area the bumper now sweeps the moving hull and pinned oars against solid surfaces and brakes along the closing normal. Dynamic props keep the probe and reduced-mass response. The existing 5 cm skin, 2.2 m/s² engagement and 2.8 m/s² maximum remain. Water resistance now counts against the braking budget. A nearby obstacle can add up to three sweeps per active physics step. Mesh cooking, memory, and worst-case contact costs need gameplay profiling.

| Editor thin-wall test | Approach speed | Peak deceleration over 0.1 s | Peak absolute yaw rate |
|---|---:|---:|---:|
| Bow | 2.5 m/s | 2.664 m/s² | 0.02°/s |
| Stern | 1.5 m/s | 2.355 m/s² | 0.02°/s |
| Port and starboard | 0.8 m/s | 0.431 m/s² | 0.27°/s |
| Port and starboard | 2.5 m/s | 3.22 before drag accounting → 2.729 m/s² | 0.84°/s |
| 35° and 135° relative to bow | 2.5 m/s | 2.653 and 2.669 m/s² | 2.31 and 0.92°/s |

Two additional glancing tests started at 1.5 m/s toward the wall and 2 m/s parallel to it. The boat traveled 6.545 m and 6.544 m along the wall in seven seconds. Peak deceleration was 1.174 m/s² and peak yaw was 0.54°/s. In the separate solid bow test, final speed was 0.001 m/s and peak single-step deceleration was 2.635 m/s².

The 2 cm mesh wall cases exercise the shipped boat prefab in local physics and check it can move away. These are controlled tests. They cannot certify every triangle, moving obstacle, narrow gap or sustained stroke into a corner. The end-to-end chapter also checks the navigation lane and docking.

**Files.** `Scripts/Boat/BoatBumper.cs`, `Scripts/Water/ReferenceCoastFloat.cs`, `Editor/Builders/{Quest3ArtBuilder,ReferenceCoastBuilder}.cs`, `Prefabs/Art/{Jetty,Jetty_Home}.prefab`, `Scenes/Sea1.unity`, `Tests/EditMode/{Art/ReferenceCoastSceneTests,Environment/Sea1WorldTests}.cs`, `Tests/PlayMode/Rowing/RowingScenarioTests.cs`.

## 3. Clarity

**Finding.** There was no compositor sharpening. Low quality also reduces eye texture scale to 0.8. The connected headset was set to Auto. No evidence established the exact optical cause. The Android URP asset already uses 1.0 render scale, 4× MSAA and HDR off. Camera dynamic resolution and Android automatic dynamic resolution are off. The Meta foveation extension is present, with no forced level and Unity FFR disabled. The texture mip limit is zero, streaming is off and anisotropy is per texture. Sampled wood uses trilinear filtering and 4× or 8× anisotropy. No full-screen blur pass was identified.

**Change and cost.** Set OVRManager eye-buffer sharpening from None (0) to Normal (8192). Kept the eye scales for Low/Medium/High at 0.8/1/1 and LOD bias at 0.7/1/1.5. This uses the existing compositor path without increasing game pixel count or adding a camera pass. Any compositor cost, optical gain and possible ringing need a controlled through-lens comparison. The Editor test checks the actual rig prefab setting.

**Files.** `Editor/Builders/RigBuilder.cs`, `Prefabs/XRRig.prefab`, `Tests/EditMode/EditorTools/RenderQualityTests.cs`.

## 4. Matchbox and logbook pickup

**Finding.** World-aligned renderer bounds could pick the oil can from a position intended for the box. The old radio contact volume overlapped the book by about 12 mm, with an observed 13 mm displacement on pickup.

**Change and cost.** Select loose table props by the nearest point of the oriented query box. Only the book and box gain reach, from 15 to 18 cm. Matchbox table X goes from 10 to 17 cm. The radio contact volume follows the visible cabinet 47 mm back. Retained the original in-hand pose, swept follow, fresh press requirement and Grip hysteresis (0.55 press, 0.35 release). The query reuses existing colliders and local-space math. There is no new physics body or global grab radius increase.

**Evidence.** Simulated left and right controller poses 17 cm above each prop, checked the exact selected object, pickup movement below 3 mm, 12 cm lift within 3 mm and release. Hardware hand size, controller occlusion and crowding while flipping pages remain to be checked.

**Files.** `Scripts/Puzzle/{Grabbable,HandGrabber}.cs`, `Editor/Builders/{LampRoomBuilder,LampRoomDecorBuilder}.cs`, `Scenes/LampRoom.unity`, `Tests/PlayMode/Story/HeldLampRoomTests.cs`.

## 5. Taking and striking a match

**Finding.** The 60 mm tray travel was applied as a local offset under a 0.052 scale, producing only 3.12 mm of visible movement. The loose match followed the sleeve. The old strike check sampled one point per frame at the end of the box and used world speed, allowing both missed passes and false strikes when hands moved together.

**Change.** Puzzle tuning version 6 → 7. The tray follows the pulling hand relative to the moving box in metres, travels 40 mm and opens at 95% (38 mm). The match rides on the tray, which stops competing for Trigger once open. The head reference moves from 27.5 to 23 mm from stick centre. Both 52 mm long sides work. The head segment is clipped to the strip in the moving box frame. The old 20 mm distance check becomes a −3 to +12 mm contact band and ±14 mm across the strip. At least 12 mm of net travel along the strip and 0.30 m/s of predominantly lengthwise speed are required. Either direction works. One pass produces one flare.

**Puzzle decision.** The original story requires damp matches and a mirror to light the lighthouse. The previous spark now becomes a flickering warm tip flame for up to one second, ending on release. It cannot permanently ignite the wick. The existing scrape, haptic request (0.3 for 40 ms) and repeated-failure hints remain. A sustained flame that solves the puzzle would change the story.

**Evidence and cost.** Math tests cover missed-frame crossings, both sides, direction, velocity, travel and duplicate rejection. The controller test takes the box, pulls out the tray, grabs the match, strikes, checks one ignition, active effect, audio playback, haptic request and unlit wick, then releases. The effect reuses a single unlit object with no additional point light. The contact math operates on one segment per held frame. Physical buzz, audio balance and real gesture success rates remain unmeasured.

**Files.** In addition to the pickup files, `Scripts/Puzzle/{LampPuzzle,LampPuzzleController,PuzzleTuning,StrikeDetector}.cs`, `Data/Tuning/PuzzleTuning.asset`, `Tests/EditMode/Puzzle/PuzzleMathTests.cs`.

## 6. Rowing response

**History and cause.** Compared the working changes and HEAD against the drag logic from `42b3acd`, tracked input in `14d9518`, Grip-required rowing in `2328532` and the holding option in `99e4f97`. The earlier Easy glide condition depended on one oar still being held. Releasing both after a stroke restored full surge drag. No equivalent reduction in blade force or sustained held-stroke performance was found. This explains a shorter released glide. It does not establish the cause of every report of slower rowing.

**Change.** In Easy, released glide now keeps the 0.65 drag scale instead of reverting to 1.0 once the blades clear. Intentional braking and Realistic retain their original drag. Kept 0.1 s entry ramp, 115 N force cap, 155 kg hull and limits of 2.5 m/s and 30°/s. No added per-frame calculations of consequence.

**Editor comparison.** Same built prefab and 72 Hz flat-water harness, ten 0.55 m two-hand cycles with 1 s push and 1 s recovery, then four seconds of coast. These are scripted controller inputs. Before and after refer to the change to the glide condition, with a held control.

| Easy measurement | Before | After |
|---|---:|---:|
| First cycle | 1.133 m | 1.133 m |
| Ten cycles | 32.747 m | 32.747 m |
| Mean distance per cycle including acceleration | 3.275 m | 3.275 m |
| Speed after ten cycles | 1.731 m/s | 1.731 m/s |
| Peak acceleration over 0.1 s | 1.306 m/s² | 1.306 m/s² |
| Released coast | 4.355 m | 5.073 m (+16.5%) |
| Released speed after coast | 0.634 m/s | 0.899 m/s |
| Released peak deceleration | 0.815 m/s² | 0.671 m/s² |
| Held coast | 5.069 m | 5.069 m |

The held control ended at 0.899 m/s and peaked at 0.284 m/s² of deceleration. The transient on release differs even though coast distances now agree closely. Separate standard Realistic runs gave approximately 1.26 m/s cruising speed.

**Files.** `Scripts/Rowing/OarRig.cs`, `Tests/PlayMode/Rowing/EasyRowingTests.cs`.

## 7. Stability and comfort

**Finding.** The rig already follows interpolated horizontal position and yaw in LateUpdate. None already suppresses hull pitch, roll and heave. The connected headset had None selected. Visible hull movement, collision impulses, yaw or frame pacing may therefore be contributing even with camera tilt off. The Subtle option previously passed full heave up to 3 cm.

**Change.** Boat tuning version 4 → 5. Angular damping pitch/yaw/roll 300/320/300 → 375/320/375. Subtle tilt share 25% → 12.5%, maximum per axis 2° → 1°. Heave share 100% → 50%, limit ±30 → ±15 mm. No new smoothing of yaw, translation or tracked head pose. Water motion and the existing None setting are preserved.

**Evidence and cost.** Rig pose math and PlayMode follower tests check motion limits. The scripted stroke roll peak moved from 0.111° to 0.103°. Settling from 10° took 0.722 s versus 0.583 s previously, still within the 3 s criterion. A wave-rest run measured 0.025 m/s peak speed, 1.26°/s peak yaw and 0.002 m/s net drift. No new camera pass or update loop. Human comfort still needs direct evaluation.

**Files.** `Scripts/Boat/{BoatTuning,RigFollower,RigPoseMath}.cs`, `Data/Tuning/BoatTuning.asset`, `Tests/EditMode/Boat/RigPoseMathTests.cs`, `Tests/PlayMode/Boat/RigFollowerTests.cs`.

Updated design references under `docs/game/` include `01-concept.md`, `02-gameplay.md`, `03-content.md`, `05-audio.md`, `06-ui-ux.md`, `07-comfort.md`, `09-performance.md` and `13-assets-list.md`.

## Verification record

### Physical Quest 3 via USB

Built the six enabled scenes with Unity 6000.3.29f1 for Android. The final APK is 259,750,861 bytes, version 0.1.0 (1), with SHA-256 `dc654ca278435e3132ddf0edadc36555a5980425c55b313dccaebcbf3c44b399`. Android signature verification passed. The package and signing certificate match the previous build. The installed APK hash also matches. The existing project still uses the template package ID. This is a local test build.

- Updated in place with ADB. The device's `save.json` and `settings.json` SHA-256 hashes matched before installation, after installation and after launching. No uninstall or data clear. A file comparison around startup does not test saving after completing a chapter.
- A cold launch succeeded. The game initially lost XR focus. Bringing its task forward again produced a running, visible, focused OpenXR session. The headset's captured stereo image shows the sky and sea in both eyes with most menu text outside the resting view. This is a compositor capture. It cannot measure lens focus, legibility in the headset or hand tracking quality.
- Final build, stationary start scene, Auto, 72 Hz. Over 84 one-second VrApi samples including startup there were 26 stale frames and five reported tears. The first interval was partial and there were dips to 67 FPS. In the last 60 intervals (12:56:10–12:57:09 local time) the reported rate was 72–73/72, with two stale frames, two reported tears, mean `App` 9.23 ms and mean `GPU%` 0.783. One startup `App` value was invalid, outside the steady sample. This does not establish a gameplay GPU budget or a performance delta against the original APK.
- The device reported `Fov=0`. Fifteen initial samples included `ShrpLCnt=1`. The field was absent later, so sustained sharpening is unconfirmed. Startup logged `FoveatedRenderingInfo struct size mismatch` and warnings about unavailable optional spatial functions. No SDK or renderer migration was attempted. Recheck these warnings with a worn headset before tuning foveation.
- Unity reported zero build errors and 79 warnings. Of these, 78 concern renderers registered with multiple LOD groups. One concerns screen-space ambient occlusion, which is on the PC renderer. The Mobile renderer asset has no SSAO feature. LOD ownership and its possible cost remain outside this change.

Local artifacts are in `Builds/android/quest3-gameplay-2026-12-18/`, including `TheSevenLights-Quest3.apk`, `quest3-start-view.png`, `quest3-start-timing.log`, `build-warnings.txt`, `sea1-waterline-before.txt` and `editor-measurements.txt`. Build output is local and ignored by Git.

### Code, Editor and simulator

- Code review covered the chapter and guide events, save boundaries, Grip latch, actual input path, held geometry, striker and effects, oar hydrodynamics, camera follow and rendering assets. Git history informed the glide comparison. Metrics in sections 2, 4, 5, 6 and 7 come from Unity Editor tests or probes. They are independent of the on-device start-screen sample.
- Unity compiled with zero errors. Project lint reported zero errors and two warnings, the partial builder file name in LampRoomDecorBuilder and a gated coroutine in RigFollower. Documentation checks passed. Unity's prefab serializer emits six trailing spaces on empty name and text fields in the new Controls row, flagged by `git diff --check`. Other tracked edits pass the whitespace check.
- Final EditMode run passed 1,095 tests. Final PlayMode run took 498.42 s, with 124 passed, zero failed and one inconclusive. `InputGatewayNoXrTests.NoXrDevice_HandsUntracked_NoErrors_SimulationStillWorks` requires no XR device and the simulator was active. The focused reruns also passed all 12 menu and 26 rowing scenarios. See `playmode-tests.json` beside the APK.
- The scripted chapter ran from intro through credits back to Start in 380.8 s. The Grip card preceded G01. The voice log shows straight, turn, praise and bell in sequence. Tutorial took 19.3 s, crossing with detour 98.8 s, arrival speed 0.80 m/s and puzzle 152.7 s. This chapter test uses scripted rowing and puzzle actions. The separate held-object test uses simulated controller poses through the game's input path.
- The repository verification script ended with `VERIFY OK`. Meta XR Simulator passed seven visibility checks and twelve oar/input checks in RowingPool. Simulator stats show Mobile, scale 1, pipeline MSAA 4, eye target MSAA 1 and 1680 × 1760 per eye. These are simulator values. Quest eye-buffer sampling was not independently measured. See `verify.log` and `xr-simulator-stats.txt` beside the APK.

## Quest 3 manual acceptance checklist

Use a clear seated space and tracked controllers. Record the APK hash, graphics tier, motion level, dominant hand and approximate play time. Stop if discomfort starts.

- [ ] Complete the tutorial, return to the title and choose Start again twice. Confirm the intro, both-Grip prompt, straight strokes, turn, praise and radio guide. Pause mid-lesson and in the lamp room. Continue must resume each point without replaying earlier steps or changing settings. Recheck a checkpoint restart and an existing save.
- [ ] Approach both jetties, between piles, floats, the quay, steps and catwalk, the reef, all three rock groups, home island, arch, hamlet, skiffs, buoy and sailboat. Use bow, stern and each side, then shallow and diagonal approaches. Repeat at drift, cruise and the 2.5 m/s cap. Keep stroking against a corner, release, then back out. Check for early invisible stops, clipping, spinning, rebound, blade snagging or shaking. Confirm normal docking still transitions into the room.
- [ ] Compare the same viewpoints and fit with the prior build. Read menu type, guide cards and book print, inspect the match head, then the distant tower, pier edges and rigging. Check the centre and periphery during slow head turns for blur, shimmering and halos. Compare Auto and High. Restore original settings.
- [ ] With each hand, try ten pickups each of book and matchbox from above, front and side, including near the radio and oil can. Record missed and wrong picks, movement at pickup, wrist angle, clipping, page turns and reliable release. Hold Grip before approaching to check accidental pickup.
- [ ] Swap which hand holds the box. Pull the tray fully with Trigger, release and press again on the match. Try both long sides in both directions while stationary and while moving the box. Record successful deliberate strikes out of ten per hand. Test taps, light jitter, slow drags, moving both hands together and near misses. Check one flare, scrape and pulse per strike, extinguishing, the damp-match hint and mirror solution.
- [ ] Repeat ten equal push/recovery strokes in Easy at a one-second cadence per half-stroke. Coast for four seconds with hands held, then repeat with both released. Compare distance, perceived catch and stopping. Verify deliberate Trigger braking, reverse, one-handed turns, tracking loss, regrip and Realistic mode.
- [ ] Compare None and Subtle at rest, in waves, rowing straight, pivoting, braking, drifting, colliding and recentering. Watch the horizon and boat separately. Confirm natural head movement and no camera jump after pause or focus loss.
- [ ] Log app FPS, GPU time, stale frames and thermal state for at least 15 minutes, including the busy coast, repeated impacts and lamp effects. Target 72 Hz and the project GPU budget of 12.5 ms. Investigate sustained misses and any OpenXR warnings before approval.

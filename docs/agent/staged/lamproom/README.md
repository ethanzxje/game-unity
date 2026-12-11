# LampRoom staging (2026-12-12)

The files mirror repo-relative paths. To apply everything from the repo root, run `git apply <this dir>/CHANGES.diff`
(`git apply --check` passes against `feat/phase-1` @ 2b65138). No .meta files are included; Unity generates them. Nothing
has been compiled or run yet, so the next step is `verify.sh` (EditMode + PlayMode) and then `SceneBuilder.BuildAll`.

## New module `MyVrGame.LampRoom` (refs Core)
The asmdefs are the exact output of kit `new_module.py LampRoom --refs Core`, run on a temp copy. The tool re-sorts the
EditorTools refs (Unity.* first).

| File | What |
|---|---|
| Scripts/LampRoom/MyVrGame.LampRoom.asmdef | module asmdef |
| Scripts/LampRoom/LensRotation.cs | plain C#: 8 °/s default, clamped to ≤ 10 °/s (03-content beam rule), linear ease start/stop (exact distance), crank = lens × ratio (12), angles wrapped [0,360), 0 alloc |
| Scripts/LampRoom/DoorHinge.cs | plain C#: open/close/toggle, open angle (default -100°, clamped ±180), max °/s (120; 0 = instant), 0 alloc |
| Scripts/LampRoom/BeaconRamp.cs | plain C#: 0..1 light level, linear ramp ≥ 2 s (03-content), 0 alloc |
| Scripts/LampRoom/LampRoomLens.cs | MB on Lens_Pivot: turns the lens about the parent's up axis and Crank_Pivot about the horizontal lens→crank line. Listens `BeaconLit` (bool) |
| Scripts/LampRoom/LampRoomDoor.cs | MB on Door_Pivot: public `Open/Close/Toggle` for the interaction layer later |
| Scripts/LampRoom/BeaconLight.cs | MB on the light under Beacon: ramps intensity on `BeaconLit`; the light is disabled while dark |

## Core (Flow)
| File | What |
|---|---|
| Scripts/Core/Flow/SceneHistory.cs | NEW plain C#: Current/Previous, one level deep. `Entered`, `Returned` (clears previous), `Adopt`, `TryGetReturnTarget` |
| Scripts/Core/Flow/PlayerSpawnAnchor.cs | NEW runtime anchor SO (same pattern as BoatSeatAnchor) |
| Scripts/Core/Flow/PlayerSpawnPoint.cs | NEW MB: registers itself in the anchor while enabled. Has `EyeHeight` (default 1.6 m) and optional `lookAt` (yaw-only facing). It never moves the rig |
| Scripts/Core/Flow/GameFlow.cs | CHANGED: see the API below |

### GameFlow API added
- `public const string LampRoomScene = "LampRoom"`
- `public void EnterLampRoom()`: the same as `Load("LampRoom")`, behind the fade.
- `public void ReturnToPrevious()`: goes back to the previous content scene behind the fade. Ignored with a warning while busy or when there is no previous scene.
- `public string PreviousScene`. `CurrentScene` is now backed by `SceneHistory`. A failed load (scene not in the build list) changes no history.
- New optional field `returnSceneRequested` (VoidEventChannel, asset `Data/Events/ReturnSceneRequested.asset`). The existing `loadSceneRequested("LampRoom")` path also works.
- After the new scene is active, one extra frame passes under the black before the fade-in, so the rig places the player there first.

## Boat (rig: RigFollower stays the only rig writer)
| File | What |
|---|---|
| Scripts/Boat/RigPoseMath.cs | CHANGED: adds `SpawnPose(spawnPos, facing, eyeHeight, out rigPos, out rigRot)` (yaw only) |
| Scripts/Boat/RigFollower.cs | CHANGED: adds an optional `spawnAnchor` field. With no boat seat, the rig stands at the placed spawn's eye point (yaw only). A new or cleared spawn is taken over at once with a recenter only while the view is black (alpha ≥ 0.5, i.e. GameFlow's scene fade). In view, it runs the existing recenter fade and moves at full black. The boat seat keeps priority. With `spawnAnchor` null, behaviour is unchanged |

## Editor
| File | What |
|---|---|
| Editor/Builders/LampRoomSceneBuilder.cs | NEW: see the builder section below |
| Editor/Builders/SceneBuilder.cs | CHANGED: `LampRoomSceneBuilder.Build(log)` runs after RowingPool, and the GameFlow `returnSceneRequested` channel is wired |
| Editor/Builders/RigBuilder.cs | CHANGED: adds `SpawnAnchorPath = Data/Anchors/PlayerSpawnAnchor.asset` and wires `RigFollower.spawnAnchor` |
| Editor/MyVrGame.EditorTools.asmdef, Tests/*/MyVrGame.Tests.*.asmdef | CHANGED: each gains a reference to MyVrGame.LampRoom |

### LampRoomSceneBuilder
- It builds `Assets/_Game/Scenes/LampRoom.unity` from `Prefabs/Art/LampRoom_Interior.prefab`, with the room at the origin.
- If the prefab is missing, it logs and skips (no throw).
- If a named child is missing, it logs a WARNING and skips that part. A missing Spawn_Point gets a fallback at (0,0,1.25) facing -Z.
- Children it uses: Spawn_Point, Lens_Pivot, Crank_Pivot, Door_Pivot, Beacon, MusicBox_Socket (checked only), Room_Static, Window_Glass.
- Components it adds:
  - LampRoomLens, wired to the crank and `Data/Events/BeaconLit.asset`
  - LampRoomDoor
  - PlayerSpawnPoint (anchor, eyeHeight 1.6, lookAt = Lens_Pivot)
  - BeaconLight: a realtime amber point light under Beacon, range 4.5, no shadows. It reuses a Light that is already there.
  - A kinematic Rigidbody on a moving pivot only if colliders sit under it.
- Moving pivots get their static flags cleared.
- Lighting (Quest): Room_Static and Window_Glass are static (GI, batching, probes; opaque parts also occlude), with:
  - Mixed sun with no shadows
  - Trilight ambient
  - `Data/Lighting/LampRoom.lighting`: Baked Indirect, Progressive GPU, 12 texels/m, 1024 max, non-directional, compressed, no auto-generate
  - 25 light probes
  - One baked box-projected reflection probe (128 px, no HDR)
- No bake runs inside BuildAll. Bake on demand with `LampRoomSceneBuilder.Bake()`.
- It adds `CaptureViews/CaptureView_LampRoom` (spawn eye, looking at the lens).
- It adds the scene to the build list. `SceneBuilder.UpdateBuildList` rewrites the list afterwards anyway.

## Tests
EditMode:
- `LensRotationTests`: Defaults_8DegPerSecond_Crank12_Stopped, Speed_IsCappedAtComfortLimit, Spinning_NoEase_TurnsAtFullSpeed_CrankFollowsWithRatio, StartWithEase_ReachesFullSpeedAfterEaseTime_ExactDistance, StepPastEaseEnd_SplitsRampAndCruise, StopWithEase_SlowsToRest_ThenInactive, SetSpinningImmediate_SkipsEase, Angles_StayWrappedIn0To360_OverLongSessions, ZeroOrNegativeDelta_DoesNothing, Step_DoesNotAllocate
- `DoorHingeTests`: Defaults_ClosedAtZero_OpenAngleMinus100_120DegPerSecond, Open_MovesAtMaxSpeed_StopsAtTarget, Close_ReturnsToZero, Toggle_MidSwing_ReversesFromCurrentAngle, OpenAngle_IsClampedTo180_SpeedZeroIsInstant, Step_DoesNotAllocate
- `BeaconRampTests`: RampShorterThan2s_IsRaisedTo2s, LightUp_TakesRampSeconds_Monotonic, HitchFrame_CannotJumpToFull, StartLit_IsFullAndSettled_SetDark_RampsDown, Step_DoesNotAllocate
- `SceneHistoryTests`: New_HasNoCurrentNoPrevious, Entered_RemembersOldCurrentAsReturnTarget, Returned_ClearsReturnTarget, ReloadingCurrent_KeepsReturnTarget, Adopt_SetsCurrentWithoutReturnTarget
- `PlayerSpawnAnchorTests`: SetAndClear_RaiseChanged_ClearOnlyByOwner, Facing_WithoutLookAt_IsOwnRotation
- `RigPoseMathSpawnTests`: SpawnPose_RaisesByEyeHeight_KeepsYawOnly

PlayMode:
- `GameFlowTests`: Load_SceneNotInBuildList_StaysAndClearsView, ReturnToPrevious_WithoutPrevious_WarnsAndDoesNothing, EnterLampRoom_LoadsBehindFade_RegistersSpawn, EnterLampRoomFromContentScene_ThenReturn_RestoresPreviousBehindFade, RequestWhileBusy_IsIgnoredWithWarning. The two scene tests `Assert.Ignore` when LampRoom or RowingPool is not in the build list. They assert that every Unity load and unload happened at fader alpha 1.
- `RigFollowerSpawnTests`: SpawnRegisteredWhileBlack_PlacesAndRecentersAtOnce, SpawnRegisteredInView_MovesOnlyBehindFade, SpawnHeldEveryFrame_NoFurtherRecenters, SpawnClearedWhileBlack_ReleasesSpot
- `LampRoomDriversTests`: Lens_TurnsAboutVertical_CrankFollows_StopsOnBeaconDark, Door_ToggleSwingsToOpenAngle_AboutVertical, BeaconLight_RampsOnChannel_DisabledWhenDark

## Assumptions and risks
- **Prefab:** `LampRoom_Interior.prefab` keeps the vendor hierarchy, with Beacon under Lens_Pivot and Crank_Pivot not under Lens_Pivot. MusicBox socket is named `MusicBox_Socket`.
- **Glass materials:** the lens glass is transparent, which costs overdraw on Quest. The vendor suggests an opaque LR_LensGlass plus the reflection probe if frame time is short.
- **Round-trip test:** it loads the RowingPool scene without the Persistent scene. If RowingPool logs errors without the rig, that test fails on LogAssert. In that case use LampRoom-only coverage or `LogAssert.ignoreFailingMessages` in that test.
- **Lint rule CS040 (RIG_WRITERS):** it should still pass, because only RigFollower writes the rig.

## Docs to update (not staged)
- **07-comfort "Recenter and height":** add occasion (d), arrival at a scene spawn point, under the scene fade.
- **08-architecture:**
  - Scenes table: add `LampRoom`.
  - Modules table: add LampRoom (Core).
  - Event assets: `BeaconLit`, `ReturnSceneRequested`.
  - Anchors: `PlayerSpawnAnchor`.
  - Test seams: `GameFlow.EnterLampRoom/ReturnToPrevious`, `RigFollower.PlacedSpawn`, `LampRoomLens.Rotation`, `LampRoomDoor.Hinge`.
- **03-content:** the lamp room is its own scene.
- **Decision log:** 2026-12-12.

## Open questions
1. **Eye height in the lamp room.** The game is seated, and the recenter puts the head at the spawn eye point. I used a virtual 1.6 m (standing). Is 1.2 m (seated) or the real tracked height wanted instead?
2. **Initial state.** The lens spins and the beacon is lit on scene open (vendor look). Should the room start dark until a Story-phase `BeaconLit(true)` (2 s ramp, eased spin-up)?
3. **Returning to RowingPool reloads it from scratch.** The boat is back at the scene start, not at the dock. Do we need a dock return spawn or saved boat pose?
4. **Exit trigger.** Nothing raises `ReturnSceneRequested` yet. What should leave the lamp room? (A hatch or stairs, as an interaction later.)
5. **Fade length.** It is 0.2 s (in-chapter). If entering the lamp room counts as the chapter end, 07-comfort asks for 0.5 s, which would need a per-request fade duration in ScreenFader/GameFlow.
6. **Door open angle sign.** -100° is the vendor default; it needs checking on the model so the door swings out to the balcony.
7. **Bake.** Run `LampRoomSceneBuilder.Bake()` now, or only after textures are final?

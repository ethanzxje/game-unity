# Architecture (always on for code)

Scope now: the Foundation (rowing + water). Puzzle modules are added in the Gameplay phase. Unity 6 LTS (exact
version pinned at project setup), URP, OpenXR + Meta XR SDK, Input System, Test Framework.

## Conventions

- Logic in plain C# classes with EditMode tests; MonoBehaviours are thin bridges (read input → call logic → apply).
- Systems talk through ScriptableObject event channels (`MyVrGame.Core.Events`), assets in `Assets/_Game/Data/Events`.
- One asmdef per module under `Assets/_Game/Scripts/<Module>/`; dependencies point to `Core`.
- Only `GameFlow` loads/unloads scenes, always behind the `ScreenFader`.
- Controllers are read only through `InputGateway` (module Controls; `INPUT_GATEWAY` set in the profile at project setup).
- Only `RigFollower` writes the camera rig transform (`RIG_WRITERS`); `LocomotionDriver` is not used (no stick locomotion).
- Scenes, prefabs and data assets are built by idempotent builders in `Assets/_Game/Editor/Builders`.
- Physics in `FixedUpdate` with `fixedDeltaTime` = 1/72 s; boat, paddle and hands use interpolation.
- Zero allocations per frame: preallocated buffers, no LINQ, no per-frame strings.

## Modules

| Module | Owns | Depends on | Events raised / listened |
|---|---|---|---|
| Core | event channels, `ScreenFader`, `GameFlow`, save, settings, pause on focus loss | — | raises `PauseChanged`, `FadeRequested`, `SettingsChanged` |
| Controls | `InputGateway` (controller poses, grip/trigger, haptics out) | Core | listens `HapticRequested` |
| Water | `WaveSet` (SO), `WaveSampler` (height, normal, orbital velocity at x, z, t), `CurrentField` (velocity at x, z), `WaterSurfaceApplier` (pushes the same WaveSet into the material) | Core | — |
| Boat | `HullForces` (plain C#: buoyancy + drag from the hull proxy), `BoatBody` (rigidbody bridge), `BoatLimits` (comfort safety net), `RigFollower` (rig follows boat position + yaw, motion setting) | Core, Water | raises `BoatCollided(impulse)`; listens `SettingsChanged` |
| Paddle | `BladeForces` (plain C#: drag + lift per blade sample), `PaddleBody`, `PaddleGrip` (two-hand joints, reaction on the seat), `PaddleFeedback` (haptic bite/drag, ripple and drip spawns) | Core, Controls, Water, Boat | raises `BladeEnteredWater(side, speed)`, `StrokeCompleted(side, impulse)`, `HapticRequested` |
| Comfort | vignette, recenter, first-launch comfort panel values | Core, Boat | listens `SettingsChanged` |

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

| Scene | Built by | Contents | Loaded when |
|---|---|---|---|
| `Persistent` | SceneBuilder | XR rig, fader, audio listener, game flow, settings | always (first in the build list) |
| `RowingPool` | SceneBuilder | flat-water test lagoon 100 × 100 m, a current lane, buoys, a rock wall, a few floating crates; fixed capture cameras | Foundation spike (paddle + water) |
| `Sandbox` | SceneBuilder | karst lagoon + channel + cave mouth in base art | after the rowing check |

## Save data

Versioned JSON (`version: 1`) in `Application.persistentDataPath/settings.json`. Foundation saves settings only:
comfort (boat motion, vignette, paddling mode), quality tier, audio volumes. Written on change, atomically (temp file
+ rename). Game progress (lanterns lit) is added in the Gameplay phase with a migration rule.

## Test seams

| Feature | Seam (public member used by scenarios) |
|---|---|
| Waves / parity | `WaveSampler.Sample(x, z, t)` vs the shader formula at fixed points |
| Current | `CurrentField.VelocityAt(x, z)` |
| Hull | `HullForces.Compute(pose, velocity, sampler, t, results)` |
| Blade | `BladeForces.Compute(bladePose, bladeVelocity, sampler, current, results)` |
| Stroke without a headset | `PaddleGrip.DriveHands(leftPose, rightPose)` fed by a synthetic stroke pattern (`StrokeScript`: side, rate, depth, power) |
| Boat state | `BoatBody.Speed`, `BoatBody.YawRate`, `BoatBody.Pose` |
| Rig comfort | `RigFollower.CameraPitchRoll` (must be 0 with motion setting None) |

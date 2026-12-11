# Gameplay

Every behavior that matters has a number (with unit) — those numbers become the acceptance tests.
Status: Foundation — only the core action (paddling) is written; the loop and puzzle mechanics follow in the
Gameplay phase.

## Core loop in detail

To be written in the Gameplay phase (sketch in `01-concept.md`).

## Mechanics

### Paddling (core action)

- **Player action:** seated in the boat, the player grips the single-blade paddle shaft with both controllers (grip
  button) wherever the hands close on it; the paddle is a physics object held by two hand joints (skill `vr-hands`).
  Dip on one side and pull back = forward + turn away from that side; push forward = brake / reverse; hold the blade
  still in the water = brake and pivot; wide sweep = turn on the spot. Releasing both grips leaves the paddle in a
  gunwale holder (snaps within 0.3 m) or floating, tethered to the boat.
- **Rules:**
  1. Closed system (kit `boat-physics`): only the water pushes the boat; blade forces act on the paddle at 3 sample
     points per blade; the hand drive's reaction is applied to the seat.
  2. Blade force from the blade's velocity relative to the water (minus current and orbital velocity), drag + lift,
     scaled by submerged fraction. No canned thrust on the hull.
  3. Hull: buoyancy + drag from a low-poly hull proxy over the shared `WaveSampler`; currents from `CurrentField`.
  4. Comfort limits (`07-comfort.md`) are reached by tuning drag; `BoatLimits` only clamps as a safety net and logs
     when it does.
- **Numbers:**

| Parameter | Value | Unit | Why / source |
|---|---|---|---|
| Boat length / beam | 3.0 / 0.85 | m | small canoe-like boat, concept |
| Boat mass (hull) + player | 40 + 75 | kg | starting point (inference) |
| Draft at rest | 0.10–0.14 | m | follows from mass and hull; test band |
| At rest on the lagoon waves (no strokes): peak speed · peak yaw rate · net drift over 10 s | ≤ 0.05 · ≤ 2 · ≤ 0.02 | m/s · °/s · m/s | the hull follows the wave orbital motion and that yaw reaches the camera (only pitch/roll/heave are locked): kept small by capping the long wave components (decision log 2026-12-11) |
| Paddle length / blade area | 1.45 / 0.08 | m / m² | single-blade canoe paddle, starting point (inference) |
| Speed gain per full stroke (from rest, normal effort) | 0.5–0.7 | m/s | concept feel target |
| Cruise speed at 40 strokes/min alternating sides | 1.2–1.8 | m/s | concept, plateaued after ≤ 8 strokes |
| Terminal speed, hardest strokes | ≤ 2.5 | m/s | comfort limit |
| Coast-down: 1.5 m/s → 0.75 m/s | 2.5–4 | s | concept glide |
| Coast-down: 1.5 m/s → 0.1 m/s | 8–12 | s | concept glide (one definition, decision log 2026-12-11) |
| Turn per one-side stroke at cruise | 15–25 | ° | concept |
| Yaw rate, alternating strokes | \|yaw\| ≤ 3 | °/s average | straight line holdable |
| Pivot turn (sweep strokes) | 20–30 | °/s | ≤ comfort cap 30 °/s |
| Boat roll from paddling (reaction on the seat + blade) | ≤ 2 | ° | concept / comfort; physical roll, the camera gets none by default |
| Stability (recovery test, external 10° impulse only) | upright within 3 s; no capsize from any paddling | s | capsizing is not a v1 feature |
| Feedback latency: blade crosses the surface → ripple, haptic and sound start | ≤ 2 frames (28 ms) | ms | "immediate response"; measured by frame index in the scenario log |
| Involuntary paddle releases on the 60 s hard-stroke route | 0 | count | grip release at 300 mm (`07-comfort.md`) must not trigger from blade load |
| Closed-system check | blade out of water, hands pushing | Δspeed ≈ 0 (< 0.02 m/s) | kit `boat-physics` |

- **Feedback:** see the feedback matrix.
- **Fail states and recovery:** none — the boat cannot capsize; if the paddle is lost it returns to the holder after
  5 s out of reach; collisions are soft (≤ 3 m/s² deceleration).
- **Test seam:** `PaddleGrip.DriveHands(left, right)` fed by `StrokeScript` — scripted Play mode scenarios print speed,
  yaw rate, roll, coast-down time (`08-architecture.md`). Stroke definitions (starting point, inference):

| Stroke | Hand travel (lower hand) | Peak blade speed | Duration (catch → exit) | Blade depth | Recovery |
|---|---|---|---|---|---|
| Normal | 0.7 m | 1.2 m/s | 1.0 s | 0.25 m | 0.5 s (→ 40 strokes/min) |
| Hard | 0.9 m | 2.5 m/s | 0.7 s | 0.30 m | 0.3 s (→ 60 strokes/min) |
| Sweep | 1.2 m arc | 1.2 m/s | 1.2 s | 0.20 m | 0.5 s |

| Scenario | Pass band |
|---|---|
| 1 normal stroke from rest | +0.5–0.7 m/s |
| Normal, alternating sides, 60 s | speed in 1.2–1.8 m/s after ≤ 8 strokes; mean \|yaw\| ≤ 3 °/s |
| Hard, alternating sides, 60 s | terminal ≤ 2.5 m/s; 0 involuntary releases; roll ≤ 2° |
| Normal, one side only, 10 strokes | 15–25° per stroke |
| Sweep, one side | 20–30 °/s |
| Stop at 1.5 m/s | 50 % in 2.5–4 s; 0.1 m/s in 8–12 s |
| Blade out of water, hands pushing | Δspeed < 0.02 m/s |

## Controls and interactions

| Action | Controllers | Hands (if supported) | Notes (dominant hand, seated) |
|---|---|---|---|
| Grip paddle | grip button on each controller near the shaft | later (v1: controllers only) | either hand on top; swaps naturally when switching sides |
| Paddle | move the paddle physically | — | no button |
| Release paddle to holder | release both grips near the gunwale | — | snaps within 0.3 m |
| Recenter | Meta system recenter (long press, handled through the OVR recenter event) or the menu item "Recenter" | — | behind a 0.2 s fade (`07-comfort.md`) |
| Pause / menu | menu button | — | |
| Assisted paddling (option, one arm) | one controller: trigger = stroke on the side the controller points to (left/right of the boat axis) | — | Should item, accessibility |

## Progression and economy

Gameplay phase.

## Feedback matrix (game feel)

| Player action / event | Visual | Audio | Haptic (amp, ms) | Status |
|---|---|---|---|---|
| Blade enters water | ring ripple + small splash scaled by entry speed | dip "plunk" (3 variations) | 0.4–0.8 amp, 40 ms, both hands | built (placeholder sound) |
| Blade pulling | swirl behind the blade, drip trail | low water rush, pitch with blade speed | continuous 0.1–0.4 amp ∝ blade force | built: swirl = ripple every 0.5 s of pull, rush volume ∝ force (pitch not yet) |
| Blade leaves water | drips falling from the blade for 1 s | drips | 0.15 amp, 20 ms | built (placeholder sound) |
| Boat moving > 1 m/s | small V wake | hull water lap | — | wake built (ripple pairs at the stern); lap sound in base audio |
| Boat hits rock / wall | small splash, boat bumps back softly | wood knock (by impulse) | 0.6–1.0 amp, 80 ms ∝ impulse | planned |
| Paddle hits boat | — | wood tap | 0.3 amp, 30 ms | planned |
| Enter a current | leaves and foam start moving past | water flow louder | — | planned |

## Tuning table

Values tuned in the Foundation feel check live in a `BoatTuning` / `PaddleTuning` ScriptableObject; the table records
the current value and the reason when they change.

Assets: `Assets/_Game/Data/Tuning/BoatTuning.asset` and `PaddleTuning.asset` (version 1 each; the class defaults are
the tuned values, `BoatBuilder` rewrites the asset when `CurrentVersion` changes — never edited by hand). Evidence:
`BoatBuilder.RunScenarios("")` (preview scene, 1/72 s) and `PaddlingScenarioTests` (PlayMode), 2026-12-11.

**BoatTuning**

| Value | Current | Reason |
|---|---|---|
| mass | 115 kg | hull 40 + player 75 (Numbers table); gives draft 0.117 m |
| centerOfMass (hull frame) | (0, 0.05, 0) m | seated player low in the hull; roll from paddling ≤ 2° |
| inertia pitch / yaw / roll | 50 / 60 / 10 kg·m² | incl. added water inertia; yaw value sets 15–25° per one-side stroke together with the yaw damping |
| waterDensity / gravity | 1000 kg/m³ / 9.81 m/s² | fresh water |
| dragLinear sway / heave / surge | 35 / 500 / 15.3 N·s/m³ (per wetted m²) | surge: coast 1.5 → 0.1 m/s in 8–12 s (long tail); sway: the hull tracks instead of sliding sideways; heave: settles without bobbing |
| dragQuadratic surge | 0.4 N·s²/m⁴ (sway, heave 0) | caps hard paddling (max 1.82 m/s ≤ 2.5) and gives 50 % in 2.5–4 s |
| angularLinear pitch / yaw / roll | 300 / 0 / 300 N·m·s/rad | radiation-style damping: upright 1.75 s after a 10° push; yaw has no linear term so slow turns are not held back |
| angularQuadratic yaw | 450 N·m·s²/rad² | pivot 20–30 °/s and peak yaw < 30 °/s without the limiter (0 clamps) |
| referenceWettedArea | 1.77 m² | wetted area at rest; scales the angular damping when the hull lifts |
| maxSpeed / maxYawRateDegrees | 2.5 m/s / 30 °/s | `BoatLimits` safety net = `07-comfort.md` limits; 0 clamps in every scenario |
| bumperEngageDeceleration | 2.2 m/s² | braking starts when stopping in the remaining gap needs this: 1.42 m before the wall at 2.5 m/s |
| bumperMaxDeceleration | 2.8 m/s² | + hull drag stays under the 3 m/s² limit (measured peak step 2.93) |
| bumperSkin | 0.05 m | gap left when the bumper has stopped the boat |
| bumperMinClosingSpeed | 0.08 m/s | below it the contact itself finishes the stop (slow approaches still touch) |

**PaddleTuning**

| Value | Current | Reason |
|---|---|---|
| length / bladeLength / bladeWidth | 1.45 / 0.45 / 0.18 m | Numbers table: 1.45 m paddle, 0.08 m² blade |
| mass / centerOfMassY | 0.5 kg / 0.62 m from the tip | light wooden paddle; balance point toward the blade |
| inertia x / y (shaft) / z | 0.09 / 0.02 / 0.09 kg·m² | shaft-axis value raised for a stable roll drive at 1/72 s |
| gripMinY | 0.5 m from the tip | hands stay off the blade |
| normalCoefficient / tangentCoefficient | 1.85 / 0.02 | effective blade normal force (incl. unsteady flow): +0.63 m/s per normal stroke; edge-on slicing nearly free |
| bladeForceCap | 115 N | blade ventilates: keeps the hard stroke under the speed and acceleration limits |
| implicitBladeDrive | on | blade force as implicit drives: stable for a 0.5 kg paddle at 1/72 s (72 vs 144 Hz agree within 10 %) |
| handSpring / handDamper / handMaxForce | 20000 N/m / 100 N·s/m / 1500 N | hand separation 39 mm normal, 66 mm hard: 0 involuntary releases (limit 300 mm) |
| rollFrequency / rollDampingRatio / rollMaxTorque | 100 rad/s / 1 / 15 N·m | blade angle follows the wrists without ringing |
| ghostSeparation / releaseSeparation | 0.03 / 0.3 m | `07-comfort.md` |
| grabRadius | 0.12 m | a hand closes on the shaft within reach of the grip |
| solverIterations / velocity iterations | 12 / 4 | joint stiffness of the hand joints |

**Measured (flat water, scripted strokes of the stroke table)**

| Scenario | Band | Measured |
|---|---|---|
| Rest: draft / drift / spin | 0.10–0.14 m / ≤ 0.005 m/s / ≤ 0.05 °/s | 0.117 m / 0.000 / 0.000 |
| 1 normal stroke from rest | +0.5–0.7 m/s | 0.634 m/s (accel 0.90 m/s², roll 0.37°) |
| Normal, alternating, 60 s | 1.2–1.8 m/s after ≤ 8 strokes; net yaw ≤ 3 °/s | cycle means 1.450–1.456 m/s; net yaw 0.08 °/s; peak 1.63 m/s; mean \|yaw\| within the stroke 9.7 °/s (the bow swings each stroke and comes back) |
| Hard, alternating, 60 s | ≤ 2.5 m/s; 0 releases; roll ≤ 2° | peak 1.82 m/s; 0 releases (66 mm); roll 0.71°; accel 1.10 m/s² |
| Normal, one side, 10 strokes | 15–25° per stroke | 18.7° (roll 1.41°) |
| Sweep, one side | 20–30 °/s | 21.9 °/s (peak 28.4 °/s) |
| Stop at 1.5 m/s | 50 % in 2.5–4 s; 0.1 m/s in 8–12 s | 2.86 s; 11.33 s; monotonic |
| Blade out of water, hands pushing | Δspeed < 0.02 m/s | 0.016 m/s |
| Stability, 10° push | upright ≤ 3 s | 1.75 s |
| Rock wall at 2.5 m/s | ≤ 3 m/s² | 2.40 m/s² over 0.1 s; 2.93 m/s² worst single step; stops 0.05 m before the wall; yaw 0.00 °/s |
| Current only (0.6 m/s lane edge) | yaw ≤ 10 °/s | 2.53 °/s; drift 0.28 m/s |
| Limiter clamps, all scenarios | 0 | 0 |
| Physics cost / GC | ≤ 1.0 ms per step; 0 B | 0.081 ms (Editor, Linux PC — Quest value pending); 0 B over 600 steps |

**PaddleFeedback** (`PaddleFeedbackSettings` on the BoatRig paddle, `PaddleFeedbackBuilder`; logic `PaddleFeedbackLogic`)

| Value | Current | Reason |
|---|---|---|
| entry speed → feedback | 0.3 → 2.0 m/s mapped to haptic 0.4 → 0.8 amp, 40 ms; splash 4 → 12 particles; plunk volume 0.5 → 1 | Feedback matrix; normal strokes enter at ~1 m/s |
| pull haptic | 0.1 → 0.4 amp ∝ blade force up to 120 N (none below 5 N), 30 ms requests | Feedback matrix; blade force cap 115 N (PaddleTuning) |
| exit haptic · drips | 0.15 amp, 20 ms · 12 particles/s for 1 s, drip sound every 0.25 s | Feedback matrix |
| ripples | 2 per entry (second ring 0.55× size and speed), 1 per 0.5 s of pull; start 0.15 m, grow 0.45 m/s, life 1.5 s; pool 64 (Medium) | 09-performance.md spawn budget, 04-art-direction.md "ripples fade in 1.5 s" |
| wake | above 1 m/s a ripple pair at the stern quarters every 0.35 s, strength 0.35 → 0.8 up to 2.5 m/s | Feedback matrix "small V wake" |
| audio DSP buffer | 256 samples (5.3 ms at 48 kHz) | latency ≤ 28 ms: 1024 would take 21 ms alone |
| latency | entry haptic (both held hands), 2 ripples and the plunk start in the physics step that sees the crossing (0 steps; `PaddleFeedbackLatencyTests`); output in that frame's LateUpdate / render / audio mix | ≤ 2 frames (28 ms) |


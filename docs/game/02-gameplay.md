# Gameplay

Every behavior that matters has a number (with unit) — those numbers become the acceptance tests.
Status: Foundation — only the core action (paddling) is written; the loop and puzzle mechanics follow in the
Gameplay phase.

## Core loop in detail

To be written in the Gameplay phase (sketch in `01-concept.md`).

## Mechanics

### Rowing (core action)

Decision log 2026-12-12: two oars pinned in oarlocks replace the single-blade paddle. The only player action is rowing.

- **Player action:** seated on the rowing thwart **facing the bow**, the player holds the two oar handles — left hand
  = left oar, right hand = right oar, **always held, no button**. Each oar sits in an oarlock on its gunwale
  (`RowBoat_Quest3` pivots `Oar_L` / `Oar_R`) and can never leave it: it only swings (sweep, about the pin) and tilts
  (lift, blade up / down). **Push rowing:** push the handles toward the bow with the blades in the water = forward;
  lower the hands to lift the blades, bring the handles back, raise the hands to drop the blades in = recovery.
  One oar only = turn away from that side; push one + pull the other = pivot on the spot; pull both with blades in =
  brake / reverse.
- **Rules:**
  1. Closed system (kit `boat-physics`): only the water pushes the boat. Blade forces act on each oar at 3 sample
     points per blade; the oarlock pin (a joint to the boat) carries them into the hull; the hand drive's reaction
     goes to the boat at the seat. Hands pushing with blades in the air move nothing.
  2. Blade force from the blade's velocity relative to the water (minus current and orbital velocity), drag + lift,
     scaled by submerged fraction (shared `BladeForces`). No canned thrust on the hull.
  3. Oar = rigid body on a pin joint: position locked at the oarlock, roll locked (no feathering in v1, blade
     vertical), sweep and lift free inside limits. A hand pulls its handle point toward the tracked hand with a capped
     spring; the handle stays on its sphere around the pin, so a hand off that sphere only shows a ghost hand — the
     oar never comes loose.
  4. Hull: buoyancy + drag from the model's hull proxy (`Rowboat_HullProxy`, 3.3 × 1.4 m) over the shared
     `WaveSampler`; currents from `CurrentField`. The visual is the unscaled `RowBoat_Quest3` with its oars visible.
  5. Comfort limits (`07-comfort.md`) are reached by tuning drag; `BoatLimits` only clamps as a safety net.
- **Numbers** (boat feel targets kept from the concept; geometry from the model; "start" = starting point to tune):

| Parameter | Value | Unit | Why / source |
|---|---|---|---|
| Boat length / beam | 3.3 / 1.4 | m | user's model unscaled (decision log 2026-12-12) |
| Boat mass (hull) + player | 80 + 75 | kg | start (small wooden rowboat) |
| Draft at rest | measured, band ±0.02 m around it | m | follows from mass and hull proxy |
| At rest on the lagoon waves: peak speed · peak yaw rate · net drift over 10 s | ≤ 0.05 · ≤ 2 · ≤ 0.02 | m/s · °/s · m/s | unchanged (decision log 2026-12-11) |
| Oar length / oarlock position | 2.2 / model pivots (±0.66 m off the centreline) | m | `RowBoat_Quest3` |
| Oar inboard (pin → hand grip) / outboard (pin → blade tip) / blade | 0.40 / 1.73 / 0.45 × 0.155 (0.07 m²) | m | as built (`OarTuning`, decision log 2026-12-12 "oar geometry as built"): the model's oar slid 0.37 m outboard, handles 0.52 m apart at sweep 0; was 0.62 m at the start. Blade centre 1.505 m from the pin → gearing blade : hand = 3.76 |
| Sweep limit / lift limit | ±60 from athwartships / −32 (blade deep) … +12 (blade high) | ° | as built (`OarTuning`; was −25 … +35 at the start): −27.7° puts the blade centre 0.2 m under water from the 0.5 m pin height, −11.7° carries the tip 0.15 m clear; the oar cannot swing into the hull |
| Seat (eyes) relative to the oarlocks | 0.35 aft of the pins, eye 0.9 above water | m | handles at the chest at the catch of a push stroke |
| Speed gain per full double stroke (from rest, normal effort) | 0.5–0.7 | m/s | concept feel target |
| Cruise speed at 30 double strokes/min | 1.2–1.8 | m/s | concept, plateaued after ≤ 8 strokes |
| Terminal speed, hardest strokes | ≤ 2.5 | m/s | comfort limit |
| Coast-down: 1.5 → 0.75 m/s / 1.5 → 0.1 m/s | 2.5–4 / 8–12 | s | concept glide |
| Turn per one-oar stroke at cruise | 15–25 | ° | concept |
| Yaw rate, both oars together | net ≤ 3 | °/s | straight line holdable |
| Pivot turn (one push, one pull) | 20–30 | °/s | ≤ comfort cap 30 °/s |
| Boat roll from rowing | ≤ 2 | ° | comfort; physical roll, the camera gets none by default |
| Stability (external 10° impulse only) | upright within 3 s; no capsize from rowing | s | capsizing is not a v1 feature |
| Oar pin drift from the oarlock (hard rowing 60 s) | ≤ 5 | mm | "the oar never leaves its oarlock" |
| Hand → handle separation, normal / hard rowing | ≤ 30 (ghost limit) / ≤ 60 | mm | `07-comfort.md` ghost hand at 30 mm |
| Feedback latency: blade crosses the surface → ripple, haptic, sound | ≤ 2 frames (28 ms) | ms | unchanged |
| Closed-system check | blades out of water, hands pushing | Δspeed < 0.02 m/s | kit `boat-physics` |

- **Feedback:** see the feedback matrix (per blade; haptic on the hand of that oar).
- **Fail states and recovery:** none — the boat cannot capsize, the oars cannot be lost; collisions are soft
  (≤ 3 m/s² deceleration).
- **Test seam:** `OarRig.DriveHands(left, right)` fed by `RowingScript` — scripted scenarios print speed, yaw rate,
  roll, coast-down, pin drift and hand separation. Stroke definitions (start):

| Stroke | Handle travel (push) | Peak blade speed | Drive / recovery | Blade depth | Rate |
|---|---|---|---|---|---|
| Normal | 0.55 m both handles | 1.3 m/s | 1.0 s / 1.0 s | 0.2 m | 30 /min |
| Hard | 0.65 m both | 2.2 m/s | 0.7 s / 0.6 s | 0.25 m | 46 /min |
| One-oar turn | 0.55 m one handle, other blade out | 1.3 m/s | 1.0 s / 1.0 s | 0.2 m | 30 /min |
| Pivot | one push, one pull (0.45 m each) | 1.0 m/s | 1.0 s / 1.0 s | 0.2 m | 30 /min |

How to read the stroke table (`RowingScript`, tests `RowingScriptTests`):
- **Peak blade speed** = speed of the blade centre across its face (the sweep direction) through the water. The
  catch also slides the blade edge-on along the shaft while it drops in (up to ~1.4 m/s for 0.15 s); that is not
  stroke speed.
- **Handle travel** = the most the handle moves (catch → finish, straight line). On a moving boat the water streaming
  past is added to the sweep and the drive ends when the travel is used (at 1.5 m/s: 0.54 m in 0.69 s). From rest the
  drive is time-limited: the blade goes 1.3 m/s × (1.0 s − one 0.15 s ramp) = 1.1 m, which at the as-built gearing
  (grip 0.40 m, blade centre 1.505 m from the pin) is **0.31 m of handle travel (0.30 m toward the bow)** for a
  normal stroke.
- **Rate** is exact: at 72 Hz a normal stroke is 144 fixed steps, every stroke.

| Scenario | Pass band |
|---|---|
| Rest (flat water) | draft in band; drift ≤ 0.005 m/s; spin ≤ 0.05 °/s |
| 1 normal double stroke from rest | +0.5–0.7 m/s |
| Normal, 60 s | 1.2–1.8 m/s after ≤ 8 strokes; net yaw ≤ 3 °/s; separation ≤ 30 mm |
| Hard, 60 s | terminal ≤ 2.5 m/s; roll ≤ 2°; pin drift ≤ 5 mm; separation ≤ 60 mm |
| One-oar turn, 10 strokes | 15–25° per stroke |
| Pivot | 20–30 °/s |
| Stop at 1.5 m/s | 50 % in 2.5–4 s; 0.1 m/s in 8–12 s |
| Blades out of water, hands pushing | Δspeed < 0.02 m/s |
| Stability, 10° push | upright ≤ 3 s |

## Controls and interactions

| Action | Controllers | Hands (if supported) | Notes (dominant hand, seated) |
|---|---|---|---|
| Hold the oars | nothing: left hand = left oar handle, right hand = right oar handle, always held | later (v1: controllers only) | oars pinned in their oarlocks, never lost |
| Row | push the handles toward the bow with the blades in (forward); lower hands = blades up; one oar = turn; push one / pull the other = pivot | — | no button |
| Recenter | Meta system recenter (long press, handled through the OVR recenter event) or the menu item "Recenter" | — | behind a 0.2 s fade (`07-comfort.md`) |
| Pause / menu | menu button | — | |
| Assisted rowing (option, one arm) | one controller: trigger = a stroke of the oar on the side the controller points to | — | Should item, accessibility |

## Progression and economy

Gameplay phase.

## Feedback matrix (game feel)

| Player action / event | Visual | Audio | Haptic (amp, ms) | Status |
|---|---|---|---|---|
| Blade enters water | ring ripple + small splash scaled by entry speed | dip "plunk" (3 variations) | 0.4–0.8 amp, 40 ms, the hand of that oar | built (placeholder sound) |
| Blade pulling | swirl behind the blade, drip trail | low water rush, pitch with blade speed | continuous 0.1–0.4 amp ∝ blade force | built: swirl = ripple every 0.5 s of pull, rush volume ∝ force (pitch not yet) |
| Blade leaves water | drips falling from the blade for 1 s | drips | 0.15 amp, 20 ms | built (placeholder sound) |
| Boat moving > 1 m/s | small V wake | hull water lap | — | wake built (ripple pairs at the stern); lap sound in base audio |
| Boat hits rock / wall | small splash, boat bumps back softly | wood knock (by impulse) | 0.6–1.0 amp, 80 ms ∝ impulse | planned |
| Paddle hits boat | — | wood tap | 0.3 amp, 30 ms | planned |
| Enter a current | leaves and foam start moving past | water flow louder | — | planned |

## Tuning table

Values tuned in the Foundation feel check live in a `BoatTuning` / `OarTuning` ScriptableObject; the table records
the current value and the reason when they change.

Assets: `Assets/_Game/Data/Tuning/BoatTuning.asset` (version 3) and `OarTuning.asset` (version 6); the class defaults
are the tuned values, `BoatBuilder` rewrites the asset when `CurrentVersion` changes — never edited by hand. Evidence:
`BoatBuilder.RunScenarios("")` (preview scene, 1/72 s, 105 rows, all in band) and `RowingScenarioTests`,
`EasyRowingTests`, `AlwaysHeldOarsTests` (PlayMode), 2026-12-12, Mac Editor. Headset feel is `[Windows]` / `[User]`
(roadmap) — the values below are tuned by numbers only.

**BoatTuning**

| Value | Current | Reason |
|---|---|---|
| mass | 155 kg | hull 80 + player 75 (Numbers table); draft 0.100 m with the two 2 kg oars |
| centerOfMass (hull frame) | (0, 0.05, −0.38) m | seated player low in the hull, at the thwart; roll from rowing ≤ 2° |
| inertia pitch / yaw / roll | 50 / 40 / 10 kg·m² | feel values, not the hull's real inertia. Yaw 40 (was 60): the boat answers the blades in ~0.13 s, so the pivot's mean rate while driving (band ≥ 20 °/s) sits close enough to its peak (cap 30 °/s); pitch / roll unchanged |
| waterDensity / gravity | 1000 kg/m³ / 9.81 m/s² | fresh water |
| dragLinear sway / heave / surge | 35 / 500 / 15.3 N·s/m³ (per wetted m²) | surge: coast 1.5 → 0.1 m/s in 8–12 s (long tail); sway: the hull tracks instead of sliding sideways; heave: settles without bobbing. Unchanged from the canoe: the coast-down bands still hold with 155 kg (2.81 s / 11.01 s) |
| dragQuadratic surge | 0.4 N·s²/m⁴ (sway, heave 0) | with the blade force cap: hard rowing peaks at 2.34 m/s ≤ 2.5 |
| angularLinear pitch / yaw / roll | 300 / 320 / 300 N·m·s/rad | pitch / roll: upright 0.58 s after a 10° push. Yaw 320 (was 0): two oars 2.1 m off the centreline turn the hull far harder than the paddle did; a linear law holds one-oar turns at 17° per stroke and the pivot at 21 °/s (peak 28.5), stops the turn within ~0.2 s of the blades leaving (no passive rotation) and keeps the hull quiet on waves and in the current lane |
| angularQuadratic yaw | 0 N·m·s²/rad² (was 450) | replaced by the linear term: with the quadratic law the one-oar turn (≤ 25°) and the pivot mean (≥ 20 °/s) could not both be in band |
| referenceWettedArea | 1.77 m² | wetted area at rest; scales the angular damping when the hull lifts |
| maxSpeed / maxYawRateDegrees | 2.5 m/s / 30 °/s | `BoatLimits` safety net = `07-comfort.md` limits; 0 clamps in every scenario |
| bumperEngageDeceleration | 2.2 m/s² | braking starts when stopping in the remaining gap needs this: 1.42 m before the wall at 2.5 m/s |
| bumperMaxDeceleration | 2.8 m/s² | + hull drag stays under the 3 m/s² limit (measured peak step 2.51) |
| bumperSkin | 0.05 m | gap left when the bumper has stopped the boat |
| bumperMinClosingSpeed | 0.08 m/s | below it the contact itself finishes the stop (slow approaches still touch) |

**OarTuning** (geometry: Numbers table)

| Value | Current | Reason |
|---|---|---|
| pin / inboard / outboard / blade | (±0.66, 0.497, −0.45) m / 0.40 / 1.73 / 0.45 × 0.155 m | as built (decision log "oar geometry as built") |
| sweep / lift limits | ±60° / −32 … +12° | Numbers table |
| mass / centerOfMassY / inertia x, y, z | 2 kg / 0.3 m outboard of the pin / 0.8, 0.05, 0.8 kg·m² | wooden oar; start values, pin drift and stability in band |
| normalCoefficient / tangentCoefficient | 1.25 / 0.02 | 1.25 (was 1.0; flat plate across the flow ≈ 1.2–1.3): +0.645 m/s per normal double stroke and cruise 1.28 m/s — with 1.0 the cruise was 1.15 m/s, under the 1.2 band; edge-on slicing nearly free |
| bladeForceCap | 115 N per blade | blade ventilates: hard rowing stays under the speed (2.34 m/s) and acceleration (1.27 m/s²) limits |
| implicitBladeDrive | on | blade force as implicit drives: stable for a 2 kg oar at 1/72 s (72 vs 144 Hz agree within 0.5 %) |
| handSpring / handDamper / handMaxForce | 30000 N/m / 400 N·s/m / 600 N | spring 30000 (was 20000): hand separation 23 mm normal (was 33 mm, over the 30 mm ghost limit), 35 mm hard. The separation is blade force × gearing 3.76 / spring + damper lag (damper / spring × handle speed) |
| maxHandleSpeed / limitMarginDegrees | 2 m/s / 1° | a hand that jumps swings the oar at a bounded speed; the drive does not lean on the joint stops |
| ghostSeparation | 0.03 m | `07-comfort.md` |
| restSweepDegrees / restLiftDegrees | 0° / −8° | untracked hand: oar athwartships, blade tip 0.26 m clear of the water |
| solverIterations / velocity iterations | 32 / 4 | 32 (was 16): at 16 the oarlock, hand and blade constraints were not converged — the same scenario gave 1.23 or 1.27 m/s cruise depending on the order the bodies were created in; at 32 the two orders agree within 0.4 % (64: no further change). Cost 0.14 ms per step (Editor) |
| Easy: assistDipSpeed / assistLiftSpeed / assistDepth / assistClearance / assistSmoothing | 0.05 m/s / 0.015 m/s / 0.15 m / 0.15 m / 0.05 s | blade drops in on a push, lifts on the way back |
| Easy: straightAssistDamping / Tolerance / Glide | 1500 N·m·s/rad / 0.5 / 0.5 | course held while both oars push: 0.2 °/s net yaw with hands 10 % unequal |
| Easy: assistWaterGrip · assistTopSpeed / assistTopSpeedFade | 0.85 · 2.4 m/s / 0.5 m/s | a relaxed push still bites at cruise speed. New: the grip fades from 1.9 m/s and is gone at 2.4 m/s, so full-length easy strokes top out at 2.19 m/s by the water alone (before: 2.51 m/s with the `BoatLimits` clamp working every stroke) |
| Easy: assistBladeScale / assistBrakeScale | 0.72 / 6.4 | × normalCoefficient = 0.9 / 8.0 as before: easy rowing kept as it was tuned when the blade coefficient went up |
| Easy: assistGlideDrag / assistEntryRamp | 0.65 / 0.1 s | longer glide between relaxed pushes; no jerk at the catch (acceleration ≤ 1.5 m/s²) |
| Easy: assistReverseGrip / assistReverseSpeed | 0.85 / 1.0 m/s | backing up 0.81 m/s, never over 1.0 |

**Measured — oarlock rowing** (`BoatBuilder.RunScenarios("")`, shipped tuning, flat water unless noted, 2026-12-12; the
stroke-table scenarios row Realistic)

| Scenario | Band | Measured |
|---|---|---|
| Rest: draft / drift / spin | 0.08–0.12 m / ≤ 0.005 m/s / ≤ 0.05 °/s | 0.100 m / 0.000 / 0.000 |
| Rest on the lagoon waves, 70 s | peak speed ≤ 0.05 m/s; peak yaw ≤ 2 °/s; net drift ≤ 0.02 m/s | 0.026 m/s; 1.47 °/s; 0.002 m/s |
| 1 normal double stroke from rest | +0.5–0.7 m/s | 0.645 m/s (accel 0.77 m/s², separation 21.7 mm) |
| Normal, 60 s | 1.2–1.8 m/s after ≤ 8 strokes; net yaw ≤ 3 °/s; separation ≤ 30 mm | cycle means 1.277–1.283 m/s; net yaw 0.00 °/s; peak 1.49 m/s; separation 23.0 mm; pin drift 0.30 mm |
| Hard, 60 s | ≤ 2.5 m/s; roll ≤ 2°; pin drift ≤ 5 mm; separation ≤ 60 mm | peak 2.34 m/s (mean 2.13); roll 0.18°; pin drift 0.66 mm; separation 34.7 mm; accel 1.27 m/s² |
| One-oar turn, 10 strokes | 15–25° per stroke | 17.2° (peak yaw 21.6 °/s, roll 0.38°, separation 23.5 mm) |
| Pivot | 20–30 °/s (mean while the blades drive); peak ≤ 30 °/s | 20.9 °/s; peak 28.5 °/s; whole-cycle mean 9.9 °/s; separation 21.0 mm |
| Stop at 1.5 m/s | 50 % in 2.5–4 s; 0.1 m/s in 8–12 s | 2.81 s; 11.01 s; monotonic |
| Blades out of water, hands pushing | Δspeed < 0.02 m/s | 0.008 m/s |
| Stability, 10° push | upright ≤ 3 s | 0.58 s |
| Rock wall at 2.5 m/s | ≤ 3 m/s² | 2.43 m/s² over 0.1 s; 2.51 m/s² worst single step; bumper 2.47 m/s²; yaw 0.01 °/s |
| Current only (0.6 m/s lane edge) | yaw ≤ 10 °/s | 0.67 °/s; drift 0.25 m/s |
| Timestep 72 vs 144 Hz, normal 20 s | speeds within 10 % | 0.5 % (1.281 vs 1.274 m/s) |
| Easy: one relaxed double push (0.4 m in 0.8 s) | +0.6–0.7 m/s | 0.673 m/s (accel 1.32 m/s²) |
| Easy: relaxed pushes 25 /min, 60 s, right hand 10 % short | ≥ 1.4 m/s after 8; ≤ 2.5 m/s; net yaw ≤ 3 °/s | min cycle 1.50 m/s; peak 1.78 m/s; 0.20 °/s |
| Easy: hardest pushes (0.6 m in 0.4 s), 40 s | ≤ 2.5 m/s; accel ≤ 1.5 m/s² | 2.03 m/s; 1.44 m/s² |
| Easy: full-length strokes (0.55 m in 1 s, 30 /min), 10 strokes | ≤ 2.5 m/s, 0 clamps | 2.19 m/s, 0 clamps (`EasyRowingTests`) |
| Easy: right hand alone, 6 pushes | 8–25° per push; yaw ≤ 30 °/s | 12.0°; peak 24.0 °/s |
| Easy: backing up (grip held), 12 pulls | 0.8–1.0 m/s astern; never ahead after 1 s | 0.81 m/s; max 0.99 m/s astern |
| Easy: brake from 1.6 m/s (grip held, hands still) | < 0.1 m/s in ≤ 4 s; ≤ 3 m/s² | 2.42 s; 2.02 m/s² |
| Limiter clamps, all scenarios | 0 | 0 |
| Physics cost / GC | ≤ 1.0 ms per step; 0 B | 0.139 ms (Editor, Mac — Quest value pending); 0 B over 600 steps |

The Easy rows have no design section of their own yet: their bands are the ones written in `RowingScenarios` /
`EasyRowingTests` (open point, `11-open-questions.md`).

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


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
| Blade enters water | ring ripple + small splash scaled by entry speed | dip "plunk" (3 variations) | 0.4–0.8 amp, 40 ms, both hands | planned |
| Blade pulling | swirl behind the blade, drip trail | low water rush, pitch with blade speed | continuous 0.1–0.4 amp ∝ blade force | planned |
| Blade leaves water | drips falling from the blade for 1 s | drips | 0.15 amp, 20 ms | planned |
| Boat moving > 1 m/s | small V wake | hull water lap | — | planned |
| Boat hits rock / wall | small splash, boat bumps back softly | wood knock (by impulse) | 0.6–1.0 amp, 80 ms ∝ impulse | planned |
| Paddle hits boat | — | wood tap | 0.3 amp, 30 ms | planned |
| Enter a current | leaves and foam start moving past | water flow louder | — | planned |

## Tuning table

Values tuned in the Foundation feel check live in a `BoatTuning` / `PaddleTuning` ScriptableObject; the table records
the current value and the reason when they change.

| Value | Current | Reason |
|---|---|---|
| (filled during tuning) | | |

# Comfort (always on — blocking rules)

Comfort rating aimed for: **Comfortable** (worst case Moderate in the cave chapter). Any change that crosses a limit
below needs a decision log row and a playtest comfort survey. Numbers marked "starting point" are tuned in the
Foundation feel check and playtests; they only get stricter without a decision row.

## Hard rules

- The game never moves or rotates the camera rig against the player's intent (no cutscene pulls, bobbing, shake,
  roll/pitch of the view).
- The player sits in the boat; the rig follows the boat's **position and yaw only**, rigidly: `RigFollower` copies the
  interpolated boat pose in `LateUpdate` (before rendering), no smoothing, no lag (test: rig yaw delta = boat yaw delta,
  position offset constant). The boat's physical pitch, roll
  and heave reach the camera only as far as the "Boat motion" setting allows (default: none).
- The boat moves only from the player's own strokes, hand actions (push off a wall, pull a rope) and **currents**.
  A current is visible before the boat enters it (flow lines, foam streaks, drifting leaves, and upright cues that read at eye height: reeds leaning with the flow on the lane edges, a bowed float-rope, white water at an upstream post or rock) and stays under the
  current limits below. No scripted force ever moves the boat.
- Scene changes, chapter transitions, loads and graphics quality tier switches happen behind a fade (durations below).
- Horizon stays level; acceleration is short (one stroke) or absent.
- The player can always pause, recenter and open comfort settings.
- On foot (`02-gameplay.md` 4b) the player does not walk (user 2026-12-12: no stick walking anywhere); the rig stands
  at the body (position + its fixed yaw); stepping between boat and dock happens behind the 0.2 s fade. The body never falls off a ledge.
- The lamp room (interior Ø 4.4 m, 1.3 m ring round the lens) starts on foot at the scene's fade (no extra fade): the same
  walking numbers and Low vignette apply; the head is never moved by the game except by the stick. During the memory, walking pauses and the player keeps full head tracking in the same room.

## Limits

| Parameter | Value | Unit | Why / source |
|---|---|---|---|
| Max boat speed (terminal, hardest paddling) | 2.5 | m/s | starting point; recreational canoe/kayak cruise ~1–2 m/s (kit `boat-physics` reference, inference); reached by drag tuning, enforced by a soft limiter only as a safety net |
| Cruise speed (steady normal paddling) | 1.2–1.8 | m/s | concept feel target |
| Max forward acceleration | 1.5 | m/s² | starting point: one strong stroke adds ≤ 0.7 m/s over ≥ 0.5 s; self-driven |
| Max yaw rate (boat) | 30 | °/s | When a player pivots at speed, increase hull yaw damping over the last 15% of the range. Preserve full response up to 25.5 °/s. |
| Current speed | ≤ 0.8 | m/s | starting point; slower than cruise so the player can always paddle out |
| Yaw rate caused by current alone | ≤ 10 | °/s | starting point; passive rotation is the most likely trigger of discomfort |
| Current gradient across the flow | ≤ 0.15 | (m/s)/m | ≈ 0.45 m/s over the 3 m boat ≈ ≤ 9 °/s yaw; test: boat held across a current edge, yaw ≤ 10 °/s |
| Current edge ramp (0 → full speed) | ≥ 5 | m | no speed step on entry |
| Current path curvature radius | ≥ 15 | m | |
| Collision deceleration (boat vs rock / wall at max speed) | ≤ 3 | m/s² | starting point; hull and walls have soft contact (bumper collider + damping), no instant stop |
| Camera pitch / roll from the boat | 0 (setting: 0 % / 12.5 %) | ° share | horizon locked by default; "subtle" passes 12.5 % of the boat's pitch/roll, never > 1° |
| Camera heave from the boat | 0 (setting: ≤ 0.015) | m | "subtle" passes half the heave up to this limit |
| Snap turn / smooth turn | not offered in v1 | — | the boat turns by paddling; recenter covers body rotation in the chair |
| Walk speed on foot (stick, full) | 1.4 | m/s | user 2026-12-12; on foot only, never on the water (`02-gameplay.md` 4b) |
| Walk speed quantized | stopped / walking only | — | 2026-12-12 comfort pass: the stick's travel does not scale speed (Meta: quantized velocity); start > 0.35, stop < 0.2 stick length |
| Walk acceleration / deceleration | 30 | m/s² | 0 → 1.4 m/s in ≈ 0.05 s (Meta: keep accelerations brief); was 7 m/s² over 0.2 s |
| Back / side step speed | 60 % of walk speed | — | lateral and backward optic flow are the harsher ones |
| Vertical speed on foot (stair ramp) | ≤ 0.5 | m/s | walking slows on the slope; was ≤ 1.0 (0.86 m/s measured on the 31° WoodHouse ramp) |
| Eye height on foot | glide ≤ 0.6 m/s, lag ≤ 0.35 m | m/s, m | steps, sills, small drops never pop the view (Meta: stabilize camera elevation) |
| Walk direction | Look (default) / Look at start | — | `GameSettings.walkDirection`, not in the menu while stick walking is off |
| Stick turning on foot | none | — | user 2026-12-12: the player turns their body |
| Vignette on foot | Low by default (Off / Low / High) | — | user 2026-12-12; full strength at any walking speed (speed / back-side speed); Low: clear ≤ 30°, dark ≥ 45° from the view centre; High: clear ≤ 22°, dark ≥ 36° (2026-12-12 comfort pass: the old Low 40°→55° was mostly outside the Quest 3 per-eye view, ≈ 45–55° half-angles) |
| Standing eye height on foot | 1.6 | m | starting point; head placed there at recenter, like the seated 0.9 m |
| Fade duration (out / in), in-chapter | 0.2 / 0.2 | s | kit default |
| Fade duration (out / in), chapter change | 0.5 / 0.5 | s | time-of-day change happens while black |
| Fade duration (out / in), quality tier switch | 0.2 / 0.2 | s | tier change (render scale, shadows, water variant) never pops in view (`09-performance.md`) |
| Vignette start (when enabled) | yaw > 20 °/s or speed > 2.0 m/s | °/s, m/s | The stronger of the two signals drives the eye-locked ring up to full strength at 30 °/s or 2.5 m/s. A full change takes at least 0.2 s in and 0.4 s out. Pause clears the ring. Head movements never drive it. |
| Oar grip: tracked wrist separation diagnostic | 30 | mm | `OarTuning.ghostSeparation`; one articulated hand grips each held oar. A 25 cm tapered sleeve fades towards the elbow. Releasing restores the free tracked hand. The grip pose is visual only; inputs, pins, and camera are unchanged. Headset comfort pending. |
| Hand visual held back by a surface: ghost hand shown when the tracked palm is further from the visual than | 30 | mm | LampRoom uses a single articulated hand per side and suppresses the ghost. Elsewhere `HandVisualClamp.ghostSeparation` sets the limit; the ghost fades in over the next 30 mm to opacity 0.35 (`M_GhostHand`, `MyVrGame/GhostHand`); visual only — no force, the rig and the tracked pose are never moved; numbers in `02-gameplay.md` tuning "Hand visual" |
| Paddle grip: release when separation > | 300 | mm | starting point; prevents the paddle yanking the hand |
| Min distance of UI / text | 1.0 | m | world-space panels at 1.0–1.5 m, no text closer |
| Seated eye height above water | 0.9 | m | concept; see Recenter and height |
| Boat roll from paddling | ≤ 2 | ° | physical roll (`02-gameplay.md`); camera gets none by default |

## Recenter and height

The rig height offset and the head recenter are applied **only** (a) at start, (b) on an explicit recenter (Meta
system recenter event or the menu item), (c) on resume from pause — each behind the 0.2 s fade, never continuously.
Result: head at the seat's eye point (0.9 m above water), facing the boat's forward. Standing players are lowered by
the same offset. Boundary: stationary; the paddle sweep needs ~1.2 m clear to the left and right of the chair.

## Settings (Foundation scope)

| Setting | Options | Default |
|---|---|---|
| Boat motion in view | None / Subtle | None |
| Boat vignette | Off / Low / High | Off |
| Walking vignette | Off / Low / High | Low |
| Paddling | Physical (two hands) / Assisted (trigger = stroke, one arm) | Physical — Assisted is a Should item (concept) |
| Handedness | auto (from the first grip) | auto |

## Comfort survey

Every playtest round asks the comfort questions from skill `playtest` and records the results in the session notes.
Foundation feel check: the user paddles 10 min incl. currents and collisions; any report above "mild" → limits
tightened before Gate 1. Fresh testers (≥ 3, SSQ-style survey) come in Gameplay playtest round 1 (decision log 2026-12-11).

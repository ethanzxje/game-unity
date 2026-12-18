# Gameplay

Every behaviour that matters has a number with a unit. Those numbers become the acceptance tests.

Status: **final for the 24-hour demo** (intro, lighthouse 1, the father's radio, short ending).

Rowing-feel values are targets. If a value measured on the headset differs, Ethan changes it in the tuning table and
writes down the reason.

## Core loop in detail

| Scale | Loop | Demo instance |
|---|---|---|
| 30 seconds | row, listen for the bell, correct course; or grab an object, try it, watch the light respond; ask the father when stuck | scenes 2, 3 and 5 |
| 5 minutes | reach a lighthouse → dock → solve its lighting puzzle → the beam sweeps the sea → find the keepsake → music box memory | scenes 3 → 8 |
| Full game (vision, not in the demo) | 7 lighthouses, alternating short tasks on rocks at sea and island landings with a puzzle and a memory; changing weather (rain, storm, fog); hints thin out with each light; the last light is lit with the radio silent; the 7 beams are converged with mirrors | slides and docs only |

### Demo flow (GameFlow states)

`Intro → Fade to boat → Rowing tutorial (Grip oars → Go straight → Turn → Praise → Turn around) → Row to lighthouse 1
→ Dock (automatic, jump onto jetty) → Lighting puzzle → Light is lit → Find keepsake → Keepsake → music box memory → Ending`

The demo uses scene entry as the checkpoint for the current session. From Pause, **Restart Checkpoint**
puts the player back in the boat at the home jetty or at the start of the lamp puzzle, keeping learned controls.
**New Journey** replays the first desk shot and clears the learned controls. Both keep the player's settings.

| # | Scene | Starts when | Ends when | Duration | Player input |
|---|---|---|---|---|---|
| 1 | Intro | Start | fade to the boat with the radio at the player's chest | ~20 s | Watch from the desk. Head tracking stays active while scripted hands operate the radio. |
| 2 | Into the boat | fade finished | boat has moved ~10 m | 30–45 s | grip oars, row; A to talk |
| 3 | Row to lighthouse 1 | after scene 2 | boat docked | 60–90 s | row; A to talk |
| 4 | Dock, enter lamp room | boat close and slow enough | fade finished | 10 s | none |
| 5 | Lighting puzzle | in the lamp room | wick lit + 3 rings locked + lens facing the sea | 2–3 min | grab, pull, strike, tilt, seat, turn; A |
| 6 | Light comes on | puzzle solved | light music ends | 15–20 s | none |
| 6→7 | Transition | music ends | music box has been in view for ~1 s | 0–40 s | look down under the window |
| 7 | Keepsake | player looks at the music box | key wound one full turn | 30 s | turn the key |
| 8 | music box memory | keepsake opened | normal lighting returns | ~23.7 s | none |
| 9 | Short ending | after the memory | title shown | 30 s | none |
| | **Total** | | | **~5.75–8.5 min** (total length target, user 2026-12-12, the submission text says 5–7 min; slow players overrun in scenes 3 and 5) | |

## Mechanics

### 1. Rowing with two hands (core action)

- **Player action:** seated, facing the bow. Each hand holds the oar on its own side with Grip; while held the drawn hand sits on the handle (user 2026-12-12). Each oar pivots on a
  fixed oarlock on the gunwale and has a fixed shaft length. Raising the handle sinks the blade; pressing the handle
  down lifts it.
  - **Forward:** blades in the water, push both handles forward evenly → press down to lift the blades → pull the
    handles back → repeat.
  - **Stop / brake:** hold both blades still in the water.
  - **Turn:** row only (or harder) with the hand on the *opposite* side. Right hand → bow turns left; left hand → bow
    turns right. Rule to remember: "to turn to a side, row with the other hand".
  - **Turn on the spot:** push one handle forward and pull the other back, both blades in the water. Push right + pull
    left → turns left; push left + pull right → turns right. A wide turn is just turning continuously on one side.
  - **Not supported:** rowing backwards with both oars; changing the blade angle with the wrist (the blade sets its own
    angle).
- **Rules:**
  1. Hand position is measured relative to the hull and converted into the sweep angle and lift angle around the
     oarlock. Wrist rotation is ignored.
  2. Sweep angle, lift angle and reach are clamped to a seated pose, so the oars never pass through the hull.
  3. A virtual hand follows each handle. When tracking is lost, that hand stops applying force and re-attaches
     smoothly once tracking returns.
  4. Each blade is computed separately. A submerged blade produces a force opposite to its velocity relative to the
     water, applied **at that side's oarlock**. This is what makes even strokes go straight, a stronger side turn the
     boat and opposite strokes spin it. A blade out of the water produces no force.
  5. Acceleration is smoothed. Sideways drag on the hull is higher than drag along it. With no strokes the boat glides
     and slows down.
  6. The camera follows the seat. It never bobs or rolls with the waves and is damped on impact.
- **Numbers:**

| Parameter | Value | Unit |
|---|---|---|
| Max boat speed | ≤ 2.5 | m/s |
| Max yaw rate | ≤ 30 | °/s |
| Half turn on the spot (180°) | ≥ 6 | s |
| Speed gain per full even stroke, from rest | 0.5 | m/s |
| Cruise speed, steady even strokes | 1.5 | m/s |
| Coast-down from cruise to 50 % speed | 3 | s |
| Turn per one-side stroke at cruise | 20 | ° |
| Heading drift with even strokes | ≤ 3 | °/s average |
| Closed-system check: blade out of water, hands moving | Δspeed < 0.02 | m/s |
| Oar length | 2.0 | m |
| Oarlock position (from seat centre) | 0.4 to each side, 0.3 toward the bow | m |
| Sweep angle limit | ±60 | ° |
| Lift angle limit | 0–25 | ° |
| Reach limit (from the shoulder) | 0.7 | m |
| Distance jetty → lighthouse 1 | 110 | m |

The force, smoothing and drag coefficients are internal values that serve the targets above. They live in the
`BoatTuning` ScriptableObject and the technical documentation, not in this document.

- **Fail states and recovery:** none. The boat cannot capsize. A released oar rests on its oarlock. If the player turns
  away from the lighthouse for ~10 s the father explains how to turn around (see the rowing tutorial).
- **Cut plan (checkpoint 02:30):** if two-hand rowing is not stable, push the left stick forward to move,
  left/right to turn, hold the tilt to turn around. Haptics are kept.
- **Test:** straight, turn left, turn right, turn on the spot in both directions, stop, lose tracking on
  one hand, dock, hit a rock. A new player rows for 3 min and reports any discomfort.

#### Phase 1 build (feat/phase-1): implementation and test bands

What is built and tested in the Foundation phase (`OarRig`, `RowingScript`, `OarTuning`). Where it differs from the
design above — oar length 2.2 m vs 2.0 m, oarlocks ±0.665 m (model pivots) vs 0.4 m, lift −25…+35° vs 0–25°, oars
held with Grip (as designed, since 2026-12-12), brake / reverse by pulling both oars vs "not supported", target bands vs single values — the
difference is an open question (`11-open-questions.md`); until it is answered the design above wins for new work and
the build keeps these values.

- **Player action (build):** seated on the rowing thwart facing the bow; left hand = left oar, right hand = right oar,
  each held only while that hand's Grip is held (user decision 2026-12-12; release it and the oar rests blade out and
  rows nothing; easy-rowing reverse / brake = Trigger); while held that hand is not drawn at all
  (`InputGateway.SetVisualHidden`: no hand on the handle, no ghost hand; user 2026-12-12 "no virtual hand while rowing", replaces the hand pinned on the handle). Each oar sits in an oarlock on its gunwale (`RowBoatEdit1` pivots `RB2_Oar_L` / `RB2_Oar_R`) and
  can never leave it: it only swings (sweep, about the pin) and tilts (lift). Push rowing; one oar only = turn away
  from that side; push one + pull the other = pivot on the spot; pull both with blades in = brake / reverse.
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
  4. Hull: buoyancy + drag from a hull proxy cut from the visual hull itself (`HullSections`: 10 cross-sections of
     `RB2_Boat_LOD2`, flat bottom + keel strip + transom, 188 triangles; asset `BoatHullProxy`) over the shared
     `WaveSampler`; currents from `CurrentField`. The visual is the unscaled `RowBoatEdit1` with its oars visible
     (decision log 2026-12-12 "boat = RowBoatEdit1"). The boat frame's origin is the waterline at rest: the model is
     lifted 0.081 m, because its own waterline (0.187 m above the keel) is for a loaded boat and 80 + 75 kg float it
     at 0.106 m.
  5. Comfort limits (`07-comfort.md`) are reached by tuning drag; `BoatLimits` only clamps as a safety net.
- **Numbers** (boat feel targets kept from the concept; geometry from the model; "start" = starting point to tune):

| Parameter | Value | Unit | Why / source |
|---|---|---|---|
| Boat length / beam | 3.42 (hull 3.30 + stem and transom) / 1.4 | m | `RowBoatEdit1` unscaled (decision log 2026-12-12 "boat = RowBoatEdit1"; was `RowBoat_Quest3`, 3.3 m); stem tip 1.82 m ahead of the origin, transom 1.60 m aft |
| Boat mass (hull) + player | 80 + 75 | kg | start (small wooden rowboat) |
| Draft at rest | measured, band ±0.02 m around it | m | follows from mass and hull proxy; `RowBoatEdit1`: 0.106 m computed (keel; the flat bottom is 0.079 m under water), test band unchanged 0.08–0.12 |
| At rest on the lagoon waves: peak speed · peak yaw rate · net drift over 10 s | ≤ 0.05 · ≤ 2 · ≤ 0.02 | m/s · °/s · m/s | unchanged (decision log 2026-12-11) |
| Oar length / oarlock position | 2.2 / model pivots (±0.665 m off the centreline, 0.567 m above the water, 0.034 m ahead of the model origin) | m | `RowBoatEdit1` (`RB2_Oar_L` / `RB2_Oar_R`; was ±0.66 / 0.497 on `RowBoat_Quest3`) |
| Oar inboard (pin → hand grip) / outboard (pin → blade tip) / blade | 0.40 / 1.73 / 0.45 × 0.155 (0.07 m²) | m | as built (`OarTuning`, decision log 2026-12-12 "oar geometry as built"): the model's oar slid 0.33 m outboard (`RowBoatEdit1`: 0.80 m inboard / 1.40 m outboard as modelled → handle end 0.47 m, blade tip 1.73 m), handles 0.53 m apart at sweep 0. Blade centre 1.505 m from the pin → gearing blade : hand = 3.76. The model's blade is 0.62 × 0.135 m; the physics blade stays 0.45 × 0.155 m (same tip) |
| Sweep limit / lift limit | ±60 from athwartships / −36 (blade deep) … +12 (blade high) | ° | as built (`OarTuning`; −32 until the boat swap 2026-12-12): from the 0.567 m pin height −30.6° puts the blade centre 0.2 m under water, the hard stroke's 0.25 m needs −32.9°, −13.9° carries the tip 0.15 m clear; the oar cannot swing into the hull |
| Seat (eyes) relative to the oarlocks | 0.35 aft of the pins, eye 0.9 above water | m | handles at the chest at the catch of a push stroke. `RowBoatEdit1` has no thwart and its `RB2_Rower_Point` is for a rower facing the stern (0.46 m bow-side of the pins, 0.33 m above the water): the build keeps the bow-facing seat and takes only the node's height. The pins are 0.07 m higher above the water than before, so the handles work 0.13–0.24 m under the eyes (was 0.22–0.32): open point for the headset check |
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
| One-oar turn | 0.55 m one handle, other blade out | 1.3 m/s | 1.0 s / 1.0 s | 0.2 m | 30 /min | 17.1° per stroke, comfort yaw 21.7 °/s |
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
| 1 normal double stroke from rest | +0.5–0.7 m/s | +0.648 m/s |
| Normal, 60 s | 1.2–1.8 m/s after ≤ 8 strokes; net yaw ≤ 3 °/s; separation ≤ 30 mm |
| Hard, 60 s | terminal ≤ 2.5 m/s; roll ≤ 2°; pin drift ≤ 5 mm; separation ≤ 60 mm |
| One-oar turn, 10 strokes | 15–25° per stroke |
| Pivot | 20–30 °/s |
| Stop at 1.5 m/s | 50 % in 2.5–4 s; 0.1 m/s in 8–12 s |
| Blades out of water, hands pushing | Δspeed < 0.02 m/s |
| Stability, 10° push | upright ≤ 3 s |

### 2. Rowing tutorial (scene 2, voiced by the father)

There is no tutorial screen: the father teaches each step on the radio. Each line plays automatically **once**. Hint
levels 1–3 play only when the player asks (see the hint rules).

| Step | Father says automatically | Step done when | Hint L1 | Hint L2 | Hint L3 |
|---|---|---|---|---|---|
| 1. Grip the oars | on sitting down: take both oars | both hands holding a handle (Grip; the drawn hand snaps onto it) | the oars are right beside you | one handle by each hand | reach each hand to a handle and hold the side button |
| 2. Go straight | once both oars are held: with the blades in the water, push both hands forward evenly | ~3 straight strokes | the blades must touch the water | raise the handles so the blades sink, then push evenly | raise, push forward, press down to lift, pull back, repeat |
| 3. Turn | after ~3 straight strokes: to turn to a side, push harder with the other hand | bow heading changed by ≥ 30° since the step began | the bow has drifted | to go left row harder on the right, and vice versa | row one side only: right hand → bow left, left hand → bow right |
| 4. Praise | after ~6 strokes: praise, plus a memory of the child sitting at the bow watching him row | plays once | — | — | — |
| 5. Turn around | when facing away from the lighthouse for ~10 s: one hand pushes, one hand pulls | bow points toward the lighthouse | you are facing away from the lighthouse | one push, one pull turns the boat | one handle forward, the other back, both blades in the water |

Step 5's line is part of the teaching, so it still plays automatically when the player is heading far off course. It
applies to scenes 2 and 3. Its hints (asked with A) apply only until the bow points back within 30° of the lighthouse;
then the hints go back to the tutorial step, or to the crossing after the tutorial (decision log 2026-12-13).

Two more lines catch a player who rows without getting anywhere (scenes 2–3; numbers in `SeaRules`):

| Line | Plays when | Said again |
|---|---|---|
| rowing but not moving (`row.stuck`) | ≥ 4 strokes within 8 s moved the boat < 1 m, and the bow turned < 45° in total (steering on the spot is not stuck) | after the boat moved ≥ 5 m |
| going round in circles (`row.circle`) | one-way heading change ≥ 270° within 10 s, rowing on one side only | after the boat moved ≥ 5 m |

A stroke that moves the boat ≥ 0.25 m since the previous stroke counts as progress for the idle check-in (§10): the
father never checks in while the player is rowing.

### 3. Navigation (scene 3)

- **Guidance by sound:** a distant bell plays from the direction of the lighthouse and gets louder as the boat gets
  closer. There is no HUD marker.
- **Guidance by sight:** the tower's silhouette and the sunset reflecting on its windows.
- **The father speaks rarely** so the player can focus on rowing:
  1. at the start: the bell is where the lighthouse is
  2. off course for a long time (> 30° for 20 s): follow the bell; while still off course, again every 30 s, at most 3
     times, a different wording each time
  3. near a reef (if built): row slowly and go around it
  4. halfway: a memory line ("every night I rowed this very route"), at half the distance to the lighthouse measured
     when the crossing began (lighthouse 1 can be 105–140 m away)
  5. when the lighthouse is clearly visible: almost there, at a quarter of that distance but never closer than 23 m
     (the jetty tip is 20 m short of the lighthouse); halfway is skipped if it is still waiting then
- **At most one automatic line per 15 s** in the crossing; the lines above wait for it, corrective lines (turn
  around, follow the bell, stuck, circles, reef) first. Answers to the player are not limited and go first.
- **Reefs (should, only if time allows):** hitting a rock gently pushes the boat away, with a short strong vibration. Separate
  handling for hull-side and blade hits has been dropped.

### 4. Docking

- No input. The boat docks by itself when the bow is close enough to the jetty and the boat is slow enough. Then the
  jump effect plays: a fade to black, a light vibration on contact and one pulse on the jump, then the player is in the
  lamp room.
- The jump and vibration are specific to docking. The intro ends with a single fade to the boat.

| Parameter | Value | Unit |
|---|---|---|
| Jump fade to black | 0.5 | s |
| Docking trigger distance (bow → jetty) | ≤ 1.5 | m |
| Docking trigger speed | ≤ 0.8 | m/s |
| Rope mooring | dropped | — |

### 4b. On foot: stepping ashore and walking (decision log 2026-12-12)

On the water the boat is the only way to move (pillar 1). Where a dock has a **landing spot**, the player can step
ashore and walk on the dock, the stairs and inside the house with the left thumbstick, then step back into the boat.
First built at the WoodHouse dock in `RowingPool`; the lighthouse docks use the same system when their scenes exist.
- **Step ashore:** the bow is within reach of the landing spot's dock and the boat is slow. A short haptic tick on the
  right hand says "you can step off now"; **A** (right controller) → fade out → the player stands on the dock at the
  landing spot, facing the house → fade in. The boat stays moored where it was left (it neither drifts nor bobs), its
  oars rest with the blades out of the water.
- **No stick walking (user 2026-12-12, after the comfort pass):** the left stick does not walk anywhere; ashore the
  player stands at the landing spot (the body and rig stay there; room-scale head movement only). The walking code below
  stays behind `WalkBody.StickWalking` (off) for a later opt-in.
- **Walk (comfort pass 2026-12-12, Meta locomotion guidance; now off):** left stick, direction relative to where the head looks
  (yaw only; option "Look at start": the heading at the push, looking around afterwards does not steer), no stick
  turning (the player turns their body; recenter re-aligns). **One speed** (quantized): the stick's travel only starts
  and stops walking, it never makes slow, changing speeds; the change takes ≈ 0.05 s. Back and side steps are slower
  (60 %). On a ramp walking slows so the vertical speed stays ≤ 0.5 m/s; the eye glides over a step or a sill at
  ≤ 0.6 m/s. Stairs are a smooth ramp, not steps (no camera pops). The body cannot walk off a dock edge, a stair side or a porch into the water: the move toward a drop larger
  than a step is cancelled, sliding along the edge is kept. Walls and furniture stop the body.
- **Step back in:** standing next to the moored boat (its bow or seat within reach) → haptic tick; **A** → fade → seated in the boat facing the bow
  → fade in; the boat is released with zero speed.
- **Vignette while walking:** on by default at Low (setting Off / Low / High, separate from the boat vignette); full
  strength at any walking speed.
- Pause, focus loss: no movement (input reads zero; the game time is stopped).

| Parameter | Value | Unit | Note |
|---|---|---|---|
| Walk speed (forward; the only speed) | 1.4 | m/s | user 2026-12-12; real walking pace (Meta: walking ~1.4 m/s) |
| Back / side step speed | 60 % (0.84) | — | blended by the stick's forward part; diagonal forward ≈ 88 % |
| Walk acceleration / deceleration | 30 | m/s² | 0 → 1.4 m/s in ≈ 0.05 s (Meta: brief accelerations, quantized speeds) |
| Stick: start walking / stop walking | > 0.35 / < 0.2 | stick length | hysteresis: a resting thumb does not toggle |
| Vertical speed on a ramp | ≤ 0.5 | m/s | walking slows on the slope (31° WoodHouse ramp → ≈ 0.82 m/s) |
| Eye height glide (step, sill, drop) | ≤ 0.6, lag ≤ 0.35 | m/s, m | `RigPoseMath.FollowHeight`; snaps behind the stepping fade |
| Walk direction setting | Look (default) / Look at start | — | `GameSettings.walkDirection`, Settings page |
| Stick turning | none | — | user 2026-12-12 |
| Step ashore: bow → landing spot dock | ≤ 1.5 | m | same as the docking trigger |
| Step ashore: boat speed | ≤ 0.8 | m/s | same as the docking trigger |
| Step back in: body → nearer of the bow and the seat (horizontal) | ≤ 2.0 | m | starting point; the bow, so a boat left 1.5 m off the dock end stays in reach |
| Prompt hysteresis (off again beyond) | +0.2 m / +0.1 m/s | — | no repeated ticks at the threshold |
| Haptic tick when stepping becomes possible | 0.3 for 0.05 | amplitude, s | right hand |
| Fade (out / in) for stepping ashore / in | 0.2 / 0.2 | s | in-chapter fade, `07-comfort.md` |
| Standing eye height above the floor | 1.6 | m | starting point (head placed there at recenter, like the seat) |
| Body capsule radius / height | 0.25 / 1.8 | m | fits the 0.98 m WoodHouse door |
| Step height climbed | 0.3 | m | stairs are a ramp; this only covers thresholds |
| Ledge guard: largest drop the body steps down | 0.35 | m | beyond it the move is cancelled |
| Max slope walked | 45 | ° | WoodHouse stair ramp ≈ 34° |

### 5. Lighting puzzle, lighthouse 1 (scene 5)

**Layout (user 2026-12-12, no walking):** the player stands still at `LampRoomLayout.Stand` (0, 0, 1.2), facing the
lens; the hole starts facing them (`lensHoleRandom` off), 0.48 m ahead. Everything is within 0.72 m: repair table
(matchbox, radio, logbook, oil can) at the right, a second table at the left with the pieces L/M/S fanned on it
(L on top, then M, then S, with distinct centres), the mirror stand front right (sun side), the music box on its own
stand front left. The sunlight is made visible: a soft shaft from the west windows onto the mirror, a narrow spot light
on it, and the reflected ray drawn from the mirror to its spot (15 cm, soft); the mirror starts lit, its spot on the
wall ahead. The spot must stay within 10 cm of the wick for 2 s. The palm snaps to the nearest point on the mirror rim within 15 cm, with up to 10 cm of radial error. The rim brightens and the controller ticks. Grip can start up to 0.35 s before reaching the mirror, a loose lens piece or the main lens. The main lens accepts a grip anywhere around its circumference from the bottom rail to the top of the opening. The mirror sits on a two-axis mount (yaw and pitch, no roll) that follows the hand's position on the rim, not the wrist (step 3 below). The beam and spot show whenever the mirror faces the sun; while held, a faint gold halo marks the wick and stronger pulses guide the player toward it. Earlier layout (walking) used the modeler’s v4 (`LampRoom_Quest3.fbx`;
v3 on 2026-12-12 "use LampRoom_Quest3_v3 and redo everything to fit it", v4 the same day "use v4"; replaces our own Ø 6 m
widening): a glazed lantern room of interior Ø 4.4 m (a 16-sided wall, corners at r 2.2 m, flat sides 2.16 m), a walkable
ring 1.3 m wide between the lens column (r 0.85 m) and the wall. The player starts at the model's `Spawn_Point`, 1.55 m from
the axis between the door (+Z) and the lens, facing it, on foot (the left stick walks, `4b` numbers: 1.4 m/s, head-relative,
no stick turning, eye 1.6 m; the vignette applies). Everything stands at hand height along the ring (angles run from +X
toward +Z, `LampRoomLayout`): the model's wooden display table (v4: 1.1 × 0.52 m, top 0.52 m, at 51°, left of the door as
seen from inside) carries the 3 nested lens pieces `Prop_SpareLens_L/M/S` (Ø 45 / 31 / 18 cm) along its length, where the
model puts them; the repair table (matchbox, notebook, radio, 0.74 m top) stands at 330°, the mirror on its swivel stand
(centre 1.1 m) in the beam of the window pane centred on 202.5°, and the music box on the model's shelf (1.2 × 0.3 m, top
0.8 m, `MusicBox_Socket`) at 160°, in darkness until the light comes on. The big lens is the vendor's (`Lens_Glass` +
`Lens_Frame`, Fresnel with a Ø 45 cm bull's-eye **hole** and a brass seat ring on one side); the hole centre is 0.72 m from the
axis and 1.86 m above the floor, and `LensSlot_L/M/S` (all three at that centre) turn with the lens. At load the lens is
turned to a random yaw so the hole faces a random direction around the room (user 2026-12-12: the ring to fit is at a random
position; parameter table), and the player walks round to find it. The hole is above the eye line (1.86 m against 1.6 m): the
player reaches up to it from the ring (the column keeps the body centre at least 1.1 m from the axis, so the hole is at
least 0.38 m from it horizontally, within an arm's reach). Reach and return-to-place are measured from the player's head (1.2 m), not from a seat: the loose pieces lie 1.1 m
below the eye line, so the player steps up to the table. Walking pauses during the memory. The room, box and hands remain visible and head tracking stays live.

**Steps:** steps 1–3 (fire) and 4–6 (lens pieces) can be done in either order. Step 7 needs both.

| Step | Player does | Correct when | Feedback when correct | When not yet correct |
|---|---|---|---|---|
| 0. Enter | sees the dead wick, empty frame, matchbox and notebook on the table, the mirror, the three lens pieces on the lens table, and the big lens with a round hole in it | looks at the table | father: the wick is out and the frame is empty | — |
| 1. Open the box, get a match | Grip holds the box; the other hand pulls the tray out with Trigger, then picks a match with Trigger or Grip (user 2026-12-12) | holding a match | tray slides out, light vibration, wood slide sound | no match can be taken until the tray is fully open |
| 2. Strike the match *(red herring)* | drag the match head along either long side | a brief flame that dies on the damp match | scrape and vibration in the striking hand | after **2 strikes** the father suggests using sunlight to light the wick |
| 3. Mirror onto the wick | Grip the top or bottom of the rim. Slide sideways to turn, push or pull to tilt. With a side grip, swing around the stand to turn and lift or lower to tilt. The guide clears after 3 s. Only the hand's position counts (wrist twist does nothing). Release to keep the angle | light spot within **10 cm** of the wick for **2 s** | a progress ring fills around the wick and the spot grows hotter during the dwell; then the wick catches fire with crackling, light falls on the floor, light vibration when the spot touches the wick; father gives a short praise | the reflected beam and its soft spot always show (the mount cannot turn its back to the sun) and the spot lies on the first visible surface (the lens glass included); within 50 cm of the wick the spot warms and brightens and the hand pulses harder; while the mirror is held a faint gold halo pulses on the wick; the mount reduces hand motion to about 55% and halves it again near the wick |
| 4–6. Fit the lens | Bring L, then M, then S to the brass seat from the lens table. Grip the innermost fitted piece and pull it 6 cm outward to undo a step before lighting. | Only the next piece fits, in any orientation. | Preview its ghost within 30 cm, vibrate, then draw it in over 0.3 s within 15 cm. Clack and vibrate on seating. The father praises the first two and cues the remaining task after S. | No ghost for a later piece. The father explains the order when it approaches. Pull a removed piece clear before trying again. |
| 7. Turn the lens to the sea | With the wick lit and all pieces seated, drag the frame in the arrow direction. The gold ring fills toward the sea. Within 10° the frame locks and the ring turns green | wick burning + 3 pieces locked + correct direction | flame flares, light music, the beam sweeps the sea, the sea and light shift from cold to warm, long soft vibration; the father stays silent. Event **Light is lit** | the beam hits the wall, not the sea |

**Order mix-ups:** with all 3 pieces in but no flame, the father says the lens is ready but the lamp has no fire, then
uses the hints for steps 2–3. With the flame lit but pieces missing, he says there is fire but the lens is missing,
then uses the hints for steps 4–6.

**The keeper's notebook** is a red herring. Hold it with Grip and press the free hand's Trigger to open it.
Press over the left page to go back or the right page to go forward. Going back from the first spread closes
the book. The handwriting gives no puzzle hints. The oil can and cloth are decoration only. The focusing glass
and focus slider have been dropped.

| Parameter | Value | Unit |
|---|---|---|
| Mirror spot dwell on the wick | 2 | s |
| Mirror spot hit radius on the wick | 10 | cm |
| Mirror mount pitch limits (elevation of the mirror normal; the wick pose is 39.7°) | −25 to +60 | ° |
| Mirror mount yaw limit around the sun's bearing (the wick pose is 48.4° from it; the face always sees the sun) | ± 70 | ° |
| Mirror orientation smoothing, time constant (frame-rate independent) | 0.08 | s |
| Mirror yaw and tilt for small arm movements | 0.55 | × |
| Mirror fine aiming within the 30 cm zone | 0.5 | × normal response |
| Mirror largest turn from one hand sample (tracking jump guard) | 6 | ° |
| Mirror hot/cold radius (spot warms, hand pulses) | 50 | cm |
| Mirror light spot diameter, soft edge | 15 | cm |
| Sun shaft alpha / reflected beam alpha, width, fade along its length | 0.40 / 0.5, 5.5 cm, 55 % | — |
| Aim halo on the wick while the mirror is held: diameter, alpha pulse, period | 30 cm, 0.30–0.60, 2.4 s | — |
| Dwell progress ring on the wick, diameter | 26 | cm |
| Piece preview: distance of a held piece's pivot from its own slot's centre that shows the ghost + light vibration | ≤ 30 | cm |
| Capture radius for the next piece, outside in (L → M → S), any facing | ≤ 15 | cm |
| Piece slide into its slot after capture | 0.3 | s |
| Lens direction threshold (beam vs. sea direction) | 10 | ° |
| Lens hole yaw at load (`lensHoleRandom`, default on; seed `panelSeed`, 0 = new each load) | random 0 – 360° around the room (plain C#, `LensHoleYaw`); off = the hole faces the door (the vendor README) | ° |
| Beam at the start vs. the sea (`lensStartMinAwayDegrees`) | ≥ 45 (the random yaw skips the arc where the beam would be within 45° of the sea, so step 7 is never already done; with the hole at the door the beam starts 90° away) | ° |
| Lens pieces (model) | the vendor `Prop_SpareLens_L/M/S`: nested pieces of the hole, outer rim Ø 45 cm (r 15.5 – 22.5 cm), middle ring Ø 31 cm (r 9 – 15.5 cm), centre dome Ø 18 cm (r 0 – 9 cm); each pivot is the hole centre on the lens surface, so a seated piece just takes its slot's pose; `Grabbable`, Free mode, Grip; ghost = a copy of the piece's mesh in `M_RingGhost` at the slot | — |
| Lens hole (model) | Ø 45 cm bull's-eye in `Lens_Glass` / `Lens_Frame` on the door side at the start, centre 0.72 m from the axis and 1.86 m above the floor (the lens runs 0.86 – 2.86 m); `LensSlot_L/M/S` under `Lens_Pivot` | — |
| ~~Missing panels (random 3 of 60), their height and spread; `PuzzleLens` (own beehive lens, 12 bands × 12 panels); loose panel~~ | superseded 2026-12-12 by lamp room v4 (user: "use v4"): the vendor lens with its hole is back and `PuzzleLens` is no longer placed; the `PuzzleLens` prefab build, `LensPanelPicker` and their tests stay, unused | — |
| Match flame duration before it dies | 1 | s |
| Strikes before the father mentions the sun | 2 | strikes |
| Free props sweep against surfaces and one another. A valid tabletop release stays put. An unsupported or invalid release glides home. | 0.4 | s |
| Logbook: shortest time between two page turns | 0.3 | s |

**Cut plan:** if the puzzle is not done by 09:00, cut to 1 lens piece (the outer rim L; `ringCount` 1). If it is still not done, drop step 7
(the lamp faces the sea by itself).

### 6. Keepsake: music box (scenes 6→7)

- **Before the light is lit:** the box is in darkness, not visible and not grabbable.
- **When the light comes on (scene 6):** music plays first and the father is silent for a few seconds. Then he says he
  left something for the player in this room and tells them to look below the window.
- **Transition 6→7:** the beam reveals a small wooden box at the foot of the wall under the window. Players usually keep
  watching the beam out at sea, so they need to look down. Scene 7 normally starts once the box has been in view for **~1 s**. The key is usable immediately on reveal. Turning the key early advances to scene 7 and counts that turn.
  If the player asks, the father gives hint level 3 straight away ("look at the foot of the wall right under the
  window, there is a small wooden box").
- **Scene 7:** the father recognises it ("Do you remember this music box?"), then **3 s** later says "wind it up".
  Hold Grip or Trigger before or as you reach the gold key (27 cm). The box stays on its stand. The brass glows amber in reach. On pickup it dims to a soft glow, the controller ticks and the thumb and index finger pinch the flat end 34 mm from the box. The fingers and key follow the same short stroke while the internal winding mechanism advances. Leaving reach or opening the lid clears the glow.
  Twist your wrist about 35° either way to wind the key one full turn. The first 3° absorb small tremors. Holding still or returning to centre adds nothing.
  Release and grab again to continue a partial turn. Each notch clicks and vibrates. **One full
  turn** starts the tune and the memory together.

### 7. Music box memory (scene 8)

A short fade softens the change to amber in the same lamp room. The father tells the story
of the child's first night at the light. His voice comes from the box, clear of radio static.
The player can still look around and hold the box. After the narration the tune fades and
normal lighting returns. The scene lasts max(15 s, narration + 2 s).

### 8. Short ending (scene 9)

The beam lights the sea. A ship heading for a reef sees the light, turns away and sounds its horn twice in thanks.
The father says the ship avoided the rock thanks to the light the player just lit, and that keeping the flame means
keeping others safe. His last line: six more lights to go, and he believes the player can light them. The radio fades
out and the title appears. The stormy night is not mentioned.

### 9. The father's radio (AI support feature)

- **Player action:** hold **A** to talk, release to send. The radio does not need to be held and works from scene 2.
  While a step ashore / back in is offered (haptic tick), A is the step and the radio ignores that press (decision log
  2026-12-13).
- **Rules:**
  1. Speech to text (Voice SDK) → the LLM classifies the line into an intent **I01–I22**, together with the current
     step → the game plays a **pre-recorded line** in the father's voice for that intent and step, from the radio's
     speaker (3D).
  2. Context sent with each question: character profile, diary, current puzzle step, lights lit, the last 3
     exchanges.
  3. Intent priority when a line matches several: **I22** (dizzy/tired) → **I04/I02** for the current step → others →
     **I17** (unclear).
  4. A line outside every intent falls back to the I02 line for the current step. The father never invents content
     outside the diary. Questions about the stormy night, the mother or the other lights get a gentle "that's for
     later".
  5. Variants rotate and the line just played is never repeated.
- **Numbers:**

| Parameter | Value | Unit |
|---|---|---|
| Latency, release A → father starts speaking | ≤ 5 | s |
| Answer length | ≤ 2 sentences, ~8 | s |
| Network timeout before the fallback line | 4 | s |
| Recorded lines | ~90–110 | lines |
| Variants per intent | 2–3 minimum (I02/I03/I04 per situation); 5+ written | lines |
| English single words understood | 12 | words |

- **Feedback:** click when the radio turns on, light vibration at the start and end of recording, static while waiting,
  a small light on the repair-table radio while listening and while the father speaks, a short burst of static (≤ 0.35 s) before
  each line; one line at a time; music and ambience duck −6 dB while he speaks (`05-audio.md` Mix).
- **Fail and recovery:** with no network or a timeout, the I02 line for the current step plays. If nothing is
  understood, I17 plays ("the signal is weak, say it again"). Holding A without speaking also counts as I17. "Say that
  again" (I18) replays the last line after a short lead-in.

### 10. Hint and idle rules

These rules apply to the puzzle, the rowing tutorial and the music box.

| Rule | Behaviour | Value |
|---|---|---|
| Hints only on request | hints play only when the player asks (I02–I05) | — |
| Escalation | each ask on the same step moves up one level: 1 → 2 → 3; asking again at level 3 repeats level 3 in different words | 3 levels |
| Reset | a new step starts again at level 1 | — |
| No skip | asking for the answer or a skip gets encouragement plus the next level; "do it for me" gets "I can't touch things any more, only your hands can" | — |
| Music box exception | asking where the box is gives level 3 directly | — |
| Idle check-in | no progress for 20 s → the father does **not** hint, only checks in (3 lines, rotated); rowing strokes that move the boat are progress | 20 s |
| Second check-in | another 40 s after the first; then silence until the player asks or reaches a new step | max 2 per step |
| Level 3 variety | each level 3 line has at least 2 wordings | ≥ 2 |
| Across lighthouses (full game) | hints thin out with each light; the radio is silent at the last one | — |

## Controls and interactions

One job per button.

| Action | Controllers (Quest 3) | Hands | Notes (seated) |
|---|---|---|---|
| Grab / release objects (oars, matchbox, mirror, Fresnel rings, lens frame, notebook) | Grip: hold to grab, release to let go | not in the demo measured from the palm point (tuning `palmOffset`), grab radius 18 cm from the oriented matchbox and logbook surfaces, otherwise 15 cm to the nearest point of the object (its visible bounds; 0 with the palm inside it; handles such as the lens frame keep a grab point; equally near objects: the nearer centre wins; user 2026-12-12 on the headset: the mirror could not be taken) (user 2026-12-12, was 12 cm from the controller centre); the object in reach gets a highlight and a light tick (0.1, 10 ms) the moment it becomes the one Grip would take; a released oar rests on its oarlock; an object dropped out of reach returns to its place |
| Row | move the oars physically while holding Grip on both controllers, the drawn hands on the handles (release = that oar rests, rows nothing); easy rowing: Trigger held = reverse / brake | — | |
| Fine actions: pull the matchbox tray, pick and strike a match, grip the music box key, turn notebook pages | Trigger | — | Grip also takes the key on the shaft side. |
| Talk to the radio | hold A, release to send | — | From scene 2, even with the radio on its mount. Pausing cancels a recording. Release A and press again after Continue. |
| Hand visual vs. world | — | — | The lamp room uses the rowing wrist models, one per side. Hands slide along furniture and follow the contact point on held glass. Grabbing uses the tracked pose. |
| Look around | turn the head | — | full head tracking |
| Walk (on foot only) | left stick, head-relative (or heading at the push), one speed 1.4 m/s, back/side 60 % | — | only after stepping ashore (section 4b); unused in the boat |
| Step ashore / back into the boat | A, while the step tick has been given | — | the step takes A only while a step is possible; otherwise A stays the radio (open question) |
| Pause / menu | Menu | — | volume and comfort settings here |
| Controller hints | a Quest 3 controller icon with the button to press, shown next to an object the first time it is grabbed (oars, mirror, Fresnel ring, music box) | — | replaces a tutorial screen |

## Progression and economy

- **No currency, inventory or score.** Progress is the number of lights lit (1 in the demo, 7 in the full game).
- **Each light lit** reveals one keepsake, unlocks one music box memory (one diary beat), warms the sea's colour and makes
  the father's hints sparser.
- **Keepsake per lighthouse (full game):** 1 music box, 2 small carved oar, 3 ship's bell, 4 old photo, 5 boat
  ticket, 6 bundle of unsent letters, 7 diary.
- **Save:** not in the demo (one 5.75–8.5 min run).

## Feedback matrix (game feel)

Haptic amplitudes are on a 0–1 scale.

| Player action / event | Visual | Audio | Haptic (amp, ms) |
|---|---|---|---|
| Menu ray enters a control | border turns gold, cursor dot | — (no UI sounds yet) | 0.15, 20 ms, ray hand |
| Menu trigger press | gold fill while held | — | — |
| Guide card appears / hides | 0.3 s fade | (sheet: soft paper tick — not built) | none (sheet rule) |
| Hand near a grabbable | outline highlight | — | — |
| Grab object | — | grab sound | 0.2, 20 ms |
| Blade enters water | splash, ripple at the blade | water at that blade, scaled by force | 0.4–0.8, 40 ms, that hand only |
| Blade pulling | ripple trail | water rush ∝ force | continuous 0.1–0.4 ∝ blade force, per hand |
| One-side stroke (turn) | bow turns by the force difference | stronger splash on that side | stronger on the rowing hand |
| Turn on the spot | boat pivots around its middle; vignette | splashes on both sides | both hands, opposite strokes |
| Boat hits rock | boat bounces back gently | wood on rock | 0.8, 80 ms |
| Docking contact / jump | fade 0.5 s | hull on wooden jetty; "thud" on the jump | 0.3, 40 ms + one pulse 0.5, 60 ms |
| Stepping ashore / back in becomes possible | — | — | 0.3, 50 ms, right hand (once; again only after leaving and re-entering the range) |
| Step ashore / back in (A) | fade 0.2 s out / 0.2 s in | wood step on the dock / hull creak (placeholder later) | — |
| Walking on foot | vignette Low while moving (setting) | footsteps on wood (later, skill `audio`) | — |
| Talk to radio (A down / up) | small light on the radio in LampRoom | click, static while waiting | 0.2, 20 ms at start and end |
| Father speaks | radio light on | short static, then his voice from the radio (3D) | — |
| Matchbox tray opens | tray slides | wood slide | 0.2, 30 ms |
| Strike match | brief flame | scrape | 0.3, 40 ms, striking hand |
| Mirror moving | reflected beam and soft spot follow the mirror; spot warms within 50 cm of the wick; gold halo on the wick while held | mirror joint creak | 0.035–0.22 by distance, 35 ms every 0.12 s within 50 cm |
| Mirror spot dwelling on the wick | progress ring fills around the wick, spot grows hotter | — | — |
| Mirror spot on the wick | wick catches fire, light falls on the floor | crackle | 0.2, 40 ms |
| Fresnel ring near the fit / locked | ring settles in its groove | "clack" on lock | 0.15, 20 ms near; 0.6, 50 ms on lock |
| Lens frame turned / correct direction | beam sweeps with the frame | joint turn | 0.4, 40 ms when correct |
| Light is lit | flame flares, beam out to sea, sea shifts cold → warm | flame bursts, light music swells then settles | 0.3, 600 ms long and soft |
| Music box key notch | — | click per notch, then the tune | 0.15, 15 ms per notch |
| Logbook page turned (held with Grip, other hand's Trigger) | One spread back or forward, bounded by the cover and the last spread | paper | 0.1, 15 ms, the turning hand |
| Oil can put down near the table | — | soft metal clink | — |
| Enter / leave memory | fade | tune fades, father's voice in 3D | — |

## Comfort (gameplay-facing)

| Measure | Value |
|---|---|
| Rowing faces forward, gradual acceleration, hull acts as a fixed cockpit | — |
| Speed cap / yaw cap | 2.5 m/s / 30 °/s |
| Boat vignette | optional for rapid turns and high speeds, Off by default |
| Snap turn | unavailable in v1 |
| Rowing assist | option |
| Boat motion in view | None by default. Subtle allows at most 1° per axis and 15 mm of heave. |
| Transitions | fades only, no camera pans in the intro |
| Dizziness check | the father answers I22 first: stop rowing, look at the horizon, rest |
| Playtest bar | a new player rows 3 min with no discomfort |

## Tuning table

Values tuned in the feel check live in ScriptableObjects (`BoatTuning`, `OarTuning`, `PuzzleTuning`, `RadioTuning`).
The values below are the starting values. If a value measured on the headset differs, add a row with the new
value, the date and the reason.

| Value | Current | Reason |
|---|---|---|
| Speed gain per stroke / cruise speed / coast-down to 50 % | 0.5 m/s / 1.5 m/s / 3 s | starting value |
| Turn per one-side stroke / heading drift | 20° / ≤ 3 °/s | starting value |
| Oar length / oarlock position | 2.0 m / 0.4 m to each side, 0.3 m toward the bow | starting value |
| Sweep / lift / reach limits | ±60° / 0–25° / 0.7 m | starting value |
| Docking distance / speed | ≤ 1.5 m / ≤ 0.8 m/s | starting value |
| Mirror / ring / lens thresholds | 10 cm (2026-12-18, was 3 then 7) / 1.5 cm and 10° / 10° | mirror: playtest 2026-12-18; others starting value |
| Haptic amplitudes and durations | as in the feedback matrix | starting value |
| Radio timeout | 4 s | starting value |
| Jetty → lighthouse 1 distance | 110 m | starting value |
| Hand visual: palm sphere radius / skin | 4 cm / 4 mm | 2026-12-12, starting value (`HandVisualClamp`, set by `HandVisualBuilder`): the sphere sits on the controller pose (the grab point, `palmOffset` 0), is swept from the visual's last place toward the tracked palm and slides along what it hits; rotation stays the tracked one, so fingers can still dip in up to their length. PENDING [Quest] feel check |
| Hand visual: what it stops at | layer `HandSurface` only | 2026-12-12: colliders built by `FurnitureColliders` — LampRoom: the visible room mesh `Room_Static` (shelf, display table, lamp pedestal, sills, walls, floor) + boxes for door, repair table top, mirror stand top; WoodHouse: the visible house mesh `WH_House_LOD0` (furniture included), dock, door, floor panel. The layer collides with nothing (walking, boat, rigidbodies unchanged). Boat, oars, grabbable props, the lens frame and every other scene have no hand surface. A free hand on the boat follows the tracked wrist. On an owned oar, one articulated hand takes the visible grip pose without moving the underlying tracked pose. |
| Hand visual: ghost hand | shown past 30 mm; opacity 0 → 0.35 (rim; fill 25 % of it) over the next 30 mm | 2026-12-12: limit from `07-comfort.md`; the fade keeps it from popping at the limit; only for free hands constrained by a HandSurface, suppressed in the lamp room and while gripping an oar; drawn through geometry (no depth test), pale cold white `M_GhostHand` |
| Hand visual: jump back to the tracked hand | > 25 cm when the tracked palm is in free space; always > 60 cm | 2026-12-12, starting value: the hand came out on the far side of something thin / the rig moved (recenter, scene change); no interpolation through walls |

### Phase 1 build values (feat/phase-1)

**Boat swap 2026-12-12 (`RowBoatEdit1`; decision log):** `BoatTuning` is version 4 and `OarTuning` version 7 in code;
the changed values are marked "boat swap" in the tables below. The "Measured" table further down is still the
`RowBoat_Quest3` run; the `RowBoatEdit1` numbers measured in the final verify (2026-12-12) are in the last column of
"Predicted for RowBoatEdit1" under it.

`BoatBuilder` writes the class defaults to `Assets/_Game/Data/Tuning/BoatTuning.asset` (version 7) and
`OarTuning.asset` (version 8). In the Mac Editor on 2026-12-18, all 105 checks in
`BoatBuilder.RunScenarios("")` passed at a fixed step of 1/72 s. PlayMode coverage includes
`RowingScenarioTests`, `EasyRowingTests` and `AlwaysHeldOarsTests`. Headset feel is still a player check.

**BoatTuning**

| Value | Current | Reason |
|---|---|---|
| mass | 155 kg | hull 80 + player 75 (Numbers table); draft 0.100 m with the two 2 kg oars (boat swap: 0.106 m on the `RowBoatEdit1` proxy, computed) |
| centerOfMass (hull frame) | (0, 0.05, −0.38) m | seated player low in the hull; roll from rowing ≤ 2°. Boat swap: unchanged — the `RowBoatEdit1` proxy's centre of buoyancy is at the same z (computed trim −0.03°, 6 N·m left over); the seat is now at z −0.32 |
| inertia pitch / yaw / roll | 50 / 40 / 10 kg·m² | feel values, not the hull's real inertia. Yaw 40 (was 60): the boat answers the blades in ~0.13 s, so the pivot's mean rate while driving (band ≥ 20 °/s) sits close enough to its peak (cap 30 °/s); pitch / roll unchanged |
| waterDensity / gravity | 1000 kg/m³ / 9.81 m/s² | fresh water |
| dragLinear sway / heave / surge | boat swap: 32.9 / 470 / 14.4 N·s/m³ (per wetted m²) = the values before (35 / 500 / 15.3) × 0.94: the `RowBoatEdit1` proxy wets 2.685 m² at rest, the old proxy 2.523 m², and drag is per wetted area — the hull's total drag is kept (51.1 N at 1.28 m/s on both). Unscaled the new hull would coast 6 % shorter (2.61 s / 10.3 s) and cruise near 1.22 m/s. Reasons for the values before: | surge: coast 1.5 → 0.1 m/s in 8–12 s (long tail); sway: the hull tracks instead of sliding sideways; heave: settles without bobbing. Unchanged from the canoe: the coast-down bands still hold with 155 kg (2.81 s / 11.01 s) |
| dragQuadratic surge | boat swap: 0.376 N·s²/m⁴ (was 0.4 × 0.94, same reason; sway, heave 0) | with the blade force cap: hard rowing peaks at 2.34 m/s ≤ 2.5 (96 N of hull drag at 2.34 m/s on both hulls) |
| angularLinear pitch / yaw / roll | 375 / 320 / 375 N·m·s/rad | Pitch and roll return upright in 0.72 s after a 10° push. Above 25.5 °/s, yaw damping rises linearly to 640 at 30 °/s to ease a pivot after a hard stroke. One oar turns 17° per stroke. Pivot from rest averages 20.6 °/s during the drive and peaks at 26.8 °/s. |
| angularQuadratic yaw | 0 N·m·s²/rad² (was 450) | replaced by the linear term: with the quadratic law the one-oar turn (≤ 25°) and the pivot mean (≥ 20 °/s) could not both be in band |
| referenceWettedArea | 1.77 m² | scales the angular damping when the hull lifts. Kept: both rowboat proxies wet more than this at rest (2.52 / 2.69 m²), so the damping is at full strength until the hull is a third out of the water |
| maxSpeed / maxYawRateDegrees | 2.5 m/s / 30 °/s | `BoatLimits` safety net = `07-comfort.md` limits; 0 clamps in every scenario |
| bumperEngageDeceleration | 1.8 m/s² | Start braking with 1.74 m of stopping distance at 2.5 m/s, plus the hull clearance. |
| bumperMaxDeceleration | 2.25 m/s² | Target net braking early enough to leave room for the extra deceleration when a blade catches on the jetty. |
| WetWood | 0.08 static and dynamic friction, zero bounce | Hull, shafts and blades use Minimum combine to slide along rock and timber. |
| Obstructed oar | 60 N at the hand, 0.12 s contact hold | Limit the blocked drive to 10% until it is within 30 mm of the hand. Reuse straight assist damping to resist the turn. The free oar remains at full power. |
| bumperSkin | 0.05 m | gap left when the bumper has stopped the boat |
| bumperTouchDeceleration | 2.0 m/s² | the bumper brakes down to this × fixed step (0.028 m/s at 72 Hz) and leaves that to the contact, which stops it in one step: the last step stays under 3 m/s² at any step rate; slow approaches still touch. Inside the skin it brakes any faster closing speed. Replaces bumperMinClosingSpeed 0.08 m/s, which let the RowBoatEdit1 hull touch at 0.055 m/s = 3.55 m/s² in one step |

**OarTuning** (geometry: Numbers table)

| Value | Current | Reason |
|---|---|---|
| pin / inboard / outboard / blade | boat swap: (±0.665, 0.567, 0.034) m (was (±0.66, 0.497, −0.45)) / 0.40 / 1.73 / 0.45 × 0.155 m | pin = the `RowBoatEdit1` oarlock pivot (0.665, 0.486, 0.034) lifted 0.081 m with the model (`BoatBuilder` throws when they differ by more than 5 mm); the rest as built (decision log "oar geometry as built") |
| sweep / lift limits | ±60° / boat swap: −36 … +12° (was −32) | Numbers table: the pins are 0.07 m higher above the water; with −32 the hard stroke's blade depth (needs −32.9°) would be cut at the limit and the hand would leave the handle by 10 mm more |
| mass / centerOfMassY / inertia x, y, z | 2 kg / 0.3 m outboard of the pin / 0.8, 0.05, 0.8 kg·m² | wooden oar; start values, pin drift and stability in band |
| normalCoefficient / tangentCoefficient | 1.25 / 0.02 | 1.25 (was 1.0; flat plate across the flow ≈ 1.2–1.3): +0.645 m/s per normal double stroke and cruise 1.28 m/s — with 1.0 the cruise was 1.15 m/s, under the 1.2 band; edge-on slicing nearly free |
| bladeForceCap / assistEntryRamp | 115 N per blade / 0.1 s | Both modes ramp up at the catch. Each joint shares the normal force cap in proportion to the submerged area it represents. |
| implicitBladeDrive | on | blade force as implicit drives: stable for a 2 kg oar at 1/72 s (72 vs 144 Hz agree within 0.5 %) |
| handSpring / handDamper / handMaxForce | 30000 N/m / 400 N·s/m / 600 N | spring 30000 (was 20000): hand separation 23 mm normal (was 33 mm, over the 30 mm ghost limit), 35 mm hard. The separation is blade force × gearing 3.76 / spring + damper lag (damper / spring × handle speed) |
| maxHandleSpeed / limitMarginDegrees | 2 m/s / 1° | a hand that jumps swings the oar at a bounded speed; the drive does not lean on the joint stops |
| ghostSeparation | 0.03 m | `07-comfort.md` |
| restSweepDegrees / restLiftDegrees | 0° / −8° | untracked hand: oar athwartships, blade tip 0.26 m clear of the water (boat swap: 0.33 m) |
| solverIterations / velocity iterations | 32 / 4 | 32 (was 16): at 16 the oarlock, hand and blade constraints were not converged — the same scenario gave 1.23 or 1.27 m/s cruise depending on the order the bodies were created in; at 32 the two orders agree within 0.4 % (64: no further change). Cost 0.14 ms per step (Editor) |
| Easy: assistDipSpeed / assistLiftSpeed / assistDepth / assistClearance / assistSmoothing | 0.05 m/s / 0.015 m/s / 0.15 m / 0.15 m / 0.05 s | blade drops in on a push, lifts on the way back |
| Easy: straightAssistDamping / Tolerance / Glide | 1500 N·m·s/rad / 0.5 / 0.5 | course held while both oars push: 0.2 °/s net yaw with hands 10 % unequal |
| Realistic water grip | 0.80 | Both blades must be submerged, held, free of obstacles and pushing together. Grip rises from 0.45 to 0.85 m/s and fades between 1.2 and 1.8 m/s. The player controls depth, recovery and steering. |
| Easy water grip / top speed / fade | 0.98 / 2.4 m/s / 0.5 m/s | Forward assistance fades from 1.9 to 2.4 m/s. |
| Easy: assistBladeScale / assistBrakeScale | 0.72 / 6.4 | × normalCoefficient = 0.9 / 8.0 as before: easy rowing kept as it was tuned when the blade coefficient went up |
| Easy glide drag | 0.65 | Full drag returns progressively between 2.1 and 2.4 m/s and immediately when braking. |
| Easy: assistReverseGrip / assistReverseSpeed | 0.85 / 1.0 m/s | backing up 0.81 m/s, never over 1.0 |

**Matched hand movements, 2026-12-18.** Unity Editor at 72 Hz on flat water, 40 cm per push in 1 s, 25 strokes
per minute. Mean forward speed covers cycles 9–18. The distance check starts at rest and follows a straight line
for 91.85 m without the tutorial or docking manoeuvre.

| Mode | Previous mean | New mean | Time to 91.85 m |
|---|---:|---:|---:|
| Realistic | 0.784 m/s | 1.161 m/s | 81.5 s |
| Easy | 1.425 m/s | 1.673 m/s | 59.4 s |

Across 30 runs covering 25–60 strokes per minute and 30–66 cm of travel, peak speed reached 2.462 m/s and
peak acceleration over 0.1 s reached 1.458 m/s². The safety limiter never engaged. `MatchedStrokes_CruiseWithinComfortLimits`
covers relaxed strokes, fast catches and sustained high speed. Headset comfort still needs a player check.

**Measured rowing performance, 2026-12-18.** `BoatBuilder.RunScenarios("")` uses flat water and Realistic
unless noted. The normal and hard trials adjust the hand motion to the boat speed. The matched trials above
keep the same hand motion across both modes.

| Scenario | Band | Measured |
|---|---|---|
| Rest, draft / drift / spin | 0.08–0.12 m / ≤ 0.005 m/s / ≤ 0.05 °/s | 0.106 m / 0.000 / 0.000 |
| Rest on the lagoon waves, 70 s | peak speed ≤ 0.05 m/s, peak yaw ≤ 2 °/s, net drift ≤ 0.02 m/s | 0.028 m/s, 1.23 °/s, 0.003 m/s |
| 1 normal double stroke from rest | +0.5–0.7 m/s | 0.654 m/s (accel 0.80 m/s², separation 23.2 mm) |
| Normal, 60 s | 1.2–1.8 m/s after ≤ 8 strokes, net yaw ≤ 3 °/s, separation ≤ 30 mm | cycle mean 1.499 m/s, net yaw 0.009 °/s, peak 1.761 m/s, separation 25.6 mm, pin drift 0.34 mm |
| Hard, 60 s | ≤ 2.5 m/s, roll ≤ 2°, pin drift ≤ 5 mm, separation ≤ 60 mm | peak 2.229 m/s, roll 0.023°, pin drift 0.66 mm, separation 35.7 mm, accel 1.285 m/s² |
| One-oar turn, 10 strokes | 15–25° per stroke | 16.8° (peak yaw 21.4 °/s, roll 0.34°, separation 23.6 mm) |
| Pivot | 20–30 °/s (mean while the blades drive), peak ≤ 30 °/s | 20.04 °/s, peak 26.69 °/s, whole-cycle mean 9.51 °/s, separation 21.9 mm |
| Stop at 1.5 m/s | 50 % in 2.5–4 s, 0.1 m/s in 8–12 s | 2.79 s, 10.97 s, monotonic |
| Blades out of water, hands pushing | Δspeed < 0.02 m/s | 0.008 m/s |
| Stability, 10° push | upright ≤ 3 s | 0.72 s |
| Rock wall at 2.5 m/s | ≤ 3 m/s² | 1.839 m/s² over 0.1 s, 2.201 m/s² worst step, bumper 2.231 m/s², final speed 0.001 m/s, yaw 0.021 °/s |
| Current only (0.6 m/s lane edge) | yaw ≤ 10 °/s | 0.65 °/s, drift 0.25 m/s |
| Timestep 72 vs 144 Hz, normal 20 s | speeds within 10 % | 0.105 % (1.500 vs 1.498 m/s) |
| Easy, one relaxed double push (0.4 m in 0.8 s) | +0.6–0.7 m/s | 0.664 m/s (accel 1.30 m/s²) |
| Easy, relaxed pushes 25 /min, 60 s, right hand 10 % short | ≥ 1.4 m/s after 8, ≤ 2.5 m/s, net yaw ≤ 3 °/s | min cycle 1.594 m/s, peak 1.899 m/s, net yaw 0.159 °/s |
| Easy, hardest pushes (0.6 m in 0.4 s), 40 s | ≤ 2.5 m/s, accel ≤ 1.5 m/s² | 2.019 m/s, 1.414 m/s² |
| Easy, full-length strokes (0.55 m in 1 s, 30 /min), 10 strokes | ≤ 2.5 m/s, 0 clamps | 1.753 m/s after recovery, 0 clamps (`EasyRowingTests`) |
| Easy, right hand alone, 6 pushes | 8–25° per push, yaw ≤ 30 °/s | 12.0°, peak 23.1 °/s |
| Easy, backing up (trigger held), 12 pulls | 0.8–1.0 m/s astern, never ahead after 1 s | 0.814 m/s, max 0.988 m/s astern |
| Easy, brake from 1.6 m/s (trigger held, hands still) | < 0.1 m/s in ≤ 4 s, ≤ 3 m/s² | 2.47 s, 1.68 m/s² |
| Limiter clamps, all scenarios | 0 | 0 |
| Physics cost / GC | ≤ 1.0 ms per step, 0 B | 0.180 ms (Mac Editor), 0 B over 600 steps. Quest measurement pending. |

In Sea1, 336 approaches to the buoy and jetty across both sides at four starting distances and seven offsets
peaked at 2.762 m/s² deceleration over 0.1 s. The boat backed away whenever needed. The limiter never engaged.
`Sea1_RowPastBuoyAndJetty_CanBackOutWithoutSpinning` covers the blade catch at a 1.9 m offset.
The Easy rows have no design section of their own yet: their bands are the ones written in `RowingScenarios` /
`EasyRowingTests` (open point, `11-open-questions.md`).

**Predicted for RowBoatEdit1** (boat swap 2026-12-12; not measured — the Editor was not run for this change. Method:
the game's own `HullSections` + `HullForces` code compiled outside Unity and run on the FBX's vertices; a 1-DOF
coast-down with the old proxy and old drag gives 2.78 s / 10.99 s against the measured 2.81 s / 11.01 s, so the
method is good to about 1 %. Bands unchanged.)

| Quantity | Old hull (measured or computed) | RowBoatEdit1, predicted | Band | RowBoatEdit1, measured 2026-12-12 (`RowingScenarioTests` 16/16, VERIFY OK) |
|---|---|---|---|---|
| Proxy: triangles / volume / wetted area at rest | 158 / 1.498 m³ / 2.523 m² | 188 / 1.847 m³ / 2.685 m² | ≤ 200 triangles | 188 / 1.847 m³ / 2.685 m² (builder log) |
| Rest: draft / trim | 0.100 m / 0.15° | 0.106 m / −0.03° (158.8 kg displaced at the design waterline) | 0.08–0.12 m | draft 0.106 m, roll 0.022°, drift 0.000 m/s |
| Hull drag at 1.28 m/s / 2.34 m/s | 51.1 / 95.9 N | 51.1 / 96.0 N | — | — |
| 1 normal double stroke from rest | 0.645 m/s | 0.64–0.65 m/s (same blades, same hull drag) | +0.5–0.7 m/s | +0.648 m/s |
| Normal, 60 s: cruise | 1.28 m/s | 1.27–1.29 m/s | 1.2–1.8 m/s | 1.256–1.259 m/s (max 1.466) |
| Hard, 60 s: peak | 2.34 m/s | 2.33–2.35 m/s | ≤ 2.5 m/s | 2.305 m/s, roll 0.03°, pin drift 0.65 mm |
| Stop at 1.5 m/s: 50 % / 0.1 m/s | 2.81 s / 11.01 s | 2.8 s / 11.0 s | 2.5–4 s / 8–12 s | 2.806 s / 10.986 s |
| Yaw damping (hull + `angularLinear` 320) · blade lever at 0.2 m depth | 372.0 N·m·s/rad · 1.994 m | 367.1 N·m·s/rad · 1.960 m → turn response −0.4 % | — | — |
| One-oar turn | 17.2° per stroke | 17.1° | 15–25° | 17.1° per stroke, comfort yaw 21.7 °/s |
| Pivot: mean while driving / peak | 20.9 / 28.5 °/s | 20.8 / 28.4 °/s | 20–30 °/s / ≤ 30 °/s | 21.0 / 29.0 °/s |
| Not predicted: rest on the lagoon waves (peak yaw was 1.47 °/s, band ≤ 2), current lane, stability, collision, hand separation, Easy rows | — | watch in the final verify: the hull is now asymmetric fore and aft (transom 4–7 cm in the water) | bands unchanged | waves: 0.025 m/s, peak yaw 1.26 °/s, drift 0.002 m/s; stability upright in 0.58 s; rock wall 2.35 m/s² (0.1 s) / 2.75 (single step, bumper touch speed); 72 vs 144 Hz 0.68 %; 0.17 ms/step, 0 B GC |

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

# Gameplay

Every behaviour that matters has a number with a unit. Those numbers become the acceptance tests.

Status: **final for the 24-hour demo** (intro, lighthouse 1, the father's radio, short ending).

Rowing-feel values are targets. If a value measured on the headset differs, Ethan changes it in the tuning table and
writes down the reason.

## Core loop in detail

| Scale | Loop | Demo instance |
|---|---|---|
| 30 seconds | row, listen for the bell, correct course; or grab an object, try it, watch the light respond; ask the father when stuck | scenes 2, 3 and 5 |
| 5 minutes | reach a lighthouse → dock → solve its lighting puzzle → the beam sweeps the sea → find the keepsake → 360° memory | scenes 3 → 8 |
| Full game (vision, not in the demo) | 7 lighthouses, alternating short tasks on rocks at sea and island landings with a puzzle and a memory; changing weather (rain, storm, fog); hints thin out with each light; the last light is lit with the radio silent; the 7 beams are converged with mirrors | slides and docs only |

### Demo flow (GameFlow states)

`Intro → Jump into boat → Rowing tutorial (Grip oars → Go straight → Turn → Praise → Turn around) → Row to lighthouse 1
→ Dock (automatic, jump onto jetty) → Lighting puzzle → Light is lit → Find keepsake → Keepsake → 360° memory → Ending`

| # | Scene | Starts when | Ends when | Duration | Player input |
|---|---|---|---|---|---|
| 1 | Intro | game starts | the player is seated in the boat after the jump effect | 45–50 s | none (cutscene) |
| 2 | Into the boat | jump effect finished | boat has moved ~10 m | 30–45 s | grip oars, row; A to talk |
| 3 | Row to lighthouse 1 | after scene 2 | boat docked | 60–90 s | row; A to talk |
| 4 | Dock, enter lamp room | boat close and slow enough | fade finished | 10 s | none |
| 5 | Lighting puzzle | in the lamp room | wick lit + 3 rings locked + lens facing the sea | 2–3 min | grab, pull, strike, tilt, seat, turn; A |
| 6 | Light comes on | puzzle solved | light music ends | 15–20 s | none |
| 6→7 | Transition | music ends | music box has been in view for ~1 s | 0–40 s | look down under the window |
| 7 | Keepsake | player looks at the music box | key wound one full turn | 30 s | grab box, turn key |
| 8 | 360° memory | keepsake opened | fade back to lamp room | 15 s | none |
| 9 | Short ending | after the memory | title shown | 30 s | none |
| | **Total** | | | **~6–7.5 min** (target 5–7 min; slow players overrun in scenes 3 and 5) | |

## Mechanics

### 1. Rowing with two hands (core action)

- **Player action:** seated, facing the bow. Each hand holds the oar on its own side with Grip. Each oar pivots on a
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

### 2. Rowing tutorial (scene 2, voiced by the father)

There is no tutorial screen: the father teaches each step on the radio. Each line plays automatically **once**. Hint
levels 1–3 play only when the player asks (see the hint rules).

| Step | Father says automatically | Step done when | Hint L1 | Hint L2 | Hint L3 |
|---|---|---|---|---|---|
| 1. Grip the oars | on sitting down: take both oars | both hands holding a handle (Grip) | the oars are right beside you | one handle by each hand | reach each hand to a handle and hold the side button |
| 2. Go straight | once both oars are held: with the blades in the water, push both hands forward evenly | ~3 straight strokes | the blades must touch the water | raise the handles so the blades sink, then push evenly | raise, push forward, press down to lift, pull back, repeat |
| 3. Turn | after ~3 straight strokes: to turn to a side, push harder with the other hand | bow heading changed by ≥ 30° since the step began | the bow has drifted | to go left row harder on the right, and vice versa | row one side only: right hand → bow left, left hand → bow right |
| 4. Praise | after ~6 strokes: praise, plus a memory of the child sitting at the bow watching him row | plays once | — | — | — |
| 5. Turn around | when facing away from the lighthouse for ~10 s: one hand pushes, one hand pulls | bow points toward the lighthouse | you are facing away from the lighthouse | one push, one pull turns the boat | one handle forward, the other back, both blades in the water |

Step 5's line is part of the teaching, so it still plays automatically when the player is heading far off course. It
applies to scenes 2 and 3.

### 3. Navigation (scene 3)

- **Guidance by sound:** a distant bell plays from the direction of the lighthouse and gets louder as the boat gets
  closer. There is no HUD marker.
- **Guidance by sight:** the tower's silhouette and the sunset reflecting on its windows.
- **The father speaks rarely** so the player can focus on rowing:
  1. at the start: the bell is where the lighthouse is
  2. off course for a long time: follow the bell
  3. near a reef (if built): row slowly and go around it
  4. halfway: a memory line ("every night I rowed this very route")
  5. when the lighthouse is clearly visible: almost there
- **Reefs (should, only if time allows):** hitting a rock gently pushes the boat away, with a short strong vibration. Separate
  handling for hull-side and blade hits has been dropped.

### 4. Docking

- No input. The boat docks by itself when the bow is close enough to the jetty and the boat is slow enough. Then the
  jump effect plays: a fade to black, a light vibration on contact and one pulse on the jump, then the player is in the
  lamp room.
- The same jump effect is used in both places: at the end of the intro (jumping into the boat) and when docking
  (jumping onto the jetty).

| Parameter | Value | Unit |
|---|---|---|
| Jump fade to black | 0.5 | s |
| Docking trigger distance (bow → jetty) | ≤ 1.5 | m |
| Docking trigger speed | ≤ 0.8 | m/s |
| Rope mooring | dropped | — |

### 5. Lighting puzzle, lighthouse 1 (scene 5)

**Layout:** the player never has to walk. While seated, everything is within reach: the wick, the rotating lens
frame, the repair table (matchbox, notebook), the mirror catching the sunset through the window, and the tray with the
3 Fresnel rings beside the lamp. The music box sits at the foot of the wall under the window, in darkness until the
light comes on.

**Steps:** steps 1–3 (fire) and 4–6 (rings) can be done in either order. Step 7 needs both.

| Step | Player does | Correct when | Feedback when correct | When not yet correct |
|---|---|---|---|---|
| 0. Enter | sees the dead wick, empty frame, matchbox and notebook on the table, the mirror, the ring tray | looks at the table | father: the wick is out and the frame is empty | — |
| 1. Open the box, get a match | Grip holds the box; the other hand pulls the tray out with Trigger, then picks a match with Trigger | holding a match | tray slides out, light vibration, wood slide sound | no match can be taken until the tray is fully open |
| 2. Strike the match *(red herring)* | drag the match head along the striker | never: the matches are damp | scrape, small sparks that die, vibration in the striking hand | no flame however many strikes; after **2 strikes** the father says the matches are damp but the afternoon sun is still there |
| 3. Mirror onto the wick | Grip the mirror's edge, rotate and tilt so the reflected sunlight rests on the wick; release to keep the angle | light spot on the wick for **~2 s** | wick catches fire with crackling, light falls on the floor, light vibration when the spot touches the wick; father gives a short praise | the spot moves with the mirror so the player can aim it; nothing happens off target |
| 4–6. Seat Fresnel rings 1–3 | Grip a ring by its rim, line up the notch on its rim with the notch on the frame, set it in its groove, release | misalignment below threshold | "clack", light vibration near the fit and a clear one on lock, ring sits firmly; father praises rings 1 and 2; after ring 3 he reminds that the lamp must face the sea | the ring does not lock; a ring dropped out of reach returns to the tray |
| 7. Turn the lens to the sea | Grip the lens frame, turn it until the beam points at the sea; release to keep it | wick burning + 3 rings locked + correct direction | flame flares, light music, the beam sweeps the sea, the sea and light shift from cold to warm, long soft vibration; the father stays silent. Event **Light is lit** | the beam hits the wall, not the sea |

**Order mix-ups:** with all 3 rings in but no flame, the father says the lens is ready but the lamp has no fire, then
uses the hints for steps 2–3. With the flame lit but rings missing, he says there is fire but the lens is missing,
then uses the hints for steps 4–6.

**Red herring (should, only if time allows):** the keeper's notebook. Grip to hold it, Trigger in the other hand to turn pages. The
handwritten pages hold no puzzle hints. The oil can and cloth are decoration only. The focusing glass and focus slider
have been dropped.

| Parameter | Value | Unit |
|---|---|---|
| Mirror spot dwell on the wick | 2 | s |
| Mirror spot hit radius on the wick | 3 | cm |
| Ring alignment threshold (position / angle) | 1.5 / 10 | cm / ° |
| Lens direction threshold (beam vs. sea direction) | 10 | ° |
| Ring orientation cue | a notch engraved on the ring's rim lines up with a notch on the frame | — |
| Match spark duration before it dies | 1 | s |
| Strikes before the father mentions the sun | 2 | strikes |
| Object out of reach returns to its place after | 3 | s |

**Cut plan:** if the puzzle is not done by 09:00, cut to 1 Fresnel ring. If it is still not done, drop step 7
(the lamp faces the sea by itself).

### 6. Keepsake: music box (scenes 6→7)

- **Before the light is lit:** the box is in darkness, not visible and not grabbable.
- **When the light comes on (scene 6):** music plays first and the father is silent for a few seconds. Then he says he
  left something for the player in this room and tells them to look below the window.
- **Transition 6→7:** the beam reveals a small wooden box at the foot of the wall under the window. Players usually keep
  watching the beam out at sea, so they need to look down. Scene 7 starts once the box has been in view for **~1 s**.
  If the player asks, the father gives hint level 3 straight away ("look at the foot of the wall right under the
  window, there is a small wooden box").
- **Scene 7:** the father recognises it ("Do you remember this music box?"), then **3 s** later says "wind it up".
  Grip holds the box, Trigger grips the key on its side (one rotation axis). Each notch clicks and vibrates. **One full
  turn** starts the tune. About **5 s** later it fades into the memory.

### 7. 360° memory (scene 8)

- **The scene:** the lamp room when the child was five, with all 7 lights burning out at sea (in the present all are
  dark). Sounds of the present fade out, the music box tune plays underneath, and the father's voice comes in 3D from
  a point in the scene, clear and warm with no radio static.
- **Story beat 1/7:** the child's first night in the lamp room and why the father went out every night ("so people at
  sea know the way home"). It ends with: since you left, every night I light the lamp I think of you.
- **Format:** an image or video on the skybox, ≤ 4K (H.265 for video). Fade in and out. The camera is never moved.
  How it is made: Rose, with Ethan advising.
- **Cut plan:** a still image if the memory is not done by 14:00.

### 8. Short ending (scene 9)

The beam lights the sea. A ship heading for a reef sees the light, turns away and sounds its horn twice in thanks.
The father says the ship avoided the rock thanks to the light the player just lit, and that keeping the flame means
keeping others safe. His last line: six more lights to go, and he believes the player can light them. The radio fades
out and the title appears. The stormy night is not mentioned.

### 9. The father's radio (AI support feature)

- **Player action:** hold **A** to talk, release to send. The radio does not need to be held and works from scene 2.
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
  a small light on the radio while listening and while the father speaks, a short burst of static before each line.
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
| Idle check-in | no progress for 20 s → the father does **not** hint, only checks in (3 lines, rotated) | 20 s |
| Second check-in | another 40 s after the first; then silence until the player asks or reaches a new step | max 2 per step |
| Level 3 variety | each level 3 line has at least 2 wordings | ≥ 2 |
| Across lighthouses (full game) | hints thin out with each light; the radio is silent at the last one | — |

## Controls and interactions

One job per button.

| Action | Controllers (Quest 3) | Hands | Notes (seated) |
|---|---|---|---|
| Grab / release objects (oars, radio, matchbox, mirror, Fresnel rings, lens frame, music box, notebook) | Grip: hold to grab, release to let go | not in the demo | outline highlight when a hand is near; a released oar rests on its oarlock; an object dropped out of reach returns to its place |
| Row | move the oars physically while gripping | — | no button |
| Fine actions: pull the matchbox tray, pick and strike a match, grip the music box key, turn notebook pages | Trigger | — | |
| Talk to the radio | hold A, release to send | — | does not need the radio in hand; from scene 2 |
| Look around | turn the head; snap turn with the right stick (optional) | — | vignette while turning |
| Left stick | unused in the demo | — | reserved for teleport in the full game; rowing fallback |
| Pause / menu | Menu | — | volume and comfort settings here |
| Controller hints | a Quest 3 controller icon with the button to press, shown next to an object the first time it is grabbed (oars, mirror, Fresnel ring, music box) | — | replaces a tutorial screen |

## Progression and economy

- **No currency, inventory or score.** Progress is the number of lights lit (1 in the demo, 7 in the full game).
- **Each light lit** reveals one keepsake, unlocks one 360° memory (one diary beat), warms the sea's colour and makes
  the father's hints sparser.
- **Keepsake per lighthouse (full game):** 1 music box, 2 small carved oar, 3 ship's bell, 4 old photo, 5 boat
  ticket, 6 bundle of unsent letters, 7 diary.
- **Save:** not in the demo (one 5–7 min run).

## Feedback matrix (game feel)

Haptic amplitudes are on a 0–1 scale.

| Player action / event | Visual | Audio | Haptic (amp, ms) |
|---|---|---|---|
| Hand near a grabbable | outline highlight | — | — |
| Grab object | — | grab sound | 0.2, 20 ms |
| Blade enters water | splash, ripple at the blade | water at that blade, scaled by force | 0.4–0.8, 40 ms, that hand only |
| Blade pulling | ripple trail | water rush ∝ force | continuous 0.1–0.4 ∝ blade force, per hand |
| One-side stroke (turn) | bow turns by the force difference | stronger splash on that side | stronger on the rowing hand |
| Turn on the spot | boat pivots around its middle; vignette | splashes on both sides | both hands, opposite strokes |
| Boat hits rock | boat bounces back gently | wood on rock | 0.8, 80 ms |
| Docking contact / jump | fade 0.5 s | hull on wooden jetty; "thud" on the jump | 0.3, 40 ms + one pulse 0.5, 60 ms |
| Talk to radio (A down / up) | small light on the radio | click, static while waiting | 0.2, 20 ms at start and end |
| Father speaks | radio light on | short static, then his voice from the radio (3D) | — |
| Matchbox tray opens | tray slides | wood slide | 0.2, 30 ms |
| Strike match | small sparks, no flame | scrape, sparks, fizzle | 0.3, 40 ms, striking hand |
| Mirror moving | reflected spot follows the mirror | mirror joint creak | — |
| Mirror spot on the wick | wick catches fire, light falls on the floor | crackle | 0.2, 40 ms |
| Fresnel ring near the fit / locked | ring settles in its groove | "clack" on lock | 0.15, 20 ms near; 0.6, 50 ms on lock |
| Lens frame turned / correct direction | beam sweeps with the frame | joint turn | 0.4, 40 ms when correct |
| Light is lit | flame flares, beam out to sea, sea shifts cold → warm | flame bursts, light music swells then settles | 0.3, 600 ms long and soft |
| Music box key notch | — | click per notch, then the tune | 0.15, 15 ms per notch |
| Enter / leave memory | fade | present sound fades, father's voice in 3D | — |

## Comfort (gameplay-facing)

| Measure | Value |
|---|---|
| Rowing faces forward, gradual acceleration, hull acts as a fixed cockpit | — |
| Speed cap / yaw cap | 2.5 m/s / 30 °/s |
| Vignette while turning | on |
| Snap turn | optional, right stick |
| Rowing assist | option |
| Camera never bobs with waves | — |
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
| Mirror / ring / lens thresholds | 3 cm / 1.5 cm and 10° / 10° | starting value |
| Haptic amplitudes and durations | as in the feedback matrix | starting value |
| Radio timeout | 4 s | starting value |
| Jetty → lighthouse 1 distance | 110 m | starting value |

# Concept

Status: approved 2026-12-11 (decision log)

Working title: **Mist & Oar** (placeholder until the user picks a name).

## Pitch

The player is a lone lantern-keeper in a small wooden boat who paddles through a flooded, misty karst valley and
solves puzzles of water — currents, water levels, floating things and light — with the paddle and their own hands,
to relight the old beacon lanterns and reopen the valley's waterways.

The valley was once a living network of channels, locks and lantern-lit grottoes; the lanterns went dark and the
water stopped flowing where it should. Each lantern sits behind a water problem: a gate that holds the level too low,
a current that pushes the boat away, a raft blocking a cave mouth, a dark tunnel. The hook: **the paddle that moves
you is also the tool that solves the puzzle** — you push a raft with it, hook a floating crate, splash a float
switch, brace against a current, or let go of it to turn a sluice wheel by hand. The game is calm, quiet and
tactile: no combat, no timers, no death.

## Why VR

- **Hands and body:** paddling is a real two-handed motion with direction, force and rhythm; on a flat screen it is a
  button. Steering by choosing the side and strength of the stroke only works when the hands do it.
- **Physical puzzles:** every puzzle action is done by hand — hooking, pushing, turning a wheel, pulling a rope,
  lifting a lantern. Solutions are found by trying things with the paddle, not by selecting options.
- **Scale and presence:** limestone cliffs 50–150 m high above a 3 m boat, cave arches overhead, mist at water
  level. Sitting low on the water at real scale is the experience a monitor cannot give.
- **Reading water:** the player looks down at the current, sees floating leaves drift, feels the boat drift and the
  blade drag in the haptics. The puzzle information is in the world, not in a HUD.

## Design pillars (3, ranked)

| # | Pillar | Means we do | Means we do NOT |
|---|---|---|---|
| 1 | **The paddle is everything** | the player moves only by paddling (or by pulling a rope / pushing off a wall by hand); the paddle also pushes, hooks, braces and splashes; puzzle actions are physical | stick locomotion or teleport as the default way to move; buttons that trigger puzzle actions; floating "use" prompts |
| 2 | **Water is the puzzle** | every puzzle is built from water behaviour: current, level, flow between basins, floating, waves, light on water | puzzles unrelated to water (code locks, sliding tiles, symbol panels, inventory combination) |
| 3 | **Calm presence** | no timer, no fail state or death, guidance by landmarks / light / sound, long quiet views, soft ambient audio | combat, chases, time pressure, HUD markers or arrows, fast scripted set-pieces |

When pillars conflict the higher one wins (e.g. a puzzle that is calm but solved through a menu breaks pillar 1 and
is redesigned).

## World and mood

- **Place:** an original flooded karst valley — towering limestone towers and cliffs rising straight out of jade
  water, narrow channels between them, old stone locks and wooden sluice gates, rope ferries, stilt huts, lantern
  posts, grottoes you paddle into. Inspired by real karst landscapes in general, not by any specific game.
- **Scale:** boat 3.0 m long, player eye at ~0.9 m above water (seated); channels 4–10 m wide; open lagoons 60–150 m;
  cave arches 6–20 m high; cliffs 50–150 m. Landmark beacons visible from 300 m+.
- **Time of day per chapter (starting point):** tutorial cove at dawn (thick mist, soft cold light) → chapter 1
  morning (mist lifting, clear jade water) → chapter 2 golden afternoon (warm low sun, long shadows) → chapter 3 dusk
  into night (lantern-lit grottoes, stars). Lighting a chapter's beacon moves the day forward (through a fade).
- **Sky:** soft, hazy, pastel; sun low most of the time; clouds as high thin layers and mist banks, not storms.
- **Water:** calm surface with small ripples (no ocean waves); clear and green-tinted in the shallows (visible
  stones and weeds), darker in deep water; currents visible as flow lines, foam streaks and drifting leaves/petals;
  ripples and drips from the paddle.
- **Palette words:** jade and teal water, limestone grey-white, moss and fern green, weathered wood brown, amber
  lantern light, peach and lavender sky. Readable, slightly stylized (painterly, simplified shapes), not
  photorealistic — chosen for a mobile GPU and for puzzle readability.
- **Sound:** paddle dip and drip, wood creak of the boat, birds and insects by time of day, distant waterfalls,
  echo inside caves, wind chimes near lanterns; no constant music — short musical motifs when a lantern lights.

## Core action

**Rowing a small boat, seated, facing the bow, with two oars pinned in oarlocks** (push rowing; changed by the
user 2026-12-12 from the 2026-12-11 single-blade paddle — decision log).

- **How:** left hand = left oar handle, right hand = right oar handle, always held (no button); the oars cannot leave
  their oarlocks. Pushing the handles toward the bow with the blades in the water drives the boat forward; one oar
  turns it away from that side; push one / pull the other pivots; pulling both brakes. Physics comes from blade
  velocity through the water, not from a canned animation.
- **What makes it satisfying:** immediate, proportional response (a strong stroke clearly surges the boat), haptic
  "bite" when the blade enters the water and resistance while it pulls, drip and swirl visuals, a gentle glide after
  the stroke.
- **Feel targets (starting point, tuned in Foundation):**
  - one full stroke: +0.5–0.7 m/s; cruising speed 1.2–1.8 m/s; hard cap 2.5 m/s
  - glide with no input: 1.5 m/s → 50 % in 2.5–4 s, → 0.1 m/s in 8–12 s (decision log 2026-12-11)
  - turn: 15–25° per one-side stroke; yaw rate cap 30°/s
  - currents: up to 0.8 m/s, straight or gently curved, never spinning the boat faster than 10°/s
  - boat pitch/roll from water: ≤ 2° (comfort); no camera bob
- **Secondary actions:** hook / push floating objects with the blade; release the paddle (it stays in a holder or
  floats tethered) to grab with a free hand: sluice wheels, ropes, lantern lids, levers, pushing off a wall.

## Player and sessions

- **Target player:** players who like calm puzzle and exploration games; VR beginners to intermediate; seated play
  (a chair without armrests recommended so the paddle can reach both sides). Standing is allowed, the boat height
  recenters to it.
- **Session length:** 20–30 min (one chapter); total playtime of v1: ~2 h.
- **Comfort rating aimed for:** Comfortable → at worst Moderate (self-driven boat motion only; see `07-comfort.md`).
- **Accessibility (starting point):** one-arm / assisted paddling option (trigger pull = stroke) as a comfort and
  accessibility setting, not the default; subtitles for any text; left-handed paddle grip works naturally.

## Core loop (sketch — worked out in the Gameplay phase)

| Scale | Loop |
|---|---|
| 30 seconds | paddle, look at the water, nudge an object or turn a mechanism, watch the water respond |
| 5 minutes | reach a dark lantern blocked by a water problem (level too low, current too strong, path blocked, cave too dark), read the space, try things, solve it; the lantern lights and a new channel opens |
| Session | a chapter: one area of the valley with 4–6 lanterns, ending with its beacon lighting a landmark seen from afar; the day moves forward |

## Fun hypothesis (sketch — tested in the Gameplay phase)

"Players will enjoy solving water puzzles with the paddle because the same physical action that moves them also
solves the puzzle, and the water's response is visible and felt."

Measured in playtest by (starting point): 4 of 5 testers solve the first 3 puzzles without hints, each in ≤ 5 min;
4 of 5 use the paddle for something other than moving without being told; median "fun" rating ≥ 4/5; no tester
reports more than mild discomfort.

## Target and platform

Chosen by the user 2026-12-11: **Quest standalone (`quest`)**, Quest 3 / 3S, **72 Hz** (90 Hz if the budget
allows after Foundation measurements). Reason: development happens on a Mac, and Quest standalone can be built and
measured from a Mac over adb (PC VR evidence needs a Windows PC); a calm stylized look fits a mobile GPU; the boat
physics is light (one rigid body, a few floating props). Risks: transparent water, mist and fog on a tile-based GPU —
measured early in Foundation.
Stores: none for now (release is an optional last phase).
Input: controllers (hand tracking later — gripping a paddle without controllers is a known weak spot).

## Scope of v1 (the first complete game)

| Must (v1 blockers) | Should | Later (cut first) |
|---|---|---|
| Physics boat + two oars in oarlocks with tuned feel and haptics | Rope ferry and push-off-the-wall movement | Hand tracking |
| Water rendering: calm surface, shallows, visible currents, paddle ripples | Time of day changing per chapter | More chapters / puzzle editor |
| Puzzle mechanics: currents, water level between basins via sluice gates, floating objects (push / hook), lanterns (light) | Dark cave chapter lit by lanterns | Photo mode, collectibles |
| Tutorial cove + 3 chapters, 15 puzzles | Soft hint system (environmental: a lantern glows toward the next goal after a while) | PC VR build |
| Save per lantern, pause on focus loss, recenter, fades | One-arm / assisted paddling option | Time-trial or free-paddle mode |
| Menus: start, continue, settings (comfort, audio, handedness) | Localization: English + Vietnamese | Story told by voice |

**Content counts (starting point):** 1 tutorial cove + 3 chapters, 15 puzzles (5 per chapter), ~2 h of play;
1 boat, 1 paddle, ~40 unique props (gates, wheels, rafts, crates, lanterns, huts, rocks, plants), 4 sky/light
setups; no animated characters, no voice acting; text in English (+ Vietnamese as Should). Story told through the
environment only (worked out in the Story and content phase).
**Team:** agents + the user. Target dates per gate: set with the user after the concept is approved.

## Comparable games (references, not copies)

| Game | What we learn from it | What we do differently |
|---|---|---|
| Kayak VR: Mirage | how good VR paddling feels: blade resistance, glide, beautiful water | not a race or sightseeing tour: the paddle is a puzzle tool; stylized look for Quest |
| The Room VR: A Dark Matter | tactile puzzles done by hand, satisfying mechanisms | puzzles are about water and space, solved from a moving boat in an open world |
| The Witness | environmental puzzles taught without words, landmarks as guidance | physical, not panel-based; one water system instead of many puzzle grammars |
| Moss | calm presence, a world you lean into | first person in the world, the player's own body is the actor |

## User decisions (2026-12-11)

1. World: the misty flooded karst valley with lanterns.
2. Paddle: two-hand single-blade canoe paddle, seated, facing forward (2026-12-12: replaced by two oars in oarlocks, push rowing facing the bow).
3. Target: Quest standalone, 72 Hz (`.claude/project.env`).
4. Scope: small, ~2 h — tutorial cove + 3 chapters, 15 puzzles.

Decided here (no need to ask): seated play posture; no combat / no fail state; fun hypothesis thresholds above as a
starting point; story only through the environment in v1.

## Top risks

Listed in `11-open-questions.md` with the spike that answers each.

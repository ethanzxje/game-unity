# Content

## Structure

The demo is one continuous run of about 5.75–8.5 min (total length target, user 2026-12-12, intro cut to 35 s; the submission text says 5–7 min, and slow players overrun in levels 2 and 3). Its levels follow the full game's
loop once: row to a lighthouse, light it, open the keepsake, live the memory.

| # | Level / chapter | Goal | New mechanic or twist | Length (min) | Status (todo / greybox / art / final) |
|---|---|---|---|---|---|
| 1 | Intro: the father's house at sunset | understand the goal: the 7 lights are dark, carry on the father's work, the radio can be asked | the radio comes alive with the father's voice; a cut scene with fixed viewpoints and no figure, the radio on the father's desk comes alive | 0.75–0.85 | greybox |
| 2 | Open sea: home jetty → lighthouse 1 | row to lighthouse 1 and dock | two-hand rowing taught by the father's voice; navigation by a bell, not a marker; the AI radio opens | 1.7–2.4 | todo |
| 3 | Lamp room of lighthouse 1 | light the lamp, then find and wind the music box | the damp match (red herring) → sunlight through a mirror; Fresnel rings; the light reveals a hidden keepsake | 2.75–4.5 | todo |
| 4 | Memory: the lamp room, years ago | live the first 360° memory of the father | 360° memory with his voice in 3D, clear of radio static | 0.25 | todo |
| 5 | Ending: the light at work | see why the light matters | a ship turns away from a reef thanks to the light the player lit | 0.5 | todo |

**Full game (outside the demo):** 7 lighthouses, each with its own kind of lighting puzzle. Stops alternate between a
short task on a rock out at sea and an island landing with a puzzle and a keepsake. The weather changes along the way
(calm sunset, rain, storm, fog). The father's hints thin out with each light, and the radio is silent at the last one.
At the end, the player turns mirrors so the beams of all 7 lit lighthouses converge and light up the whole sea.

## Per level

Playspace for every level: **seated**, using a chair without armrests so both oars can reach. The player never has to
stand up or walk. Every object they use is within the 0.7 m seated reach. Exception: the lamp room (§3), where the
player stands and walks (user 2026-12-12).

### 1. Intro: the father's house at sunset

- **Path and sightlines:** there is no player path. The intro is a **cut scene built in Unity** (real-time; a 360°
  video version was dropped 2026-12-14, decision log), seen from
  **fixed viewpoints** (user decisions 2026-12-12; not a 360° video, not first person, no character figure; nobody
  lifts the radio). It is a short sequence of fixed viewpoints joined by fades. The player's head
  stays tracked so they can look around freely, their virtual hands are hidden, and the camera never moves, rotates
  or pans on its own. The viewpoint changes only while the screen is black.
  1. From the house's porch: the sea at sunset, with all **7 lighthouses** visible on the horizon (170–300 m, inside
     the fog end) and all dark.
  2. Inside the father's room, a fixed viewpoint 1.7 m from the desk front, from the side: the old radio on the
     desk clicks on by itself.
  3. (Optional) a crack opens in the floor.
  4. Fade to black with a light vibration: the jump into the boat.
- **Beats:**
  1. Radio click → static → the father's voice, as if writing to his child: welcome home.
  2. The seven lights are dark and ships have nothing to guide them; carry on my work.
  3. Take the radio with you and ask me if you need anything.
- **Ends when:** the player is seated in the boat. From now on the radio stays with the player; there is no separate
  pick-up step.
- **Length:** 33–37 s (timeline 35 s: lines back to back, limited by 20 s of placeholder voice). Target: the player understands the goal within 60 s.
- **Checkpoint:** none (the demo has no save, see Checkpoints and save points).
- **Art:** sunset, warm low sun, cold sea; the father's room in weathered wood with the radio on the desk; the 7
  lighthouses as dark silhouettes; no character figure.
- **Audio:** distant waves heard from inside the house, a soft sunset wind, slow quiet intro music (guitar or piano),
  the radio click, static then the father's voice, wood cracking (optional), a thud and creaking wood on the jump.

### 2. Open sea: home jetty → lighthouse 1

- **Map:**

| Element | Position | Size / notes |
|---|---|---|
| Boat start | beside the home jetty, bow pointing at lighthouse 1 | — |
| Lighthouse 1 | **110 m** straight ahead of the boat start | rocky islet ~20 m across; tower 25 m high; a wooden jetty on the side facing home |
| Bell | on lighthouse 1's jetty | audible from the start, louder as the boat gets closer |
| Reef cluster (should) | 55 m along the route, 6 m left of the straight line, rocks visible above the water | the straight line stays clear; the reef rewards steering without blocking the route |
| Ending reef | 150 m beyond lighthouse 1, out to sea in the beam's direction | used only in the ending |
| Lighthouses 2–7 | dark silhouettes on the horizon, 400–1,500 m away, in different directions | not reachable in the demo |
| Intro porch shot | 3 dark lighthouses at random places each load: lighthouse 1 nearest the house (105–140 m), two more 200–300 m away, far from it (decision log 2026-12-12) | the rest of the seven are out of sight |
| Sun | low in the west, behind lighthouse 1's lamp-room window | warms the scene and powers the mirror puzzle |

- **Player path:** a straight row of 110 m at the 1.5 m/s cruise speed (~73 s), with an optional small detour around
  the reef cluster. If the player turns away from the lighthouse for ~10 s, the father teaches how to turn around.
- **Landmarks and guidance:** the bell from the direction of the lighthouse; the tower's silhouette; sunset light
  reflected on the lamp-room windows. No HUD markers.
- **Beats in order:**

| # | Trigger | Beat (the father on the radio) |
|---|---|---|
| 1 | seated in the boat | take both oars |
| 2 | both oars held | with the blades in the water, push both hands forward evenly to go straight |
| 3 | ~3 straight strokes | to turn to a side, push harder with the other hand |
| 4 | ~6 strokes | praise, and a memory: as a small child you used to sit at the bow and watch me row |
| 5 | boat facing away from the lighthouse for ~10 s | to turn around, one hand pushes and one pulls |
| 6 | ~10 m rowed (start of the crossing) | listen to the bell; that is where the lighthouse is |
| 7 | off course for a long time | follow the bell |
| 8 | near the reef cluster (should) | row slowly and go around it |
| 9 | halfway | every night I rowed this very route |
| 10 | lighthouse clearly visible | almost there |
| 11 | docking | this is the first light, the one I lit first every evening |

The rowing tutorial is beats 1–5 (30–45 s); the crossing is beats 6–10 (60–90 s). Rowing numbers, hint levels and
docking thresholds are in the gameplay doc.

- **Ends when:** the boat docks by itself (bow ≤ 1.5 m from the jetty, speed ≤ 0.8 m/s), the jump plays (0.5 s fade,
  light vibration) and the player is in the lamp room.
- **Checkpoint:** none.
- **Art:** calm sea at sunset with small waves, a cold palette (deep sea blue `#032141`, mist violet `#807CA8`); low-poly
  rocks; the lighthouse and jetty in weathered stone and wood.
- **Audio:** waves louder near the hull; wind from a fixed direction; oar splashes at each blade, scaled by force; the
  bell, louder as the boat gets closer; quiet rowing music under the waves; short static before each line of the
  father; on the reef, a short wood-on-rock knock; on docking, the hull against the wooden jetty and a thud on the jump.

### 3. Lamp room of lighthouse 1

- **Layout (player on foot in the modeler's lamp room v4, interior Ø 4.4 m, starting 1.55 m from the lens axis facing it; Unity metres, lens on
  the axis, door on +Z, angle from +X toward +Z, `LampRoomLayout`):**

| Object | Position | Notes |
|---|---|---|
| Player start | the model's `Spawn_Point`: on the axis' +Z side, 1.55 m out (0, 0, 1.55), facing the lens; the door is behind them (r 2.2 m) | walks with the left stick, 1.4 m/s (`02-gameplay.md` 4b) |
| Lamp with wick, inside the rotating lens frame | on the axis, the vendor lens Ø 1.5 m (0.86 – 2.86 m), wick 1.86 m above the floor | wick dead at the start; the lens has a Ø 45 cm hole (centre 0.72 m from the axis, 1.86 m up) that faces a random direction around the room at load (`lensHoleRandom`; off = the door); the lens column (r 0.85 m) is solid |
| Display table (model, `LR_TableWood`) | 51°, r 1.81 m (1.14, 1.41), top 0.52 m, 1.1 × 0.52 m, against the wall left of the door; front edge 1.55 m from the axis | holds the 3 nested lens pieces `Prop_SpareLens_L/M/S` (Ø 45 / 31 / 18 cm) in a row along its length, where the model puts them; each is set into the lens' hole, into its own slot, in any order (lamp room v4, user 2026-12-12). `PuzzleLens` is no longer placed |
| Repair table: matchbox, radio, keeper's notebook | 330°, r 1.86 m (1.61, −0.93), top 0.74 m, 0.6 × 0.5 m, front toward the lens | the oil can on the table is decoration only; 0.79 m between its front and the lens column |
| Mirror on a swivel stand | 203°, r 1.9 m (−1.75, −0.74), mirror centre 1.1 m | in the beam of the window pane centred on 202.5°: catches the low sunset sun |
| Sun window | the pane centred on 202.5° (0.86 m wide, 0.93 – 2.94 m) | lets the sunset light in |
| Sea-facing window | the panes behind the lamp (−Z), facing the ending reef | the beam goes out through it |
| Music box | on the model's shelf (1.2 × 0.3 m, top 0.8 m, centre 149°) at `MusicBox_Socket`: 160°, r 2.07 m (−1.95, 0.70) | in darkness and not grabbable until the light comes on |

- **Puzzle beats in order** (steps 1–3 and 4–6 can be done in either order):
  0. Enter: the father notices the wick is out and the frame is empty.
  1. Open the matchbox and take a match.
  2. Strike the match: sparks, no flame (red herring). After 2 strikes the father says the matches are damp but the
     afternoon sun is still there.
  3. Tilt the mirror so the sunlight rests on the wick for 2 s: the wick catches fire. A short praise.
  4–6. Set the 3 Fresnel pieces (L, M, S, in any order) into the hole of the lens. A short praise after pieces 1 and 2; after piece 3 the father reminds the player that
     the lamp must face the sea.
  7. Turn the lens frame so the beam points at the sea. The father stays silent.
- **Light comes on (15–20 s):** the flame flares, the beam sweeps out to sea through the window, the music swells,
  and the sea and light shift from cold to warm. After a few seconds of silence the father says he left something
  for the player in this room and to look below the window.
- **Transition (0–40 s):** the beam reveals a small wooden box on the shelf. The father says nothing unless
  asked. The level moves on when the box has been in view for ~1 s: the **look at keepsake** event (`KeepsakeSeen`)
  moves the chapter from finding the keepsake to the keepsake scene.
- **Keepsake (30 s):** the father: "Do you remember this music box?" Then, 3 s later, "Wind it up." One full turn of
  the key starts the tune, and ~5 s later the scene fades into the memory.
- **Length:** puzzle 2–3 min; with the light, the transition and the keepsake, 2.75–4.5 min.
- **Checkpoint:** none.
- **Art:** a cold, dim room at the start, with only a streak of sunset light coming through the west window; warm amber
  once lit (lamp yellow `#F4C66B`, amber `#B87936`); handwritten notebook pages with no puzzle hints; the notches on
  the rings and the frame must read clearly at arm's length.
- **Audio:** wind through the door gaps and the sea echoing inside; the matchbox tray sliding; the scrape and sparks
  of the match; the mirror's swivel creak; the wick crackling as it catches; a "clack" for each locked ring; the lens
  frame turning; the flame bursting and the light music; music-box key clicks, then the tune.

### 4. Memory: the lamp room, years ago

- **What the player sees:** the same lamp room at night when the child was five, as a 360° image or video around the
  player's seat. Out at sea, **all 7 lighthouses are burning** (in the present they are all dark).
- **Beat:** story beat 1 of 7 (see Narrative). The father's voice comes from a fixed point in the scene, clear and warm,
  with no radio static, over the music box tune.
- **Ends when:** the scene fades back to the lamp room.
- **Length:** 15 s.
- **Art:** night palette with the 7 lights glowing on the horizon; ≤ 4K, 2:1 equirectangular.
- **Audio:** present-day sounds fade out; the music box tune underneath; the father's 3D voice; a quiet, distant night
  sea.

### 5. Ending: the light at work

- **What the player sees:** from the lamp-room seat, looking out of the sea-facing window, the beam sweeps the sea. A
  ship is heading for the ending reef 150 m out. It sees the light, turns away and sounds its horn twice. Then the
  radio fades out and the title appears.
- **Beats:** the father says the ship avoided the reef thanks to the light the player just lit, and that keeping the
  flame means keeping others safe. His last line: six lights to go, and he believes the player can light them.
  The stormy night is never mentioned.
- **Length:** 30 s.
- **Art:** warm sea under the beam; the ship as a simple silhouette with lit windows; title card.
- **Audio:** orchestral ending music peaking as the title appears; the ship's horn; calm waves; radio static stopping
  completely on the title.

## Checkpoints and save points

- **Demo:** no save. It is one 5.75–8.5 min run. The Menu button pauses, and taking the headset off pauses too.
- **Full game:** the game saves each time a lighthouse is lit. Continuing resumes in the boat at that lighthouse's
  jetty.

## Narrative

### Premise

The player is the child of a lighthouse keeper who has died. They left the island years ago and have now come home.
All seven lighthouses the father kept are dark. Using his old radio, which speaks with his voice rebuilt from his
diary, the player rows out to relight them one by one. With each light they find a keepsake and a memory, and slowly
understand why he rowed out every night, who found their way home by his light, and how he thought of them while they
were away. The message: keeping the light means keeping others safe, and carrying that light on.

### Characters

- **The child (the player):** never named, never seen. Grew up on the island and left for the mainland. Everything is
  done with their own hands.
- **The father (voice only):** 55–65, a quiet man of few words, warm and patient. He talks in images of sea, wind and
  lamplight, and is awkward with tender words, so he says them indirectly. He never rests until the lamp is lit. He
  calls the player "con" and himself "cha". Slow, short sentences with pauses, often opening with "Ừ…". One regional
  voice is kept for the whole game.
- **What the father knows:** only what is in his diary (the seven lights, the rowing route, how to repair the lamps,
  the child's childhood, the day they left, the years he missed them) and which step the player is on. He does not
  know the child's life on the mainland. The diary stops before the stormy night, so he cannot tell what happened then.
- **The mother and the rest of the family:** left out of the demo. If asked, the father gently says that story is on
  another page.

### Story beats (one per lighthouse, each with a keepsake)

| Lighthouse | Story beat | Keepsake | In the demo |
|---|---|---|---|
| 1 | The child's first night in the lamp room: he winds the music box, the child counts all seven lights, asks why he goes out every night ("so people at sea know the way home") and falls asleep on his shoulder | music box | yes |
| 2 | The child learns to row, rows crooked, the boat spins and he laughs | small carved oar | no |
| 3 | A ship lost in fog finds its way home by the light and the captain comes to thank him; this is why he keeps the lights | ship's bell | no |
| 4 | The day the child was born, he lit the lamp earlier than usual | old photo | no |
| 5 | The day the child left, he did not hold them back, only stood on the jetty until the boat was out of sight | boat ticket | no |
| 6 | In the years apart, every night he lit the lamp he thought it was guiding the child | bundle of unsent letters | no |
| 7 | The last page: the farthest light is old and he plans to repair it before storm season; nothing after that | the diary | no |

**Kept back from the player:** what happened on the stormy night, the content of lighthouses 2–7 and the full game's
ending.

### How the story is delivered in VR

- **The radio, held by the player:** the father's lines play from the radio's speaker in 3D, with short static before
  each line. There is no narrator and no voice from nowhere. Scripted lines play at the beats listed per level, and the
  player can ask him anything by holding A (see the gameplay doc for intents and hint rules).
- **Objects:** keepsakes, the notebook's handwritten pages and the lamp room itself tell the story. The keepsake is
  revealed by the light the player has just lit.
- **360° memories:** entered through a keepsake, with a fade in and out. The father's voice comes from a point inside
  the scene. The camera is never moved.
- **The sea:** the 7 lighthouses dark in the present and burning in the memory; a cold sea that warms when a light
  comes on; the ending's ship.
- **No camera takeover:** the intro (a Unity cut scene with fixed viewpoints) and the ending are fixed viewpoints joined by
  fades, always head-tracked, never panned or rotated for the player.
- **Subtitles (should):** the father's lines as subtitles anchored in the world, never stuck to the player's face.

Voice lines and text live in the string tables (see the UI/UX doc). The father speaks English; the player may speak
English.

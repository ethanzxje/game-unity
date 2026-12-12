# Concept

Title: **The Seven Lights: A Keeper's Story**
Genre: VR narrative puzzle-adventure / role-playing (seated, calm, healing).

## Pitch

You play the child of a lighthouse keeper who has died. You come home to his small island and find that all
**seven lighthouses** out at sea have gone dark, so ships have no light to guide them. You pick up your father's old
radio, get into his rowing boat and row out with your own two hands to relight the lights one by one, as he did every
night.

At each lighthouse you solve a hands-on puzzle to light the lamp, then find a keepsake he left there. Opening it
takes you into a 360° memory of him. Bit by bit you learn why he rowed out every night, who found their way home by
his light, and how he thought of you during the years you were away.

The hook is **the father's radio, powered by conversational AI**. His voice is rebuilt from the diary he left behind.
You ask him anything out loud and he answers in character, in his own voice. He helps when you are stuck, remembers
things with you, and talks less with every light you relight. At the last lighthouse the radio goes silent and you
light it by yourself.

## Why this idea (problem → answer)

- VR lets players live inside a game world and move as they do in real life. Players love that kind of role-play.
  Moss is the reference: 160+ awards and nominations, 7,000+ five-star reviews.
- But characters in VR games only speak lines from a script. They cannot hold a real conversation, and that breaks
  immersion.
- The Seven Lights puts AI into VR. The father listens and answers what the player actually asked, grounded in his
  diary, so each playthrough is different.

## Why VR

- **Hands and body:** you row with real two-handed strokes, seated. Each stroke moves the boat over the waves, around
  reefs and through mist. When you reach a lighthouse, you feel that you rowed there yourself.
- **Physical puzzles:** you light the lamp by hand. You open a matchbox, strike a match, tilt a mirror to catch the
  sun, seat lens rings and turn the lens frame. Nothing is picked from a menu.
- **Presence and voice:** you talk out loud to the radio and the father's voice answers in 3D from the radio itself.
  In the memories, his voice comes from a place in the scene around you.
- **Healing through motion:** the player moves their body through rowing and relaxes to the rhythm of the oars and the
  sound of the sea.

## Design pillars (ranked)

| # | Pillar | Means we do | Means we do NOT |
|---|---|---|---|
| 1 | **Your own hands relight the light** | row with two hands to move; every puzzle step is a physical action (grip, pull, strike, tilt, seat, turn) | stick locomotion as the default; buttons that solve a puzzle step; skip buttons |
| 2 | **A father who listens** | the radio understands free speech and answers in character, in his voice, matched to the current step; hints are hints, never the answer | a scripted NPC that ignores the question; answers that break role (modern words, "AI", the outside world); giving away solutions |
| 3 | **Calm, healing presence** | no fail state, no timer; guidance by sound (a bell from the lighthouse), light and the father's voice; cold to warm colour when a light comes on | combat, chases, time pressure, HUD arrows, sudden camera motion |

When pillars conflict, the higher one wins.

## World and mood

- **Place:** a small home island (only the family house and a jetty) and an open sea with **seven lighthouses**,
  each in a different direction. Hazards: hidden reefs and waves. The full game alternates two kinds of stop: a short
  task on a rock in the open sea, and landing on an island to solve a puzzle and find a memory of the father.
- **Weather across the journey (full game):** calm sunset → rain, storm, fog and more. The demo is a calm sunset with
  a low sun, which the mirror puzzle needs.
- **Colour and light:** cold tones before a lighthouse is lit, warm after it. When the lamp comes on, its beam
  sweeps the sea and the sea turns from cold to warm.
- **Style:** low-poly, stylized, for a mobile GPU: one 256² gradient atlas, one ramp-lit shader, baked shadows, toon
  water with baked depth, no post-processing.
- **Sound:** waves that are louder near the hull, wind from a fixed direction (spatial), oar splashes at each blade,
  a distant bell coming from the lighthouse, radio static before the father speaks, a music box, a ship's horn.
  Quiet background music; music swells when a light comes on.

## Characters

- **The child (player):** grew up on the island, left for the mainland years ago, has now come home. Never named.
- **The father (voice only, through the radio and in memories):** 55–65, quiet, few words, warm, patient. Talks in
  images of sea, wind and lamplight. Awkward with tender words, so he says them indirectly. Devoted: no rest until
  the lamp is lit. Calls the player "con" and himself "cha". Slow, short sentences with pauses, often opening with
  "Ừ…". One regional voice, kept for the whole game.
- **What he knows:** only what is in his diary: the seven lights, the rowing route, how to repair the lamps, the
  child's childhood, the day the child left, the years he missed them. He also knows which step the player is on.
  The last page was written before the stormy night. He does not know the child's life on the mainland, so the story
  naturally avoids questions about the outside world.
- **Secrets he never tells:** what happened on the stormy night, what the other six lights hold and how the full
  game ends, and puzzle solutions.

**The father's diary (story beats, one per lighthouse and keepsake):**

1. The child's first night in the lamp room: he winds the music box, the child counts all seven lights and falls
   asleep on his shoulder. *(Keepsake: music box. Used in the demo.)*
2. The child learns to row, rows crooked, the boat spins and he laughs. *(Keepsake: a small oar he carved.)*
3. A ship lost in fog finds its way home by the light and the captain comes to thank him. This is why he keeps the
   lights. *(Keepsake: a ship's bell.)*
4. The day the child was born, he lit the lamp earlier than usual. *(Keepsake: an old photo.)*
5. The day the child left the island, he did not hold them back, only stood on the jetty until the boat was out of
   sight. *(Keepsake: a boat ticket.)*
6. In the years apart, every night he lit the lamp he thought it was guiding the child. *(Keepsake: a bundle of
   unsent letters.)*
7. The last page: he worries the farthest light is old and plans to repair it before storm season. Nothing after
   that. *(Keepsake: the diary.)*

## Core mechanics (3)

### 1. Rowing with two hands

- Seated, **facing the bow**, one oar on each side on a fixed oarlock. Grip holds an oar handle.
- **Forward:** raise the handles so the blades sink, push both handles forward evenly, press the handles down to lift
  the blades, pull back, repeat. **Stop:** hold both blades still in the water.
- **Turn:** to turn one way, row only (or harder) with the *other* hand. Right hand only → bow turns left; left hand
  only → bow turns right.
- **Turn on the spot:** push one handle forward and pull the other back, both blades in the water. This is the only
  case where an oar pulls backwards. Rowing backwards with both oars is not supported.
- **Physics:** each blade under water creates a force opposite to its velocity relative to the water, applied at its
  own oarlock. So even strokes go straight, a stronger side turns the boat and opposite strokes spin it. A blade out
  of the water does nothing. Force is smoothed so the boat speeds up gradually. Sideways drag is higher than drag
  along the hull, and the boat glides and slows after the strokes stop. The blade angle is set automatically
  (no wrist rotation).
- **Limits:** speed ≤ 2.5 m/s, yaw ≤ 30°/s (a half turn takes at least ~6 s).
- **Feedback:** each hand vibrates when its blade enters the water and with the drag. Splash sound and ripples at each
  blade. The camera follows the seat and is damped on impact.
- **Docking:** no input. The boat docks by itself when close and slow enough, then a jump-to-jetty effect plays
  (0.5 s fade to black, light vibration).
- **Reefs (should):** hitting a rock gently pushes the boat away, with a short strong vibration.
- **Fallback if rowing is not stable at checkpoint 02:30:** left stick forward to move, left/right to turn, hold to
  spin; vibration stays.

### 2. Puzzles to light the lamp

Each lighthouse has its own kind of puzzle. In the final lighthouse of the full game, the player turns mirrors so the
light of the seven lit lighthouses converges and lights up the whole sea.

**Lighthouse 1 (demo): the wick, the mirror and the Fresnel lens.** Every object is within reach while seated.

| Step | Player does | Correct when | Feedback |
|---|---|---|---|
| 0. Enter the lamp room | sees the dead wick, empty lens frame, old matchbox and notebook on the table, a mirror catching the sunset, a tray of 3 Fresnel rings | looks at the table | father: the wick is out and the frame is empty |
| 1. Open the box, find a match | Grip holds the box, the other hand pulls the tray with Trigger, picks a match with Trigger | holding a match | tray slides out, light vibration |
| 2. Strike the match *(red herring)* | drag the match head along the striker | never: the matches are damp, they spark and die | scrape sound, small sparks, no flame. After 2 strikes the father says the matches are damp but the afternoon sun is still there |
| 3. Tilt the mirror onto the wick | Grip the mirror's edge, rotate and tilt so the reflected sunlight rests on the wick; release to keep the angle | the light spot stays on the wick ~2 s | wick catches fire, light falls on the floor |
| 4–6. Seat 3 Fresnel rings | Grip a ring by its rim, align it with its groove and orientation, release | misalignment below threshold | "clack" lock sound, vibration; a ring dropped out of reach returns to the tray |
| 7. Turn the lens to the sea | Grip the lens frame, turn it until the beam points at the sea | wick burning + 3 rings locked + correct direction | flame flares, music, beam sweeps the sea, the sea turns warm. Event "Light is lit" |

- Steps 1–3 and 4–6 can be done in either order. If the order is mixed up, the father points to what is missing.
- **Red herring (should):** the keeper's notebook can be picked up and its pages turned, but it has no puzzle hints.
- **Cut plan:** if the puzzle is not done by 09:00, reduce it to 1 Fresnel ring. If it is still not done, drop the lens
  turning step (the lamp faces the sea by itself).

### 3. Keepsakes and 360° memories

- On each island the player finds keepsakes the father left: a letter to open, a photo to turn over, a music box to
  wind. Opening one moves the player into a **360° memory** of the father, with his voice in 3D. Fade in, fade out,
  and the camera is never moved.
- **Demo keepsake:** a small wooden music box at the foot of the wall under the window. It is hidden in darkness (not
  visible, not grabbable) until the lamp is lit and the beam reveals it. Grip holds the box, Trigger grips the key,
  one full turn (each notch clicks and vibrates) starts the music, and ~5 s later it fades into the memory.
- **Demo memory (diary beat 1):** the lamp room when the child was five. Seven lights burn out at sea (all are dark in
  the present). Over the music box tune, the father tells how the child asked why he went out every night ("so people
  at sea know the way home") and fell asleep on his shoulder. He ends: since you left, every night I light the lamp I
  think of you. Image or video, up to 4K.

## Support feature: the father's radio (AI)

- The radio stands on the father's desk in the intro (nobody lifts it); from the boat on it stays with the player. **Hold A to talk, release to send.** The
  player does not need to hold the radio, and it works from scene 2 onward.
- **Flow:** speech to text (Voice SDK) → an LLM classifies the line into one of **22 intents** (I01–I22: greeting,
  what next, how to row, puzzle help, asking for a hint or skip, "did I do it right", controls, keepsake, the
  lighthouses, the stormy night, where is father, memories, island and weather, feelings between father and child,
  thanks and goodbye, off-topic, unclear, repeat, "are you AI", player's emotions, mother and family, dizzy and tired),
  together with the current puzzle step → the game plays a **pre-recorded line in the father's voice** for that intent
  and step, from the radio's speaker (3D). Radio static covers the wait. Target latency ≤ 5 s.
- **Context sent with each question:** character profile, the diary, the current puzzle step, number of lights lit,
  the last 3 exchanges.
- **Answer rules:** at most 2 sentences (~8 s). He gives hints, never the answer. No modern words, English, or the
  outside world. He never says "AI" ("what you hear are the lines I wrote for you"). He always speaks Vietnamese.
  The player speaks Vietnamese; 12 English single words are also understood (hello, hi, hey, next, hint, help, skip,
  menu, ok, thanks, thank you, bye). He always says "con"/"cha", whatever form of address the player uses. Every
  intent has several variants, rotated so the same line never plays twice in a row (about 90–110 recorded lines
  in total).
- **Intent priority:** I22 (dizzy/tired) → I04 or I02 for the current step → others → I17 (unclear).
- **Hint rule:** hints play **only when the player asks**. Each ask moves one level up for the
  current step (level 1 → 2 → 3, then level 3 again in different words). A new step resets to level 1. There is no
  skip: asking for the answer or a skip gets encouragement plus the next level. "Do it for me" gets "I can't touch
  things any more, only your hands can". The music-box search gives level 3 directly.
- **Idle rule:** after 20 s with no progress the father does not hint. He only checks in ("Con còn đó không?", "Con
  có cần cha giúp gì không?", "Bí chỗ nào thì cứ hỏi cha nhé."), at most twice per step (after 20 s, then after
  another 40 s).
- **Hints fade with progress:** fewer hints at each lighthouse. At the last one the radio stays silent.
- **Offline / timeout:** play the I02 ("what next") line for the current step. All intro, rowing tutorial and
  check-in lines are pre-recorded and work offline.
- **Security:** the API key is kept in a config file outside the repo and is never shown on screen, in slides or in
  video.

## Controls (Quest 3 controllers, one job per button)

| Input | Use |
|---|---|
| Grip | grab / release: oars, radio, matchbox, mirror, Fresnel rings, lens frame, music box, notebook |
| Trigger | fine actions: pull the matchbox tray, pick and strike a match, grip the music box key, turn notebook pages |
| A | hold to talk to the radio, release to send |
| Right stick | snap turn (optional) |
| Left stick | unused in the demo (reserved for teleport in the full game; rowing fallback if needed) |
| Menu | pause |

Grabbable objects get a highlight outline when a hand is near and a light vibration on grab. A released oar rests on
its oarlock.

## Core loop

| Scale | Loop |
|---|---|
| 30 seconds | row, listen for the bell, correct course; or grab, try, watch the light respond; ask the father when stuck |
| 5 minutes | reach a lighthouse → solve its lighting puzzle → the beam sweeps the sea → find the keepsake → 360° memory |
| Full game | seven lighthouses, alternating rock-in-the-sea tasks and island landings, through changing weather; hints thin out; the last light is lit alone; the seven beams converge |

## Demo (24-hour hackathon build, 5–7 min in the submission; target 5.75–8.5 min, user decision 2026-12-12)

| # | Scene | What happens | Time |
|---|---|---|---|
| 1 | Intro | sunset cutscene with fixed angles joined by fades: seven dark lights at sea → the father's room, seen from a fixed viewpoint beside the desk with the radio (no figure; nobody lifts the radio) → radio click, static, the father's 3 lines (welcome home; the seven lights are dark, carry on my work; take the radio and ask me if you need anything) → floor cracks (optional) → jump into the boat. No player input | 33–37 s (timeline 35 s) |
| 2 | Into the boat | the father teaches rowing step by step instead of a tutorial screen: grip the oars → push evenly → turn → praise ("you used to sit at the bow and watch me row") → how to turn around (only if heading far off) | 30–45 s |
| 3 | Row to lighthouse 1 | follow the bell, avoid reefs; few lines so the player can focus ("every night I rowed this very route") | 60–90 s |
| 4 | Dock, enter the lamp room | automatic docking and jump; "this is the first light, the one I lit first every evening" | 10 s |
| 5 | Lighting puzzle | matchbox → damp match → mirror → 3 Fresnel rings → lens to the sea; radio available | 2–3 min |
| 6 | The light comes on | music first, father silent, then: "I left something for you in this room, look below the window" | 15–20 s |
| 6→7 | Transition | the beam reveals the music box under the window; the player has to look down | 0–40 s |
| 7 | Keepsake | "Do you remember this music box?" → "Wind it up"; one turn of the key | 30 s |
| 8 | 360° memory | the first night in the lamp room (diary beat 1) | 15 s |
| 9 | Short ending | a ship heading for a reef sees the light, turns away and sounds its horn in thanks. "Keeping the flame is keeping others safe. Six more to go, I believe you can." Radio fades, title appears. The stormy night is not mentioned | 30 s |

**Must:** intro, two-hand rowing, comfort options, haptics, sunset weather, docking, lighting puzzle, AI radio,
music box + 1 360° memory, spatial audio, short ending.
**Should:** reefs and waves, sea warming up when the light comes on, subtitles for the father, the notebook red
herring.
**Not in the demo (vision, slides and docs only):** the home island to explore, the other six lighthouses, converging
the seven lights with mirrors, hints that thin out across lighthouses.

**Cut plan (checkpoints in the 24-hour build):** rowing → left-stick fallback at 02:30; puzzle → 1 ring at 09:00, then
no lens turning; AI radio → pre-recorded lines only at 12:00; 360° memory → still image at 14:00; Extras
(reefs, notebook) only if Phases 1–5 are done before 15:30.

## Comfort

- Rowing faces forward, the boat accelerates gradually, and the hull acts as a fixed cockpit.
- Speed ≤ 2.5 m/s, yaw ≤ 30°/s, vignette when turning, snap turn, rowing assist.
- The camera never bobs with the waves. Scene changes and jumps use fades. Memories never move the camera.
- If the player says they are dizzy or tired (I22, highest priority), the father tells them to stop rowing, look at
  the horizon and rest.
- Test: a new player rows for 3 minutes and reports any discomfort.

## Target and technology

- **Platform:** Meta Quest 3 standalone, **72 Hz** (13.9 ms per frame).
- **Engine:** Unity 6000.3 + URP 17.3 (Vulkan, foveated rendering); OpenXR + Meta XR SDK (Interaction SDK for grab,
  teleport and vignette; Voice SDK; XR Audio SDK); Unity VideoPlayer for 360° memories.
- **Architecture:** a Persistent scene (player, boat, radio, GameFlow, shared audio) is always loaded. Stages
  (Intro, Sea – Lighthouse 1, 360° Memory, Ending) load and unload additively behind fades. Systems talk through
  ScriptableObject events (puzzle step changed, boat docked, light is lit, keepsake opened). Only GameFlow changes
  scenes. Each puzzle is a PuzzleDefinition. Logic is plain C# and can be tested in EditMode.
- **Budgets:** ≤ 400 draw calls, ≤ 750k triangles, 360° media ≤ 4K H.265.
- **Repo rules:** Git LFS for models, audio and 360° media; commit at least hourly and after every checkpoint (the
  commit history is checked by the organisers); no code written before the official start.

## Value

- **For players:** gentle exercise through rowing, relaxation to the rhythm of the oars and the sea, and a healing
  story: walking the father's path, understanding that keeping the light means keeping ships safe, and carrying that
  light on. Talking to the AI makes each playthrough different.
- **For BSS:** a new business direction in the growing VR + AI game market (Quest usage hit a record in 2025, and Meta
  has put over USD 120M into supporting third-party games). The voice-AI NPC module can be reused for staff training
  and later products.

## Comparable games (references, not copies)

| Game | What we learn from it | What we do differently |
|---|---|---|
| Moss | calm presence, a world you lean into, strong role-play appeal | first person; the character you talk to listens and answers freely through AI |
| Kayak VR: Mirage | how good VR paddling feels: blade resistance, glide, water | not a race or a tour: rowing carries a story and leads to puzzles; stylized look for Quest |
| The Room VR: A Dark Matter | tactile puzzles done by hand | puzzles about light, fire and lenses inside a lamp room |

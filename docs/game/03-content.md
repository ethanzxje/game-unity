# Content

## Structure

| # | Level / chapter | Goal | New mechanic or twist | Length (min) | Status (todo / greybox / art / final) |
|---|---|---|---|---|---|

Chapter end: each chapter ends by relighting a lighthouse beacon (user's Lighthouse model, one model reused per chapter —
starting point; `04-art-direction.md` Hero assets), visible at 300 m through mist. Chapter beats are written in the Story
phase. Staging rules (comfort, `07-comfort.md`):

- The lamp room is its own scene `LampRoom`, entered from the lighthouse dock through a fade and loaded by GameFlow (decision 2026-12-12); the camera never moves for the cutscene (the player
  keeps control, no scripted boat or camera motion).
- The light ramps up over ≥ 2 s; no light intensity change faster than 3 Hz; a rotating beam turns ≤ 10 °/s.
- The next chapter's time-of-day preset starts only behind the 0.5 s fade.

## Per level

### <Level name>

- Layout sketch / greybox capture: `docs/captures/...`
- Player path, landmarks, sightlines, playspace needs (seated / standing / room-scale)
- Encounters / puzzles / beats in order, with the numbers from the gameplay doc
- Checkpoints and save points
- Art and audio notes (link to the art and audio docs)

## Narrative

Premise, characters, story beats per level, how the story is delivered in VR (diegetic audio, objects, never
camera takeover). Voice lines and text live in the string tables (see UI/UX).

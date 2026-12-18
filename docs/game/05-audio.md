# Audio

Sound, music and voice of the Chapter 1 demo (scenes 1–9 of the demo flow in `02-gameplay.md`). The sound and music
lists below mirror the team sheet **"O8 Asset & âm thanh", section B** (read 2026-12-12; the sheet is where Ngân
picks and cuts the files, this doc is what the game is built from). Scene audio per beat: sheet O7 and
`03-content.md`; the live memory follows `ChapterTimelines.MemoryLength`. Every file also has a row in
`13-assets-list.md`.

## Direction

- **Mood:** calm, lonely sea at sunset that turns warm once the lamp is lit. Few sounds, each one readable.
- **Diegetic first:** sea, wind, wood, the radio, the lamp, the music box. The father's voice always comes from an
  object in the world (the radio; the father figure in the memory), never from nowhere.
- **Music role:** quiet and sparse. It carries 4 moments (intro, rowing, the light coming on, the ending) and always
  sits under the sea. The music box tune is diegetic (scene 7) and becomes the bed of the memory (scene 8).
- **Radio static:** a short burst before each of the father's lines; it also covers the answer delay of the AI radio.
  It stops for good when the title appears (scene 9). The memory (scene 8) has no static.
- **Guidance by sound:** the bell at lighthouse 1 is the only navigation aid in scene 3 (3D, louder when closer).

## Mix

Built (user decision 2026-12-13): `Assets/_Game/Audio/Mix/GameMix.mixer`, made by `AudioMixBuilder` (BuildAll), groups
Master → Music, Ambience, SFX, Voice; every AudioSource of the chapter scenes and the boat prefab is routed by the
builder (`AudioMixBuilder.GroupFor`).

| Bus / mixer group | Contents | Target loudness | Ducking |
|---|---|---|---|
| Voice | the father's lines (radio speaker: static, click and lines; intro and memory voice) | loudest bus; value open | none |
| SFX | oars, wood, puzzle objects, bell, horn, the music box tune (a diegetic object) | value open | none |
| Ambience | waves, wind, night sea, intro ambience | under SFX; value open | −6 dB while the father speaks on the radio |
| Music | intro, rowing, light-on, ending cues | under Ambience at sea ("quiet under the waves", scene 3); value open | −6 dB while the father speaks on the radio |

Ducking: `FatherRadio` raises `RadioSpeaking` from the start of a line's static to 0.25 s after its end (lines back to
back keep the duck); `RadioMixDucker` (persistent scene) moves to the snapshot `FatherSpeaking` in 0.2 s and back to
`Normal` in 0.6 s. The intro and memory voices are not ducking sources (their beds are already low). One radio line
at a time; the static burst is ≤ 0.35 s and the voice starts after it.

Spatializer: Unity built-in 3D audio (Meta XR Audio SDK is not installed; open question). Max simultaneous voices:
open. Reverb zones: none in the demo. Bus levels, ducking amount and the voice limit are open in
`11-open-questions.md`.

Relative levels the sheet fixes: wick fire low (a small wick, not a campfire); ship's horn very low (far away);
rowing music under the waves; night sea in the memory low; intro music fades out during scene 2.

## Levels and spacing (user 2026-12-12: fewer sounds, spaced apart, nothing piercing)

Clips come from the team's cut files (`Art/audio/o8_cut/`, sheet O8 column "File đã cut") through
`tools/audio/import_team_cut.py`, which also low-passes the bright clicks and scrapes (key notches, match, tray, wood
creak and crack). Unity normalises every clip, so levels live on the sources:

| Sound | Level | Spacing |
|---|---|---|
| bell (scene 3) | 0.55, 3D | one strike every 10 s (4 s strike + 6 s silence in the clip; sheet asked 6–8 s) |
| key notch clicks (scene 7) | 0.35 (PlayOneShot scale) on a 0.7 source | 3 variants in turn; at most one click per 0.14 s (`OneShotSpacer`); the haptic still fires on every notch |
| radio push-to-talk click / static burst | 0.45 / 0.4 | press and release; one burst per line |
| lamp-room puzzle SFX (tray, match, ring, lens, wick) | source 0.7 | one per action |
| ship's horn | 0.5, 3D 40–400 m | twice in the chapter |
| beds: sea / wind / rowing music (Sea1) | 0.35 / 0.12 / 0.18 (2D) | music starts when the tutorial ends |
| beds: lamp-room wind / sea below | 0.15 / 0.15 (2D) | — |
| intro SFX | 0.6 | timeline |

## Sound list

IDs are the clip names in `Assets/_Game/Audio/Placeholder/Chapter1/`. "Needed" is the play time the scenes ask
for. Status `wip` = cut from the real source (2026-12-12; since then replaced by Ngân's cuts, `import_team_cut.py`, see
"Levels and spacing"), not yet heard on the headset; `greybox` = a stand-in; "not wired yet" = the file exists but no scene plays it. Freesound files are the
128 kbit/s previews (the original needs a login). Unity normalises every clip on import, so the low levels the
sheet asks for (wick, horn, night sea) are set on the AudioSource, not in the file.

| ID | Event | Scenes | Spatial | Variations / cut | Needed | Source | License | Status |
|---|---|---|---|---|---|---|---|---|
| `SFX_WavesLoop` | sea waves, louder near the hull; reused low and far as the night sea of the memory | 1–4, 6, 8–9 | no (2D bed) | whole file looped (3:00) | 205–260 s | <https://freesound.org/people/SamsterBirdies/sounds/578524/> (backup <https://opengameart.org/node/11174>, CC0) | CC0 | wip: real file, whole 2:58 loop (2 s crossfade), 32 kHz; `SFX_NightSea` = 32 s of it, low-passed at 1.2 kHz |
| `SFX_WindLoop` | wind from a fixed direction at sea (1–3); draught through the door gaps in the lamp room (4–8) | 1–3, 4–8 | yes at sea (fixed direction); no in the room | short loop | 325–480 s | <https://opengameart.org/content/wind> | CC0 | wip: real file (`Wind.ogg`, 6.1 s loop); not wired yet (the lamp room still plays `SFX_WavesLoop` at 0.3) |
| `SFX_OarSplash_01`–`04` | oar blade in the water, per blade, scaled by force | 2, 3 | yes (at each blade) | 3–4 different strokes, 1–1.5 s each, random | 90–135 s | <https://bigsoundbank.com/rowing-slowly-s1514.html> (1:07; backup <https://freesound.org/people/juskiddink/sounds/101921/>, CC-BY 4.0) | CC0 | wip: 4 real strokes (1.25–1.5 s); not wired yet, the oars still play the generated `Paddle_Plunk_0–2`, `Paddle_Drip`, `Paddle_Rush_Loop` (`OarFeedbackBuilder` rewrites them) |
| `SFX_RadioStatic` | radio static: before each of the father's lines, while waiting for the AI answer | 1, 2, 5, 6→7, 9 | yes (at the radio) | loop | 225–345 s | <https://opengameart.org/node/140843> (backup <https://freesound.org/people/InspectorJ/sounds/485420>, CC-BY 4.0) | CC0 | wip: real file; `SFX_RadioStatic` 0.35 s burst before a line, `SFX_RadioStatic_Intro` 2 s, `SFX_RadioStaticLoop` 54.7 s loop (not wired yet) |
| `SFX_WickCrackle` | the wick burning | 5–7 | yes (at the wick) | short loop, low volume | 165–230 s | <https://opengameart.org/node/16327> | CC0 | wip: real file, 2.7 s loop |
| `SFX_RingClack` | a Fresnel ring locks into its notch | 5 | yes | 1 file of the pack: small, tight metal sound, 0.2–0.5 s | 3 plays | <https://kenney.nl/assets/impact-sounds> (130 files) | CC0 | greybox: stand-in `metal_hit_02` (0.43 s) of the CC0 wood-and-metal pack; the Kenney pack is not downloaded |
| `SFX_Bell` | distant bell at lighthouse 1, the navigation aid | 3 | yes (on the jetty, louder when closer) | 2nd strike of the file (the softer one), cut 3–5 s with its ring-out; replayed every 6–8 s | 60–90 s (about 8–15 strikes) | <https://freesound.org/s/160882> (0:49, 3 strikes) | CC-BY 4.0 on the page (the sheet says 3.0; credit bob.burgess) | wip: real file, 2nd strike, 5 s + 2 s of silence (the source loops, so it rings every 7 s) |
| `SFX_TraySlide` | the matchbox tray slides open | 5 | yes | the box opening at the start of the file, 1–1.5 s | 1 play per opening | <https://freesound.org/people/ImAFoley/sounds/516882> (0:18; same file as the match) | CC0 | wip: real file, 1.38 s |
| `SFX_MatchScrape_01`–`02` | a match is struck: scrape and sparks, never a flame | 5 | yes | strike 1 (~0.5 s); strike 2 with the catching flame cut off; drop the blow-out at the end of the file | 2 strikes, ~0.5 s each | <https://freesound.org/people/ImAFoley/sounds/516882> | CC0 | wip: real file; `SFX_MatchScrape` = strike 1 (0.46 s), `SFX_MatchScrape_02` = strike 2 cut before the flame (0.24 s; not wired yet) |
| `SFX_DockThud` | the hull touches the wooden jetty (scene 4, auto-docking); the jump into the boat (scene 1) | 1, 4 | yes | 1 "wood hit" file: low and soft, 0.5–1 s | 2 plays | <https://opengameart.org/content/100-cc0-metal-and-wood-sfx> (100 files) | CC0 | wip: real files, the two dullest hits of the pack: `SFX_DockThud` = `wood_hit_05` (0.31 s), `SFX_JumpThud` = `wood_hit_09` (0.26 s); the pack has no hit longer than 0.41 s |
| `SFX_RadioClick` | the radio switches on | 1 (the child presses the radio button) | yes (at the radio) | 1 switch sound, 0.2–0.5 s | 1 play | <https://kenney.nl/assets/ui-audio> (50 files) | CC0 | greybox: synthesized two-stage click, 0.25 s; the Kenney pack is not downloaded |
| `SFX_WoodCreak_01`–`03` | wood creaking: jetty, hull | 1, 2 | yes | 2–3 "squeaking wood" files, 1–2 s each | 75–95 s | <https://opengameart.org/content/100-cc0-metal-and-wood-sfx> (backup <https://freesound.org/s/177778>, CC-BY 4.0) | CC0 | wip: `SFX_WoodCreak_01`–`02` = `wood_squeak_01`–`02` (0.48 / 0.39 s; the pack has only these two); not wired yet |
| `SFX_RockHit` | the hull hits a rock (nice to have) | 3 | yes | 1 "wood hit" file, harder than the docking sound, 0.5–1 s | 1 play | <https://opengameart.org/content/100-cc0-metal-and-wood-sfx> | CC0 | wip: real file `wood_hit_07` (0.29 s, the loudest of the remaining hits); not wired yet |
| `SFX_Grab` | grab and release an object | every scene | yes (at the hand) | 1 file: light cloth or leather, 0.3–0.5 s | each grab / release | <https://kenney.nl/assets/rpg-audio> (50 files) | CC0 | greybox: synthesized cloth rub, 0.35 s; the Kenney pack is not downloaded; not wired yet |
| `SFX_PageTurn` | a page of the keeper's notebook (logbook) is turned (red herring, no puzzle hint) | 5 | yes (at the logbook) | 1 paper sound, 0.2–0.5 s; no source chosen yet (no O8 row) | each page turn | generated locally (filtered noise); no download, no credits spent | none (own, generated) | greybox: generated placeholder, 0.35 s; wired by `LampRoomBuilder` when the .wav exists; replace with a CC0 paper sound |
| `SFX_CanClink` | the oil can is put down on the table (decoration) | 5 | yes (at the can) | 1 soft metal clink, 0.2–0.5 s; no source chosen yet (no O8 row) | each put-down | generated locally (synthesized tones); no download, no credits spent | none (own, generated) | greybox: generated placeholder, 0.4 s; wired by `LampRoomBuilder` when the .wav exists; replace with a CC0 metal sound |
| `SFX_KeyClick_01`–`03` | winding the music box, one click per notch | 7 | yes (at the key) | 3 clear notches, 0.2–0.3 s each, alternated per turn | scene 7 (30 s) | <https://freesound.org/s/212973> (0:26) | CC-BY 4.0 (credit PatrickLieberkind) | wip: real file; `SFX_KeyClick`, `SFX_KeyClick_02`, `SFX_KeyClick_03` (0.3 s each; `_02` / `_03` not wired yet) |
| `SFX_Horn` | a ship's horn, far away | 6 (optional), 9 | yes (at the ship) | 1 clear blast, 3–5 s, engine noise removed; very low | 2 plays | <https://freesound.org/s/157284> (2:13) | CC-BY 4.0 (credit inchadney) | wip: real file, first blast, 4.9 s |
| `SFX_WoodCrack` | the floor cracks in the intro cut scene (optional) | 1 (30.5–32.5 s) | no | 1 file of the pack | 1 play | <https://opengameart.org/content/100-cc0-metal-and-wood-sfx> | CC0 | wip: real file `wood_cracking_03` (0.31 s) |

Sounds the scenes ask for (sheet O7 / O13) that have **no row in O8** yet, so no source is chosen: the flame bursting
when the light comes on (scene 6; generated `SFX_FlameBurst`), the mirror stand and lens frame joints turning
(scene 5; generated `SFX_LensTurn`), paper when a notebook page is turned (scene 5, red herring; generated placeholder `SFX_PageTurn`, as `SFX_CanClink` for the oil can set down).
Open in `11-open-questions.md`.

## Voice

| ID | Lines | Scenes | Spatial | Source | License | Status |
|---|---|---|---|---|---|---|
| father's radio lines (`father_lines.tsv`, 100 lines / 146 recordings) | scripted beats, hints, intents, check-ins | 1–9 | yes (3D at the radio speaker) | **Vietnamese** text-to-speech (user 2026-12-17: the father speaks Vietnamese; column `text_vi`), male, 55–65, deep, slow; VieNeu-TTS v3 Turbo preset "Phạm Tuyên" at tempo 0.9 (user 2026-12-17, candidate 4 of the Vietnamese voice test), local, see "Voice production" below | Apache-2.0 (model and preset voice; generated audio allowed in commercial products) | wip: recorded by `tools/audio/make_father_voice.py` into `Assets/_Game/Audio/Voice/Father/VO_Father_<id>_<variant>.wav`; the user still has to hear them in the headset. A missing file falls back to `VO_Placeholder_Short/Medium/Long` (2 / 4 / 7 s) |
| `VO_Intro_01`–`03` | the father's 3 intro lines (text of `intro.1`–`3`), at 7.5 / 12 / 22.5 s of the intro timeline | 1 | yes (3D at the radio) | same voice as the radio lines (VieNeu "Phạm Tuyên", 2026-12-17) | Apache-2.0 | wip: recorded 2026-12-13 to `Audio/Voice/Father/VO_Intro_0N.wav`, 1.6 / 8.6 / 3.2 s (slots 4.5 / 10.5 / 6.5 s); to hear in the headset |
| `VO_Memory_01` | the father's narration (text of `memory.narration`, FINAL), from 0.5 s of the memory, clear and warm, no static | 8 | yes (3D at the music box) | same voice as the radio lines (VieNeu "Phạm Tuyên", 2026-12-17) | Apache-2.0 | 21.7 s, memory lasts about 23.7 s |

Line lengths are measured after recording and written back to the scene lengths (sheet O7, `03-content.md`).

### Voice production (VieNeu-TTS)

Since 2026-12-17 the father's voice is made with **VieNeu-TTS v3 Turbo** (`pnnbao-ump/VieNeu-TTS-v3-Turbo`, SDK
`vieneu` 3.8.7, ONNX on the Mac CPU, nothing leaves the machine after the one-time model download). It replaced
VoiceStudio / OmniVoice for two reasons: the father speaks Vietnamese, and the OmniVoice weights are **CC-BY-NC**
(no commercial use; HF card `k2-fsa/OmniVoice`, "License"). VieNeu's weights and preset voices are Apache-2.0 and its
card allows generated audio in commercial products.

| Setting | Value |
|---|---|
| Voice | preset `Phạm Tuyên` (male, Northern, natural reading) |
| Language / text | Vietnamese, column `text_vi` of `father_lines.tsv` (the cut-scene takes use the first wording of `intro.1`–`3`, `memory.narration`) |
| Temperature | 0.8 (the model card's stable value) |
| Tempo | 0.9 with ffmpeg `atempo` (pitch kept; VieNeu has no speed setting) |
| Output | 24 kHz mono 16-bit WAV, `Audio/Voice/Father/` (same file names as before, so the builders need no change) |
| Repeatable | numpy's RNG is seeded per file (SHA-256 of the file name): same text + settings → the same file (checked) |
| Pauses | `[pause 600ms]` in a line becomes that much silence (none in the table today) |
| Re-takes | `TAKES` in the script gives a recording another seed. After the 2026-12-17 batch, Whisper large-v3-turbo transcribed all 152 files (mean word error 5.7 %, mostly ch/tr confusions on short lines); the 7 files worst at ≥ 0.18 were re-taken 3 times and the take with the fewest errors kept (e.g. `intent.I17` "cha nghe", not "chàng nghe") |
| Batch | `python3 -I tools/audio/make_father_voice.py` (`--dry-run`, `--only <id>`, `--force`), worker `tools/audio/vieneu_worker.py` in the venv `~/.venvs/seven-lights-vieneu` (or `VIENEU_PYTHON`; setup in the script's docstring); skips recordings whose text and settings did not change (`tools/audio/father_voice.manifest.json`); then run the chapter assets builder |

Vietnamese voice test, 2026-12-17 (3 lines each: `intro.2`, a line opening with "Ừ…", the start of the memory;
pitch by autocorrelation, word error rate by Whisper large-v3-turbo): Phạm Tuyên at tempo 0.9 ≈ 100 Hz median,
≈ 5.0–5.3 syllables/s, word error 2.4 %. Others tried: OmniVoice profile C (113–119 Hz, non-commercial licence),
VoxCPM2 voice design (Apache-2.0, 100–104 Hz; a description in Vietnamese gave a high voice, 170–216 Hz), VieNeu
Thiền Tâm Đức / Đức Trí (96–100 Hz, slower), Quang Sơn / Quốc Tuấn / Thanh Bình (138–182 Hz, too young). Engines with
no Vietnamese: CosyVoice 3, Qwen3-TTS, GPT-SoVITS, IndexTTS 2.5, Ming, PocketTTS, Breeze, Chatterbox, Kokoro,
OuteTTS. Not checked: how the voice sounds in the headset. A new character gets its own preset or licensed clone here.

## Music

| Cue | Where / when | Length needed | Loop | Cut | Source | License | Status |
|---|---|---|---|---|---|---|---|
| `Music_Intro` | scenes 1–2: starts with the intro cut scene (35 s), continues into scene 2 and fades out there | 75–95 s (scene 1: 33–37 s; scene 2: 30–45 s) | no | the soft opening of the track | <https://opengameart.org/content/fouler-lhorizon> (backup <https://opengameart.org/content/sunset-plains>, CC0) | CC0 | wip: real file, first 90 s, 6 s fade-out |
| `Music_Rowing` | scene 3, quiet under the waves | 60–90 s | yes | a 60–90 s loopable section | <https://opengameart.org/content/barque-sur-le-lac> (backup <https://opengameart.org/node/190290>, CC0, the author asks for a comment naming the game) | CC0 | wip: real file, first 90 s looped through a 3 s crossfade; not wired yet |
| `Music_LightOn` | scene 6: starts when the beam gathers, rises then settles; scene 6 ends when it ends | 15–20 s | no | 15–20 s with a climax then calm | <https://opengameart.org/node/136916> | CC0 | wip: real file, whole cue = 12.6 s (5 s of climax, then the tail); shorter than the 15–20 s planned |
| `Music_MusicBox` | starts with the full turn, plays under the narration at 0.25 volume on SFX | scene 8, fades in the last second | yes | file 2 (`musicbox2_cute_tune`) or file 4 (`musicbox4_happy_polka`) of the pack | <https://opengameart.org/node/136996> (4 files) | CC0 | wip: real file 2 (`musicbox2_cute_tune`), whole 2:17 loop, 32 kHz |
| `Music_Ending` | scene 9: orchestral, peaks exactly when the title appears | 30 s | no | *Fantasy Orchestral Theme* from about 1:49, or *New Sunrise* (first file, `New Sunrise.wav`) | <https://opengameart.org/content/fantasy-orchestral-theme> or <https://opengameart.org/content/new-sunrise> | CC0 | wip: real file, *Fantasy Orchestral Theme* 1:49–2:19, 2.5 s fade-out |

## Credits the game must show

CC-BY files need the author's name in the credits; the game has no credits screen yet (open question).

| File | Author | License |
|---|---|---|
| `SFX_Bell` (freesound 160882) | bob.burgess | CC-BY 4.0 on the page (the sheet says 3.0) |
| `SFX_KeyClick` (freesound 212973) | PatrickLieberkind | CC-BY 4.0 |
| `SFX_Horn` (freesound 157284) | inchadney | CC-BY 4.0 |

A backup source that is CC-BY (oar splash, radio static, wood creak) adds its author here if it is used. The backup
rowing music asks for a comment naming the game on its page.

## Haptics

Haptic patterns paired with sounds (amplitude, duration) are in the feedback matrix of `02-gameplay.md`; the oar
numbers are in its paddle feedback table. No haptic is defined here.

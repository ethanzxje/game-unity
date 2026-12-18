# Open questions and risks

Unresolved items. Answered → `- [x]` with the answer, a decision log row, and the affected docs updated.

## Questions

- [x] World / theme — recommendation: misty flooded karst valley with lanterns (strong scale + water + light for puzzles) — answered: user chose the recommendation 2026-12-11
- [x] Paddle style — recommendation: two-hand single-blade canoe paddle, seated, facing forward (steering by side is itself a skill; facing forward keeps puzzles in view) — answered: user chose the recommendation 2026-12-11
- [x] TARGET / REFRESH_HZ — recommendation: `quest`, 72 Hz (Mac can build and measure over adb; stylized look fits mobile GPU) — answered: user chose the recommendation 2026-12-11
- [x] v1 scope — recommendation: small, ~2 h, tutorial + 3 chapters, 15 puzzles — answered: user chose the recommendation 2026-12-11
- [x] Unity version — answered: Unity 6 LTS (latest patch, pinned at project setup) 2026-12-11
- [x] Headset for [Quest] items — answered: the user has a Quest 3 on USB to the Mac 2026-12-11
- [ ] Water transparency on Quest — recommendation: one alpha-blended surface with baked depth tint, measured in `RowingPool`; fallback opaque water with a painted bed in the shallows if water > 2.0 ms — waiting for: spike
- [x] Vignette default — decided Off 2026-12-11 (decision log); revisit after Gameplay playtest round 1
- [ ] Hull model on Quest CPU — recommendation: per-triangle hull proxy (≤ 200 triangles) within the 1.0 ms physics budget; fallback 12 probe points — waiting for: spike
- [ ] Yaw during alternating strokes — `02-gameplay.md` Numbers says "|yaw| ≤ 3 °/s average" and the scenario table "mean |yaw| ≤ 3 °/s", but the test checks the NET yaw rate (0.08 °/s measured); the mean |yaw| within the strokes is 9.7 °/s (the bow swings each stroke and comes back, a real canoe trait). Recommendation: reword both rows to "net yaw ≤ 3 °/s over 60 s" (straight line holdable) and judge the per-stroke swing in the [User] feel check — waiting for: user (2026-12-12)
- [ ] Bumper on non-convex colliders — `BoatBumper` uses `bounds.ClosestPoint` for a non-convex MeshCollider, useless when the boat is inside its bounds (lagoon bed, cliffs): no soft braking there. Recommendation: convex/primitive colliders on every reachable obstacle (Sandbox level rule) or a raycast probe — waiting for: Sandbox scene
- [x] MusicBox in the story — answered by 02-gameplay §6: the father's keepsake, found after the light, wound to start the memory (built 2026-12-12)
- [ ] FresnelLens in the lamp room — swap `LampRoom_Interior`'s 3 spare lenses (~3 k tris) for the `FresnelLens_L/M/S` props (16 k at LOD0)? Recommendation: yes only if the room's budget rises to ~60 k after the [Quest] GPU measurement, otherwise ask the modeler for ≤ 1 k-tri spare lenses — waiting for: user + Quest measurement
- [ ] Landmark placement in `RowingPool` (WoodHouse north-west shallows, Ship1 moored north-east, 2026-12-12) is provisional; their MeshColliders are non-convex, so the boat bumper does not soften hits on the dock piles or the ship hull (see "Bumper on non-convex colliders") — waiting for: level design / Sandbox scene
- [ ] Easy rowing (the default style) has no section in `02-gameplay.md` — its rules (blades dip on the push, course hold, grip = reverse / brake, water grip, glide) and bands live only in `OarAssist`, `RowingScenarios` and `EasyRowingTests`; the measured values are in "Measured — oarlock rowing". Write the section and confirm the bands with the user after the headset feel test
- [ ] [User] Boat yaw feel after the oarlock tuning (decision log 2026-12-12): yaw inertia 40 kg·m² + linear yaw damping stop a turn ~0.2 s after the blades leave the water (comfortable, but less "boat-like" glide in the turn). Confirm in the headset or ask for a longer yaw glide (then the pivot band 20–30 °/s mean vs the 30 °/s peak cap needs a second look: the scripted pivot's peak is 1.36 × its mean)
- [x] Modeler to deliver a Rowboat hull with beam ≤ 0.9 m and no oars — answered 2026-12-12: not needed, the boat is rowed with its own oars at 3.3 × 1.4 m (decision log)
- [x] Switching paddle sides with the always-held paddle — answered 2026-12-12: moot, the single paddle is replaced by two oars (decision log)
- [ ] Rowing build vs the merged design (main, 2026-12-11 edits) — `02-gameplay.md` "Rowing with two hands" says Grip to hold, oar 2.0 m, oarlocks 0.4 m from the seat centre, lift 0–25°, no rowing backwards; the phase 1 build has the oars always held, oar 2.2 m, oarlocks ±0.66 m (model pivots), lift −25…+35°, brake / reverse by pulling both oars. Recommendation: keep the model geometry (2.2 m, ±0.66 m — it is the delivered boat), keep pull-both = brake (slowing down is needed for docking), decide Grip vs always held after the feel test — waiting for: user + Trịnh Khánh Linh (2026-12-12)
- [ ] Concept change not yet carried into the other docs — after the merge to main, `01-concept.md` / `02-gameplay.md` describe the lighthouse game (seven lighthouses, the father's AI radio, 24-hour demo), while `03-content.md`, `04-art-direction.md`, `10-roadmap.md` and the README decision log still describe the karst valley with lanterns. Recommendation: log the concept change in the decision log and update 03 / 04 / 10 with `game-design-docs` — waiting for: user (2026-12-12)
- [ ] Chapter 1 values without a doc number (chosen 2026-12-12 for the vertical slice; `PuzzleTuning` / `SeaRules` / `ChapterTimelines` / builders): ring "near the fit" haptic within 5 cm; matchbox tray travel 6 cm, open at 95 %; a strike counts within 2 cm of the striker at ≥ 0.3 m/s; "out of reach" = > 0.9 m from the eye or below floor + 5 cm; gaze "in view" = within 25°; grab radius 12 cm; light sequence: "I left something" line at 6 s, sequence ends at 18 s; key 12 notches per turn; sea: facing away > 90°, facing back < 30°, off course > 30° for 20 s, reef line within 8 m, "almost there" at 25 m; ending waits for gaze, then beam contact or 7 s. Relative to the turn, horns play at 0 and 1.5 s, lines at 5.6 and 14.5 s, radio fades at 18.5 s and the title appears at 19.95 s. Recommendation: keep until the first playtest, then confirm or retune — waiting for: playtest
- [x] Memory length — answered: 15 s (user 2026-12-12); `15-video-360.md` and the build (`ChapterTimelines.Memory()`) follow (was: 15-video-360 said 25 s, 02-gameplay 15 s)
- [x] Intro (2026-12-17) — fixed standing view at the desk, head tracked, scripted hands, controls locked. One fade to the boat after three lines.
- [x] Total demo length — answered: target 5.75–8.5 min (user 2026-12-12, earlier intro timing superseded; the submission text still says 5–7 min); `Chapter1ScenarioTests` band 345–510 s
- [ ] Puzzle length for a first-time player: is the father's idle check-in needed before every lens ring? — the scenario model that waits 20 s before each of the 3 rings measured 184.5 s (band 2–3 min, `03-content.md` §4); stuck once per new action it is 145.8 s (decision log 2026-12-12). Recommendation: watch 2–3 first-time players; if rings 2–3 stall, shorten the ring hint path (e.g. the ring praise names the next ring) rather than the band — waiting for: human playtest
- [ ] Bumper double event: the soft bumper can drop out and re-engage once while stopping, so `boatCollided` (haptic + sound) may fire twice for one bump; low rocks (< 0.6 m) stop the bow ~0.6 m short (bow probe at the stem tip) — recommendation: latch the engagement until the closing speed is under the touch speed; check the feel on the headset — waiting for: [Quest] feel check / user
- [ ] Memory narration fits 15 s? — the narration written in `16-scene-script.md` scene 8 (about 60 words in Vietnamese) was written for 25 s; the speaking window is 13.5 s (0:00.5–0:14). Recommendation: time a read of the final line; if it runs over, ask the voice for a faster read or let the writer trim it (keep the 4 beats) — waiting for: writer (Ngân) / user
- [x] Intro hands (2026-12-17) — show only the scripted first-person hands during pickup and playback.
- [ ] `Sea1` route — the slice reuses the 100 m lagoon water: start (−32, −32) facing lighthouse 1 at 110 m on the diagonal, jetty tip 14 m before it, current lane off; lighthouses 2–7 are not placed (past the 320 m fog). Scripted rowing crossed in 81 s (band 60–90). Recommendation: keep for the demo; the real sea layout (7 lights on the horizon) is Story-phase level design — waiting for: level design
- [ ] Lamp-room music box — the room prefab has one on `MusicBox_Socket` 1.8 m from the seated eye (out of the 0.7 m reach); the slice hides it and places the keepsake at 03-content's spot (0.6 m right, 0.3 m high). Recommendation: ask the modeler to move the socket — waiting for: modeler
- [ ] Meta Interaction SDK grabbing in the lamp room — the goal asked for ISDK; the slice uses the own `HandGrabber` on `InputGateway` (decision log 2026-12-12). Recommendation: keep for the demo (one input path, headless test seam); add ISDK grab interactables on the same `Grabbable` objects after the [Quest] feel test if hand-poses are wanted — waiting for: user
- [x] Father's voice — RESOLVED 2026-12-17 (decision log): Vietnamese, VieNeu-TTS "Phạm Tuyên" at tempo 0.9, picked by the user by ear; OmniVoice dropped (CC-BY-NC). Was: VoiceStudio profile `ffbff815` was picked from measurements, not by ear; samples are in the VoiceStudio history (2026-12-12). Also open: the licence of the model `k2-fsa/OmniVoice` for a released game, and `03-content.md` says "The father speaks English" while `01-concept.md` says he always speaks Vietnamese. Recommendation: keep the profile if it sounds warm and slow enough, Vietnamese, check the model licence before release — waiting for: user
- [ ] Audio mix (`05-audio.md`) — bus levels, voice ducking of the music, max simultaneous voices and the spatializer are not decided (the sheet O8 gives only relative levels). Recommendation: 4 mixer groups Voice / SFX / Ambience / Music, music ducked 6 dB under the father's voice, 16 real voices, Unity built-in 3D audio for the demo (Meta XR Audio SDK is a package install, ask first) — waiting for: user
- [ ] Sounds without a source in sheet O8 — the flame burst when the light comes on (scene 6), the mirror stand / lens frame joint (scene 5) and the notebook paper (scene 5) are in O7 / O13 but have no O8 row; the build plays generated `SFX_FlameBurst` / `SFX_LensTurn`, nothing for paper. Recommendation: Ngân adds 3 rows (CC0 packs already used: Kenney impact / RPG audio) — waiting for: user (Ngân)
- [ ] Credits for CC-BY audio — `SFX_Bell` (bob.burgess, CC-BY 3.0), `SFX_KeyClick` (PatrickLieberkind, CC-BY 4.0), `SFX_Horn` (inchadney, CC-BY 4.0) need the author named; the demo has no credits screen. Recommendation: a credits line on the title card of scene 9 or in the pause menu, plus the submission notes — waiting for: user
- [ ] Real audio not wired or not final (2026-12-12, `05-audio.md` Status column) — files exist but nothing plays them: `SFX_WindLoop`, `SFX_OarSplash_01–04` (the oars play the generated `Paddle_*` of `OarFeedbackBuilder`), `SFX_RadioStaticLoop`, `SFX_MatchScrape_02`, `SFX_KeyClick_02/03`, `SFX_WoodCreak_01/02`, `SFX_RockHit`, `SFX_Grab`, `Music_Rowing`; the 3 Kenney sounds (`SFX_RingClack`, `SFX_RadioClick`, `SFX_Grab`) are stand-ins until the packs are downloaded by hand from kenney.nl; the wood pack's hits and squeaks are 0.3–0.5 s, shorter than the 0.5–2 s planned; `Music_LightOn` is 12.6 s, not 15–20 s; no cut has been heard by a person yet. Recommendation: Ngân listens to the cuts, then wire the new clips through the builders (game-feature) — waiting for: user
- [x] A is both "talk to the radio" (hold) and "step ashore / back in" (press while the step tick was given) — answered 2026-12-13 (user chose the recommendation over "tap = step, hold = talk"): while a step is offered, A is the step and the radio ignores that press and its release (`PushToTalkGate`, `ShoreController.stepOffered`)
- [x] Memory narration length — RESOLVED 2026-12-14 (decision log): the memory lasts max(15 s, narration + 2 s) ≈ 28.5 s, the narration is never cut. Was: the FINAL text of `memory.narration` recorded with profile C is 26.5 s (`VO_Memory_01`, 2026-12-13) but the memory lasts 15 s (decision 2026-12-12; the narration starts at 0.5 s, the fade out at 14 s), so the last ~12 s are cut. Recommendation: shorten the text to ≤ 13 s (~45 words) and re-record; alternative: memory 28 s (total chapter time +13 s, still inside 6–8.5 min) — waiting for: user
- [ ] Radio numbers without a design value (2026-12-13, built with these): "stuck" also needs the bow to turn < 45° in total over those strokes; a stroke is progress from 0.25 m; "almost there" at 25 % of the crossing's starting distance, never under 23 m; the duck releases after 0.25 s of silence. Recommendation: keep until the [User] playtest of scenes 2–3 — waiting for: playtest
- [ ] On-foot starting points (decision log 2026-12-12): standing eye height 1.6 m, step-back-in reach 2.0 m, vignette angles Low 40°→55° / High 28°→42°, ledge drop 0.35 m — waiting for: [User] feel check in the headset
- [ ] Visual prompt for "you can step ashore / back in" — built: haptic tick only (no UI system yet). Recommendation: a small controller-icon hint (A) at the dock the first time, per the controller-hints row in `02-gameplay.md` — waiting for: UI pass (skill `vr-ui`)
- [ ] Head inside walls on foot (room-scale lean through the WoodHouse walls): no wall-penetration cue yet (skill `vr-locomotion` rule 3). Recommendation: fade the view toward black while the head is inside geometry — waiting for: headset test

- [ ] Focus lost (system menu, headset off) pauses without opening the pause menu; on focus regain the game resumes by itself. Skill `vr-ui` wants resume only on the player's action. Recommendation: open the pause menu on focus loss so Continue resumes — waiting for: user
- [ ] Music / Effects / Voice volumes are saved but change nothing until the audio mixer exists (skill `audio`). Recommendation: build the mixer groups with the first music/voice assets — waiting for: audio pass
- [ ] G01 shows 8 s after `RowingPool` loads (stand-in); the real trigger is the father's line (1) at the start of scene 3, and "Hold A to speak" does nothing until the radio AI exists. Recommendation: switch the trigger when the dialogue system raises `GuideRequested("G01")` — waiting for: radio AI
- [ ] Guide card controller drawings (sheet column E, Rose): only the G01 mock exists as a full card image. Recommendation: deliver each drawing alone, transparent PNG ~280 × 400 px — waiting for: Rose

## Risks

| Risk | Likelihood | Impact | Spike / mitigation | Phase | Status |
|---|---|---|---|---|---|
| Two-hand physics paddle feels floaty, unresponsive or tiring | medium | high | Foundation spike: paddle + boat in a flat pool, tune to the feel targets in `01-concept.md`, user feel check | Foundation | open |
| Transparent water + mist/fog + caves miss 72 Hz on Quest 3 | medium | high | Foundation spike: water shader + fog in the sandbox on device, GPU ms per element in `09-performance.md`; fallback: opaque water with fake depth, height fog only | Foundation | open |
| Boat motion and currents cause discomfort | low–medium | high | Foundation spike: speed / yaw / current caps from the concept, no camera pitch-roll, optional vignette; comfort check by the user (Foundation) and ≥ 3 fresh testers in Gameplay playtest round 1 | Foundation | open |
| Paddle as both movement and tool confuses players or knocks objects by accident | medium | medium | Gameplay prototype: 3 greybox puzzles that need hooking / pushing; observe accidental hits and confusion in playtest | Gameplay | open |
| Water mechanics (current, level, floating, light) too thin for 15 varied puzzles | medium | high | Gameplay prototype: paper + greybox 8 puzzle ideas, keep the 5 best, check variety before content production | Gameplay | open |
| Water levels and flow between basins hard to simulate deterministically | low | medium | Gameplay: basin/flow model in plain C# with EditMode tests (levels as numbers, not fluid sim); visuals follow the model | Gameplay | open |

- **Scene 2 "Into the boat" lower bound (2026-12-12, Chapter 1 scenario).** The demo flow gives 30–45 s and ends the scene
  after ~10 m rowed. A scripted player that obeys each of the father's lines at once finishes all tutorial beats and the 10 m
  in 25.6 s (full chapter 397.9 s, inside 6–7.5 min). Recommended: keep the 10 m end and the 30–45 s estimate for first-time
  players; confirm with the first human playtest. If real players also finish under 30 s, end scene 2 on "praise given and
  ≥ 10 m" instead. Waiting for: playtest [User].
- [ ] Music / effects / voice volume sliders — hidden since 2026-12-14 (they wrote `GameSettings` but nothing read them). Wiring them needs exposed GameMix group volumes, which take the groups away from the `FatherSpeaking` duck snapshot; options: a send/return "user" group per bus, or scaling the sources. Recommendation: add child groups `Music/User`, `SFX/User`, `Voice/User` with exposed volumes (the duck stays on the parents) — waiting for: Mac with the Editor

## 2026-12-14 — Editor crash when PlayMode tests exit Play mode (Mac)

**Resolved 2026-12-14:** `SettingsService` set `XRSettings.eyeTextureResolutionScale` on every Persistent load; in the
Editor it has no effect and the repeated reallocations crashed the XR shutdown. Now set in players only
(`QualityTierValues.SetsEyeScale`); the next full `verify.sh --playmode` printed VERIFY OK.

Unity 6000.3.29f1 crashes in `XRDisplaySubsystem::Shutdown` → `XRTextureManager::RequestDestroyTexture` when the PlayMode
test run leaves Play mode with the Meta XR Simulator as the active OpenXR runtime (3 times on 2026-12-14). All tests finish
first (TestResults.xml), but `verify.sh --playmode` never reaches its scenarios. Options for the user: run PlayMode tests
with another OpenXR runtime (machine setting), update OpenXR / Meta XR packages, or keep running verify in parts.

## 2026-12-14 — Chapter 1 demo: decisions left to the user

- Voice language: RESOLVED 2026-12-17, the father speaks Vietnamese.
- [ ] Radio input language — the father answers in Vietnamese but Wit.ai listens in English (`radio/README.md`). Recommendation: a Vietnamese Wit app (or Claude classifying a Vietnamese transcript) so the player can ask in Vietnamese — waiting for: user
- Lamp-room walking: keep the fixed stand point (current build) or let the player walk in the lamp room?
- Scene-4 line `lamp.arrive` plays a placeholder clip (VO_Placeholder_Medium) until it is recorded.

## O7 review · 2026-12-17

Three decisions remain open. The playtest decision for Scene 8 is recorded in the [decision log](README.md).

- [ ] Scene 2 — start with both oars already held, or keep Grip to take them.
- [x] Scene 8 stays in LampRoom throughout the memory. The decision on 17 December 2026 retires the additive scene.
- [ ] Scenes 6→7 — reconcile the scripted music box location with its reachable stand.
- [ ] Scene 3 — confirm whether the rocks visible on the crossing match the scripted reef before deciding on changes.

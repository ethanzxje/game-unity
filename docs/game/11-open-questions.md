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
- [ ] MusicBox in the story — what is the MusicBox (LampRoom prop) for? (puzzle key, story beat, collectible)
- [ ] FresnelLens in the lamp room — swap `LampRoom_Interior`'s 3 spare lenses (~3 k tris) for the `FresnelLens_L/M/S` props (16 k at LOD0)? Recommendation: yes only if the room's budget rises to ~60 k after the [Quest] GPU measurement, otherwise ask the modeler for ≤ 1 k-tri spare lenses — waiting for: user + Quest measurement
- [ ] Landmark placement in `RowingPool` (WoodHouse north-west shallows, Ship1 moored north-east, 2026-12-12) is provisional; their MeshColliders are non-convex, so the boat bumper does not soften hits on the dock piles or the ship hull (see "Bumper on non-convex colliders") — waiting for: level design / Sandbox scene
- [ ] Easy rowing (the default style) has no section in `02-gameplay.md` — its rules (blades dip on the push, course hold, grip = reverse / brake, water grip, glide) and bands live only in `OarAssist`, `RowingScenarios` and `EasyRowingTests`; the measured values are in "Measured — oarlock rowing". Write the section and confirm the bands with the user after the headset feel test
- [ ] [User] Boat yaw feel after the oarlock tuning (decision log 2026-12-12): yaw inertia 40 kg·m² + linear yaw damping stop a turn ~0.2 s after the blades leave the water (comfortable, but less "boat-like" glide in the turn). Confirm in the headset or ask for a longer yaw glide (then the pivot band 20–30 °/s mean vs the 30 °/s peak cap needs a second look: the scripted pivot's peak is 1.36 × its mean)
- [x] Modeler to deliver a Rowboat hull with beam ≤ 0.9 m and no oars — answered 2026-12-12: not needed, the boat is rowed with its own oars at 3.3 × 1.4 m (decision log)
- [x] Switching paddle sides with the always-held paddle — answered 2026-12-12: moot, the single paddle is replaced by two oars (decision log)
- [ ] Rowing build vs the merged design (main, 2026-12-11 edits) — `02-gameplay.md` "Rowing with two hands" says Grip to hold, oar 2.0 m, oarlocks 0.4 m from the seat centre, lift 0–25°, no rowing backwards; the phase 1 build has the oars always held, oar 2.2 m, oarlocks ±0.66 m (model pivots), lift −25…+35°, brake / reverse by pulling both oars. Recommendation: keep the model geometry (2.2 m, ±0.66 m — it is the delivered boat), keep pull-both = brake (slowing down is needed for docking), decide Grip vs always held after the feel test — waiting for: user + Trịnh Khánh Linh (2026-12-12)
- [ ] Concept change not yet carried into the other docs — after the merge to main, `01-concept.md` / `02-gameplay.md` describe the lighthouse game (seven lighthouses, the father's AI radio, 24-hour demo), while `03-content.md`, `04-art-direction.md`, `10-roadmap.md` and the README decision log still describe the karst valley with lanterns. Recommendation: log the concept change in the decision log and update 03 / 04 / 10 with `game-design-docs` — waiting for: user (2026-12-12)
- [ ] A is both "talk to the radio" (hold) and "step ashore / back in" (press while the step tick was given). Built: the step takes A only while a step is possible. Recommendation: keep, and let the radio react to A only when no step is offered; revisit when the radio exists — waiting for: radio feature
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

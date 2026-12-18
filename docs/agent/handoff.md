# Handoff

Updated: 2026-12-18 · machine: mac (no Quest) · branch: feat/radio-voice-tools

## Now
- Phase: 1 — Foundation (gate open, 5/23).
- Item: [Sea1 Showcase](../captures/sea1-showcase/README.md) — 72 Hz, zero misses, ≤12.50 ms app GPU in each fixed view and rapid head turns on Quest 3.
- [Radio and coast review](../captures/playtest-fixes/README.md#radio-and-coast-review). No commits. Preserve the existing staging.
- The flat-topped radio is shared by both desks. The right hand arrives first, then both lift the set. Solid knit cuffs replace the wrist fade. The rig still carries the speaker at sea. Boat, oar and collider physics are unchanged.
- Sea1 and LampRoom share the golden light, wide ripples, weathered cottage, slate and distant landscape. Keep the gallery sea 18 m below the room for the ending's ship sightline. The denser prism still shows the wick.
- Restart Checkpoint re-enters Sea1 at the home jetty or resets LampRoom to puzzle arrival, retaining learned controls. New Journey clears them and replays Intro. Both preserve settings.
- Removed dialogue subtitles and toggle. Old settings load. The father uses 152 Vietnamese recordings (VieNeu Phạm Tuyên, tempo 0.9). Radio input still listens in English.
- Memory runs in LampRoom for 23.7 s with this voice take. Music box plays both sources. Leave Memory360 and its builder archived outside the build.
- Last verify: VERIFY OK 2026-12-18 (`--playmode`). 1,093 EditMode and 110 PlayMode passed. One no-XR assumption was inconclusive with Simulator. All 7 XR visibility and 12 oar checks passed. Intro through credits back to Start took 388.7 s.
- Local Quest test APK at `Builds/android/radio-coast-2026-12-18/TheSevenLights-Quest3-2026-12-18.apk`. Six scene entries, ARM64, verified v2 signature, no shader warnings. Keep this build local. The project still uses the template application ID and the Meta developer settings.

## Next
1. Use the [stereo comparisons](../captures/playtest-fixes/README.md#radio-and-coast-review) for the grip, glass and radio. PNGs stay local. Preserve fix0, fix1 and fix1Shaded for comparison.
2. Continue the earlier model pass after craft7 with lighthouse jetty and hamlet pilings, then lighthouse and sky. Keep boat and oar changes visual only.
3. After Sea1 geometry edits compile first, import own packs via `Quest3ArtBuilder.ImportOwnArt`, run `Sea1ModelFinishBuilder.Apply()`, bake Sea1, then run `Sea1ShelvesBuilder.RefreshShowcaseWater()` separately. Finish with `LampRoomFinishBuilder.Refresh(true)` to sync the windows and rebake the room reflection.
4. Repeat `tools/scenarios/sea1-graphics-budget.sh --showcase <fresh-name>` for all ten poses. Set `SEA1_REST_HANDS=1` for a separate stereo check with both hands at rest.

## Needs the other machine
- [Quest] Lamp puzzle step 3 (mirror): rim drag feel for top, bottom and side grabs, spot steadiness, light readability in both eyes, GPU cost of the beam and the three soft quads. Mount and light numbers are in `02-gameplay.md` §5 and `PuzzleTuning` (`mirror…` fields). No commit.
- [Quest] Check grip and cuff comfort, radio pickup and A, menu targeting and recovery, waves, prism visibility, memory audio, ending sightline and head turns in LampRoom. The new exterior adds draws there.
- [Quest] Profile unplugged for 60 s per view plus turns. Confirm the ≤0.1 ms water change and total GPU budget. The user deferred device measurement for Showcase work on 17 December.

## Open decisions
- Decided 18 December — hands only, dimmer lens, aged portable and a more natural pickup.
- User review remains open on tower red and fittings, turf and pale rock, sky3 vs sky2, S33 foam and the radio input language.

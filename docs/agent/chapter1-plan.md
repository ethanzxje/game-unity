# Chapter 1 vertical slice — working plan (agent notes, 2026-12-12)

Goal set by the user with /goal: one unbroken run intro → ending, 6–8.5 min (user 2026-12-12; was 6–7.5), numbers from the docs. Roadmap lines
"Chapter 1 …" in Phase 2/3 of `docs/game/10-roadmap.md`; decisions in the README decision log (2026-12-12 rows).

## Scenes and flow

| State (`ChapterState`) | Scene | Leaves on (channel) | Next |
|---|---|---|---|
| Intro | `Intro` (cut scene, third person, `IntroDirector`; replaces `Intro360`) | `IntroFinished` (48 s timeline) | IntoBoat |
| IntoBoat (tutorial) | `Sea1` | `TutorialFinished` (~10 m rowed) | RowToLighthouse |
| RowToLighthouse | `Sea1` | `BoatDocked` (bow ≤ 1.5 m, ≤ 0.8 m/s) | Docking |
| Docking | load `LampRoom` (0.5 s jump fade) | scene ready (GameFlow) | Puzzle |
| Puzzle | `LampRoom` | `LightIsLit` | LightOn |
| LightOn | `LampRoom` | `LightSequenceFinished` (15–20 s) | FindKeepsake |
| FindKeepsake | `LampRoom` | `KeepsakeSeen` (box in view ~1 s) | Keepsake |
| Keepsake | `LampRoom` | `KeepsakeOpened` (one key turn) + 5 s | Memory |
| Memory | overlay `Memory360` on LampRoom | `MemoryFinished` (15 s) | Ending |
| Ending | `LampRoom` (overlay unloaded) | `EndingFinished` (30 s) | Title |

`ChapterFlow` (Core/Flow, plain C#) decides; `GameFlow` executes (only scene changer, fades 0.5 s at chapter
changes). Adopting an already-open chapter scene in the Editor enters that scene's state (fast iteration).

## Modules

- Core/Flow: `ChapterFlow`, `ChapterState`, `ChapterSignal`, `ChapterTransition`; `GameFlow` + `ScreenFader.FadeTo(t, s)`.
- `Puzzle` (Core, Controls): `LampPuzzle`, `PuzzleTuning` SO, `MirrorAim`, `RingFit`, `LensAim`, `MatchStrike`,
  `ReturnToPlace`, `KeepsakeLogic`; grab layer `Grabbable` + `HandGrabber`; props + `LampPuzzleController`.
- `Radio` (Core, Controls): `HintSystem`, `Intent`, `IIntentClassifier` + `StubIntentClassifier`, `LinePicker`,
  `RadioLineTable` SO, `FatherRadio` (Persistent), `RadioSpeaker` + anchor (content scenes).
- `Story` (Core, Boat, Rowing, Controls): `RowingTutorial`, `CrossingBeats`, `DockingCheck`, `SeaJourneyDirector`,
  `Video360Timeline` + `Video360Player` (memory), `IntroDirector` + `CutSceneMath` (intro cut scene, cut fades through `cutFadeRequested`), `EndingSequence` + `EndingDirector`.

## Choices made without a doc number (logged as open questions)

- Ring "near the fit" haptic: within 5 cm. Matchbox tray travel 6 cm, open at ≥ 95 %. Strike: match head within
  2 cm of the striker moving ≥ 0.3 m/s. Out of reach (return-to-place): > 0.9 m from the seat eye point or below
  the floor + 0.05 m.
- Memory length: 15 s (user decision 2026-12-12; 15-video-360 updated, was 25 s).
- Lamp room seat: `Spawn_Point` (0, 0, 1.15) facing the lens; puzzle props at the 03-content offsets on greybox
  supports (mirror, ring tray, repair table) until the modeler delivers them.
- `Sea1` reuses the 100 m lagoon water; the 110 m route runs on the diagonal.

## Progress

- [x] Step 0 docs (decision log, roadmap lines)
- [x] Plain logic + EditMode tests, all green (verify 2026-12-12, EditMode 382): `ChapterFlow` (Core/Flow, 18 tests),
  `GameFlow` rewritten as chapter host (`runChapter`, 9 Void channels + `chapterStateChanged` Int, overlay push/pop,
  `Signal`, `SimulateChapterState`), `ScreenFader.FadeTo(t, s)`; Puzzle: `LampPuzzle`, `PuzzleRules`, `MirrorAim`,
  `RingFit`, `LensAim`, `StrikeDetector`, `ReturnToPlace`, `TraySlide`, `KeepsakeLogic`/`KeepsakeRules`; Story:
  `RowingTutorial`, `SeaRules`, `SeaInput`, `DockingCheck`, `CueTimeline`, `ChapterTimelines` (intro 48 / memory 15 /
  ending 30 s), `ShipTurn`; Radio: `HintSystem`, `Intent`, `IntentPriority`, `LinePicker`, `StubIntentClassifier`,
  `StubSpeechToText`, `IIntentClassifier`, `ISpeechToText`.
- [x] Runtime bridges compiled (verify 2026-12-12, EditMode 388): `InputGateway` (+PrimaryButton A/X, +trigger/button
  in `SimulateHand`, `HeadPose` + `SimulateHead`; RigBuilder wires `head`), `PuzzleTuning` SO, `Grabbable`,
  `HandGrabber`, `GrabFollow`, `LampPuzzleController` (Simulate* seams), `LampRoomLighting`, `KeepsakeController`
  (`SimulateTurnKey`), `ChapterStateVisibility` (Core/Flow), `SeaJourneyDirector`, `Video360Player`, `EndingDirector`,
  `FatherRadio` (persistent; `Ask`, `SimulateChapterState`), `RadioSpeaker` + `RadioSpeakerAnchor`, `RadioLineTable`.
- [x] Builders + assets: `make_placeholders.py` (28 clips, since replaced by real sounds by the audio session),
  `father_lines.tsv` (94 lines), `ChapterAssetsBuilder`, `LampRoomBuilder`, `Sea1Builder`, `Video360Builder`, SceneBuilder.
- [x] M1 wiring · [x] M2 interactions (own HandGrabber, not ISDK — open question) · [x] M3 LampRoom (≤ 48 k tris PENDING Quest)
  · [x] M4 · [x] M5 sea · [~] M6 360 (stills; `.mp4` PENDING User) · [~] M7 radio (placeholder voice; PENDING User)
  · [x] M8 ending · [x] M9 full scenario — VERIFY OK --playmode 2026-12-12 (EditMode 410, PlayMode 46), all 8 bands PASS;
  vr-code-reviewer round 2: 0 BLOCKING.

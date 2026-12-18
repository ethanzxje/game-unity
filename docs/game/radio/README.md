# Radio AI: the father's voice

The plan comes from the team sheet tab O5 (`team-sheet/03-radio-ai.md`). Hints follow O6
(`team-sheet/04-puzzle-controls-guide.md`) and scene lines follow O7 (`16-scene-script.md`). The game is in
**English** for the player's speech (user decision 2026-12-12). Since 2026-12-17 the father's recorded answers are
**Vietnamese** (`text_vi`, `05-audio.md` Voice production); the Wit / Claude input stays English (open question).

## Flow

1. Hold **A** to talk and release to send, from scene 2 on. While a step ashore / back in is offered (the haptic
   tick of `ShoreController`), A belongs to the step: a press that starts then, and its release, are not sent to the
   radio (`PushToTalkGate`, user decision 2026-12-13). A recording already running keeps going until release.
2. **Wit.ai** (Meta Voice SDK `com.meta.xr.sdk.voice` 85.0.1) turns speech into text and classifies it in one request.
   It returns intents with a confidence (0–1). Radio static plays while the player waits.
3. The intent is picked in this order (`IntentChain`, user decision 2026-12-12): **Claude Haiku 5.5**
   (`claude-haiku-5-5`, Messages API over `UnityWebRequest`, structured output = one of the 22 Wit names, timeout 3 s;
   `ClaudeIntentRequest`, sent by `WitRadioVoice`) from the transcript → Wit's own intent → the offline phrase match
   (`LocalIntentMatcher`: the nearest of the 234 training phrases, word overlap ≥ 0.5) → I17. Claude needs the key
   file `radio-keys.json` = `{"anthropic_api_key":"…"}` (never in the repo or the build): on the Quest
   `adb push radio-keys.json /sdcard/Android/data/<package>/files/`, on the Mac `~/.config/the-seven-lights/`.
   Without it the radio still answers from Wit / the offline match. Measured 2026-12-12: the Wit app returns **no
   intents** for any text (even its own training phrases), so before this chain every question ended in I17.
   `IntentResolver` maps the Wit intent names to `Intent` (I01–I22) and picks one. Candidates below 0.6 are ignored;
   the rest are ranked by `IntentPriority` (I22 → I04 / I02 → others), ties go to the most confident. If nothing
   remains → I17 ("the signal's weak, say again").
4. `FatherRadio.Ask(intent)` → `HintSystem` picks the reply (hint ladder 1 → 2 → 3 → 3, check-ins 20 s / +40 s) and
   `RadioLineTable` (built from `Assets/_Game/Data/Radio/father_lines.tsv`) gives the clip; `LinePicker` rotates the
   variants so a line never plays twice in a row.
5. The clip plays from the loaded scene's `RadioSpeaker` after a burst of static (≤ 0.35 s; the voice starts when the
   burst has ended). One line at a time: scripted lines queue at the back, answers to the player go to the front.
6. While the father speaks (static included) `FatherRadio` raises `RadioSpeaking`; `RadioMixDucker` moves the
   `GameMix` mixer to the snapshot `FatherSpeaking` (Music and Ambience −6 dB, attack 0.2 s) and back to `Normal`
   (release 0.6 s) after 0.25 s of silence, so two lines back to back do not pump the music (`05-audio.md` Mix).

An LLM (Claude Haiku 5.5) is called at play time only to **classify** the question into one of the 22 intents
(step 3). Every reply is still a prewritten, recorded line, so the father never improvises, never gives away an answer
or a secret, and still answers offline (Wit's intent, then the offline phrase match; O5 rules).

## When the father speaks on his own (scenes 2–3)

`RowingTutorial` (plain C#, `SeaRules` numbers, `02-gameplay.md` §2–3):

| Line | When | Repeats |
|---|---|---|
| tutorial steps (`row.takeoars` … `row.praise`) | once each, in order | never |
| `row.turnaround` | bow > 90° off the lighthouse for 10 s | again only after the bow came back within 30°; the hint context goes back to the step / crossing then |
| `row.stuck` | ≥ 4 strokes within 8 s moved the boat < 1 m and the bow turned < 45° in total | after the boat moved 5 m |
| `row.circle` | one-way heading change ≥ 270° within 10 s, side strokes only | after the boat moved 5 m |
| `sea.followbell` | off course (> 30°) for 20 s | every 30 s while still off course, at most 3 times, a different wording each time |
| `sea.reef`, `sea.halfway`, `sea.almost` | reef < 8 m; half / a quarter (≥ 23 m) of the distance to the lighthouse when the crossing began | never; halfway is skipped when "almost there" is already due |

In the crossing at most one of these lines per 15 s (answers to the player are not limited). Each stroke that moved the
boat ≥ 0.25 m raises `HintProgress`, which resets the idle check-in timer: the father does not ask "still there?" while
the player rows.

## Files

| What | Where |
|---|---|
| Father's lines the game loads (id, step, level, variants) | `Assets/_Game/Data/Radio/father_lines.tsv` → `FatherLines.asset` |
| English script draft (~300 takes from O5/O6/O7) for writing and recording the variants | `docs/game/radio/father-lines-draft.en.txt` |
| Logic (plain C#) | `Assets/_Game/Scripts/Radio/` (`HintSystem`, `IntentPriority`, `IntentResolver`, `IntentChain`, `LinePicker`, `RadioQueue`, `PushToTalkGate`, `VoiceAsker`, `SpeakingGate`); bridges `FatherRadio`, `RadioMixDucker`; microphone `Scripts/Voice/WitRadioVoice` |
| Sea lines (when the father speaks on his own) | `Assets/_Game/Scripts/Story/RowingTutorial.cs`, numbers in `SeaRules.cs` |
| Mixer | `Assets/_Game/Audio/Mix/GameMix.mixer` (built by `AudioMixBuilder`) |
| Tests | `Assets/_Game/Tests/EditMode/Radio/` (`RadioAiTests`, `RadioVoicePipelineTests`, `RadioMixTests`, `FatherLinesTableTests`, …), `Tests/EditMode/Story/RowingTutorialTests`, PlayMode `Chapter1ScenarioTests` (line order on the sea) |
| Wit training utterances (22 intents, 234 examples) | `docs/game/radio/wit-utterances.en.json` |

## Modes (logged once at start, `[Radio] AI mode: …`)

| Mode | When | What answers |
|---|---|---|
| `WitAndClaude` | Wit asset with a client token **and** `radio-keys.json` with an Anthropic key | Wit speech to text → Claude Haiku 5.5 picks the intent (3 s timeout) → Wit intent → offline match |
| `Wit` | Wit asset, no key file | Wit speech to text + Wit intent → offline match |
| `Offline` | no Wit asset / client token (default in the repo) | offline stub, no microphone; scripted lines only |

`RadioAiModes.Resolve` (plain C#, `RadioAiModeTests`). The mode line is printed by `WitRadioVoice.Start`, or by
`FatherRadio.Start` when there is no voice input at all. On Quest: `adb logcat -s Unity | grep "AI mode"`.

## Claude key (user steps)

1. Make `radio-keys.json` with `{"anthropic_api_key": "sk-ant-…"}`. Never put it in the repo.
2. Mac Editor: put it in `~/.config/the-seven-lights/`. Quest: `adb push radio-keys.json
   /sdcard/Android/data/<package>/files/` (that is `Application.persistentDataPath`).
3. Start the game and read the mode line: `WitAndClaude` = both found.

## Wit.ai setup (team account; user steps)

1. Create an app on wit.ai, language **English**, private.
2. Create the 22 intents named as in `IntentResolver` (`ToWitName`) (`greet`, `what_next`, … `discomfort`).
3. Import the examples in `wit-utterances.en.json`: run `python3 -I tools/radio/wit_upload.py` (asks for the Server
   token with a hidden prompt, or reads `WIT_SERVER_TOKEN`; creates missing intents, then `POST /utterances` in
   batches of 100 under Wit's 200/min limit; `--dry-run` checks the file only). Safe to re-run. Steps 2 and 3 are
   both done by the script. Then wait for training to finish.
4. In Unity: Meta → Voice SDK → Get Started, paste the **Server Access Token** there. It creates a `WitConfiguration`
   asset. The server token stays out of the repo. Only the client token goes into the build.
5. Test in the Wit app's Understanding tab and add any phrase that lands on the wrong intent.

## Not done yet

- [User] Approve the DRAFT wordings (`father_lines.tsv` status DRAFT, incl. `row.stuck`, `row.circle` and the 3
  wordings of `sea.followbell`).
- [User] A live test of the Claude and Wit paths with a real key (`radio-keys.json` outside the repo, the Wit asset
  with the client token). Agents test these paths with canned responses and a fake microphone only
  (`RadioAiTests`, `RadioVoicePipelineTests`).
- [Quest] Hear the voice and the ducking in the headset, logcat `[Radio]` (debug builds only), 72 Hz.
- The memory narration (`VO_Memory_01`, ~26.5 s) is no longer cut: the memory lasts max(15 s, clip + 2 s)
  (`ChapterTimelines.MemoryLength`, decision log 2026-12-14).

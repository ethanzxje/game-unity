# Radio AI: the father's voice (English)

The plan comes from the team sheet tab O5 (`team-sheet/03-radio-ai.md`). Hints follow O6
(`team-sheet/04-puzzle-controls-guide.md`) and scene lines follow O7 (`16-scene-script.md`). The game is in
**English** (user decision 2026-12-12): the player speaks English and the father answers in English.

## Flow

1. Hold **A** to talk and release to send, from scene 2 on. The radio listens only while the A press is not taken
   by stepping ashore (open question in `11-open-questions.md`).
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
5. The clip plays from the loaded scene's `RadioSpeaker` after a burst of static.

No large language model is called at play time. Every reply is a prewritten line, so the father never improvises,
never gives away an answer or a secret, and still works offline (O5 rules).

## Files

| What | Where |
|---|---|
| Father's lines the game loads (id, step, level, variants) | `Assets/_Game/Data/Radio/father_lines.tsv` → `FatherLines.asset` |
| English script draft (~300 takes from O5/O6/O7) for writing and recording the variants | `docs/game/radio/father-lines-draft.en.txt` |
| Logic (plain C#) | `Assets/_Game/Scripts/Radio/` (`HintSystem`, `IntentPriority`, `IntentResolver`, `LinePicker`, `RadioQueue`); bridge `FatherRadio` |
| Tests | `Assets/_Game/Tests/EditMode/Radio/` |
| Wit training utterances (22 intents, 234 examples) | `docs/game/radio/wit-utterances.en.json` |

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

- The Wit bridge: implement `ISpeechToText` + `IIntentClassifier` with an `AppVoiceExperience` (hold A → `Activate`,
  release → `Deactivate`), results → `IntentResolver.Resolve` → `FatherRadio.Ask`. Today `FatherRadio` uses
  `StubSpeechToText` / `StubIntentClassifier`. It waits for the Wit app and token. Needs a request timeout (O4: an
  answer ≤ 5 s); on timeout → I02 of the current step.
- A is both "talk" and "step ashore" (`ShoreController`): open question.
- Hearing the recordings in the headset. The father's voice is recorded in English with VoiceStudio, profile C
  (`tools/audio/make_father_voice.py`, `05-audio.md` Voice production; user 2026-12-12). `VO_Intro_01`–`03` and
  `VO_Memory_01` (intro and memory timelines) are still placeholder tones.

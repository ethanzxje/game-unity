# Radio AI: the father's voice (English)

The plan comes from the team sheet tab O5 (`team-sheet/03-radio-ai.md`). Hints follow O6
(`team-sheet/04-puzzle-controls-guide.md`) and scene lines follow O7 (`16-scene-script.md`). The game is in
**English** (user decision 2026-12-12): the player speaks English and the father answers in English.

## Flow

1. Hold **A** to talk and release to send, from scene 2 on. The radio listens only while the A press is not taken
   by stepping ashore (open question in `11-open-questions.md`).
2. **Wit.ai** (Meta Voice SDK `com.meta.xr.sdk.voice` 85.0.1) turns speech into text and classifies it in one request.
   It returns intents with a confidence (0–1). Radio static plays while the player waits.
3. `IntentResolver` maps the Wit intent names to `Intent` (I01–I22) and picks one. Candidates below 0.6 are ignored;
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
3. Import the examples in `wit-utterances.en.json` with the HTTP API: `POST https://api.wit.ai/utterances?v=20240304`,
   body = the JSON array, header `Authorization: Bearer <SERVER token>`. Or type them into the app's Understanding tab.
   Then wait for training to finish.
4. In Unity: Meta → Voice SDK → Get Started, paste the **Server Access Token** there. It creates a `WitConfiguration`
   asset. The server token stays out of the repo. Only the client token goes into the build.
5. Test in the Wit app's Understanding tab and add any phrase that lands on the wrong intent.

## Not done yet

- The Wit bridge: implement `ISpeechToText` + `IIntentClassifier` with an `AppVoiceExperience` (hold A → `Activate`,
  release → `Deactivate`), results → `IntentResolver.Resolve` → `FatherRadio.Ask`. Today `FatherRadio` uses
  `StubSpeechToText` / `StubIntentClassifier`. It waits for the Wit app and token. Needs a request timeout (O4: an
  answer ≤ 5 s); on timeout → I02 of the current step.
- A is both "talk" and "step ashore" (`ShoreController`): open question.
- Recording or TTS of the variants. The father's voice: Wit TTS or a real voice actor (user's choice).

# Radio AI: the father's voice (English)

The plan comes from the team sheet tab O5 (`team-sheet/03-radio-ai.md`). Hints follow O6
(`team-sheet/04-puzzle-controls-guide.md`) and scene lines follow O7 (`16-scene-script.md`). The game is in
**English** (user decision 2026-12-12): the player speaks English and the father answers in English.

## Flow

1. Hold **A** to talk and release to send, from scene 2 on. The radio listens only while the A press is not taken
   by stepping ashore (open question in `11-open-questions.md`).
2. **Wit.ai** (Meta Voice SDK `com.meta.xr.sdk.voice` 85.0.1) turns speech into text and classifies it in one request.
   It returns intents with a confidence (0–1). Radio static plays while the player waits.
3. `IntentResolver` picks one intent. Candidates below 0.6 are ignored. I22 (discomfort) wins first, then I04 / I02,
   then the most confident one. If nothing remains → I17 ("the signal's weak, say again").
4. `RadioBrain` picks the line keys from the current `RadioStep` and the transcript. It follows the hint ladder
   1 → 2 → 3 → 3 and never repeats the take it just said. After 20 s without progress the father checks in, and
   again after 40 s more (at most 2 per step). If no answer comes back, it plays the I02 line of the current step.
5. The game plays the recorded clip of each key from the radio's 3D speaker and shows its text as a subtitle.

No large language model is called at play time. Every reply is a prewritten line, so the father never improvises,
never gives away an answer or a secret, and still works offline (O5 rules).

## Files

| What | Where |
|---|---|
| Father's lines (EN), one take per line `pool/n<TAB>text` | `Assets/_Game/Data/Radio/RadioLines.en.txt` |
| Logic (plain C#, no Unity) | `Assets/_Game/Scripts/Radio/` (`RadioBrain`, `IntentResolver`, `RadioTopics`, `RadioSteps`, `LampPuzzleSteps`, `RadioLineBook`) |
| Tests | `Assets/_Game/Tests/EditMode/Radio/` (they also check the line file: every pool present, replies ≤ 24 words, never "AI") |
| Wit training utterances (22 intents, 234 examples) | `docs/game/radio/wit-utterances.en.json` |

Clip names: key `I02.Rowing/3` → `I02_Rowing_3.wav` (`RadioLineBook.ClipName`).

## Wit.ai setup (team account; user steps)

1. Create an app on wit.ai, language **English**, private.
2. Create the 22 intents named as in `RadioIntents.WitNames` (`greet`, `what_next`, … `discomfort`).
3. Import the examples in `wit-utterances.en.json` with the HTTP API: `POST https://api.wit.ai/utterances?v=20240304`,
   body = the JSON array, header `Authorization: Bearer <SERVER token>`. Or type them into the app's Understanding tab.
   Then wait for training to finish.
4. In Unity: Meta → Voice SDK → Get Started, paste the **Server Access Token** there. It creates a `WitConfiguration`
   asset. The server token stays out of the repo. Only the client token goes into the build.
5. Test in the Wit app's Understanding tab and add any phrase that lands on the wrong intent.

## Not done yet

- The Unity bridge: an `AppVoiceExperience` on the radio, hold A → `Activate`, release → `Deactivate`, results →
  `IntentResolver` → `RadioBrain` → AudioSource. It waits for the Wit app and token. When it loads the line file it
  must log one error if `RadioLineBook.Errors` is not empty or the `I17` pool is missing. It passes
  `glassInButNoFlame` on every `SetStep` call, and it calls `Tick` only while the radio is neither listening nor
  speaking. It needs a request timeout (O4 target: an answer ≤ 5 s); on timeout → `NoAnswer()`.
- Resolver note: `puzzle_help` beats `ask_hint`, whatever their confidence (review). Test it against real Wit
  confidences, then decide.
- Recording or TTS of the about 300 takes. The father's voice: Wit TTS or a real voice actor (user's choice).
- Not translated, because the logic does not use them: the O5 I04 per-situation lines other than "dropped" (the O6
  hint ladder answers I04).

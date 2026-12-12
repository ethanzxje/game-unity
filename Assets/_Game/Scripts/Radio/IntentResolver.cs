using System.Collections.Generic;

namespace MyVrGame.Radio
{
    /// <summary>One intent Wit.ai returned, with its confidence 0–1.</summary>
    public readonly struct IntentCandidate
    {
        public readonly string WitName;
        public readonly float Confidence;

        public IntentCandidate(string witName, float confidence)
        {
            WitName = witName;
            Confidence = confidence;
        }
    }

    /// <summary>
    /// Picks one intent from what Wit.ai returned (team sheet O5 notes, "priority order"): candidates under the
    /// confidence floor are ignored; I22 (discomfort) wins over everything, then I04/I02 (the puzzle in hand), then the
    /// most confident; nothing usable or no words heard → I17 (the father did not hear).
    /// </summary>
    public static class IntentResolver
    {
        /// <summary>Lowest Wit confidence the radio acts on; under it the father asks again (I17).</summary>
        public const float MinConfidence = 0.6f;

        /// <summary>The intent to answer.</summary>
        public static RadioIntent Resolve(string transcript, IReadOnlyList<IntentCandidate> candidates)
        {
            if (string.IsNullOrWhiteSpace(transcript) || candidates == null) return RadioIntent.Unclear;

            RadioIntent best = RadioIntent.None;
            float bestConfidence = -1f;
            bool puzzle = false;
            bool whatNext = false;
            for (int i = 0; i < candidates.Count; i++)
            {
                IntentCandidate c = candidates[i];
                // NaN compares false: a broken confidence is ignored.
                if (!(c.Confidence >= MinConfidence)) continue;
                RadioIntent intent = RadioIntents.FromWitName(c.WitName);
                if (intent == RadioIntent.None) continue;
                if (intent == RadioIntent.Discomfort) return RadioIntent.Discomfort;
                if (intent == RadioIntent.PuzzleHelp) puzzle = true;
                if (intent == RadioIntent.WhatNext) whatNext = true;
                if (c.Confidence > bestConfidence)
                {
                    best = intent;
                    bestConfidence = c.Confidence;
                }
            }

            if (puzzle) return RadioIntent.PuzzleHelp;
            if (whatNext) return RadioIntent.WhatNext;
            return best == RadioIntent.None ? RadioIntent.Unclear : best;
        }
    }
}

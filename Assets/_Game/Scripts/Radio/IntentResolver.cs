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
    /// Turns what Wit.ai returned (Voice SDK, docs/game/radio/README.md) into one <see cref="Intent"/>: candidates under
    /// the confidence floor or with an unknown name are ignored; the rest are ranked by <see cref="IntentPriority"/>
    /// (I22 → I04/I02 → others), ties go to the most confident; no words or nothing usable → I17.
    /// </summary>
    public static class IntentResolver
    {
        /// <summary>Lowest Wit confidence the radio acts on (team sheet O5); under it the father asks again (I17).</summary>
        public const float MinConfidence = 0.6f;

        /// <summary>Wit intent names, index = (int)<see cref="Intent"/> (index 0 = None, never sent by Wit).</summary>
        private static readonly string[] WitNames =
        {
            "", "greet", "what_next", "rowing_help", "puzzle_help", "ask_hint", "check_progress", "controls",
            "keepsake", "lighthouses", "storm_night", "where_father", "memories", "island", "feelings", "acknowledge",
            "off_topic", "unclear", "repeat", "who_are_you", "player_emotion", "family", "discomfort",
        };

        /// <summary>Wit intent name of <paramref name="intent"/> ("" for None).</summary>
        public static string ToWitName(Intent intent) => WitNames[(int)intent];

        /// <summary>The intent named <paramref name="witName"/> in the Wit app, or None.</summary>
        public static Intent FromWitName(string witName)
        {
            if (string.IsNullOrEmpty(witName)) return Intent.None;
            for (int i = 1; i < WitNames.Length; i++)
            {
                if (WitNames[i] == witName) return (Intent)i;
            }
            return Intent.None;
        }

        /// <summary>The intent to answer.</summary>
        public static Intent Resolve(string transcript, IReadOnlyList<IntentCandidate> candidates)
        {
            if (string.IsNullOrWhiteSpace(transcript) || candidates == null) return Intent.I17Unclear;

            Intent best = Intent.None;
            float bestConfidence = -1f;
            for (int i = 0; i < candidates.Count; i++)
            {
                IntentCandidate c = candidates[i];
                // NaN compares false: a broken confidence is ignored.
                if (!(c.Confidence >= MinConfidence)) continue;
                Intent intent = FromWitName(c.WitName);
                if (intent == Intent.None) continue;
                int rank = IntentPriority.Rank(intent);
                int bestRank = IntentPriority.Rank(best);
                if (rank < bestRank || (rank == bestRank && c.Confidence > bestConfidence))
                {
                    best = intent;
                    bestConfidence = c.Confidence;
                }
            }
            return best == Intent.None ? Intent.I17Unclear : best;
        }
    }
}

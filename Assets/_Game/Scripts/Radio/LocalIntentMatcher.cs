using System;
using System.Collections.Generic;

namespace MyVrGame.Radio
{
    /// <summary>
    /// Offline intent pick (docs/game/radio/README.md): the training phrase (<see cref="IntentUtterances"/>, the same 234
    /// phrases the Wit app was given) whose words overlap most with what was heard. Used when neither Claude nor Wit.ai
    /// returns an intent (2026-12-12: the Wit app returned no intents at all), so the radio still answers the question.
    /// </summary>
    public sealed class LocalIntentMatcher
    {
        /// <summary>Lowest word overlap (shared words / all words of both, 0–1) that counts as a match.</summary>
        public const float MinScore = 0.5f;

        private static readonly char[] Separators = { ' ', ',', '.', '?', '!', ';', ':', '-', '"', '\t', '\n' };

        private readonly string[][] words;
        private readonly Intent[] intents;
        private readonly HashSet<string> heard = new HashSet<string>();

        public LocalIntentMatcher() : this(IntentUtterances.Texts, IntentUtterances.Intents)
        {
        }

        public LocalIntentMatcher(string[] texts, Intent[] intentOfText)
        {
            int n = texts != null && intentOfText != null ? Math.Min(texts.Length, intentOfText.Length) : 0;
            words = new string[n][];
            intents = new Intent[n];
            for (int i = 0; i < n; i++)
            {
                words[i] = Split(texts[i]);
                intents[i] = intentOfText[i];
            }
        }

        /// <summary>The intent of the nearest phrase, or None when nothing is near enough (or nothing was said).</summary>
        public Intent Match(string transcript)
        {
            string[] said = Split(transcript);
            if (said.Length == 0)
            {
                return Intent.None;
            }
            heard.Clear();
            for (int i = 0; i < said.Length; i++)
            {
                heard.Add(said[i]);
            }
            float best = 0f;
            Intent pick = Intent.None;
            for (int p = 0; p < words.Length; p++)
            {
                string[] phrase = words[p];
                if (phrase.Length == 0)
                {
                    continue;
                }
                int shared = 0;
                for (int w = 0; w < phrase.Length; w++)
                {
                    if (heard.Contains(phrase[w]))
                    {
                        shared++;
                    }
                }
                float score = shared / (float)(heard.Count + phrase.Length - shared);
                if (score > best)
                {
                    best = score;
                    pick = intents[p];
                }
            }
            return best >= MinScore ? pick : Intent.None;
        }

        private static string[] Split(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return Array.Empty<string>();
            }
            string[] parts = text.ToLowerInvariant().Replace("'", "").Split(Separators, StringSplitOptions.RemoveEmptyEntries);
            // A phrase's own repeated words count once.
            var unique = new List<string>(parts.Length);
            for (int i = 0; i < parts.Length; i++)
            {
                if (!unique.Contains(parts[i]))
                {
                    unique.Add(parts[i]);
                }
            }
            return unique.ToArray();
        }
    }
}

namespace MyVrGame.Radio
{
    /// <summary>
    /// How the father's radio understands the player (docs/game/radio/README.md "Modes"): offline phrase match only,
    /// Wit.ai (speech to text + its intents, then the offline match), or Wit.ai + Claude (Claude picks the intent from
    /// Wit's transcript; Wit's intent and the offline match are the fallbacks, <see cref="IntentChain"/>).
    /// </summary>
    public enum RadioAiMode
    {
        /// <summary>No Wit client token (or no Voice SDK object): the offline stub, no microphone.</summary>
        Offline,
        /// <summary>Wit.ai configured, no Anthropic key file.</summary>
        Wit,
        /// <summary>Wit.ai configured and the Anthropic key file found.</summary>
        WitAndClaude,
    }

    /// <summary>Resolves and names the radio's AI mode (logged once at start). Plain C#.</summary>
    public static class RadioAiModes
    {
        /// <summary>Claude needs Wit's transcript: without Wit the mode is Offline even with a key.</summary>
        public static RadioAiMode Resolve(bool witConfigured, bool claudeKey)
        {
            if (!witConfigured)
            {
                return RadioAiMode.Offline;
            }
            return claudeKey ? RadioAiMode.WitAndClaude : RadioAiMode.Wit;
        }

        /// <summary>The log line for a mode (no player-facing text).</summary>
        public static string LogLine(RadioAiMode mode)
        {
            switch (mode)
            {
                case RadioAiMode.WitAndClaude:
                    return "[Radio] AI mode: WitAndClaude (Wit.ai speech to text, Claude picks the intent; Wit intent / offline match as fallback)";
                case RadioAiMode.Wit:
                    return "[Radio] AI mode: Wit (Wit.ai speech to text and intents, offline match as fallback; no " + RadioKeys.FileName + ")";
                default:
                    return "[Radio] AI mode: Offline (no Wit client token: offline stub, the father answers scripted questions only)";
            }
        }
    }
}

namespace MyVrGame.Radio
{
    /// <summary>
    /// Which classifier's answer the radio uses for one question (docs/game/radio/README.md, user 2026-12-12): Claude
    /// first, then Wit.ai's own intent, then the offline phrase match; nothing heard or nothing matched = I17 (the father
    /// asks again).
    /// </summary>
    public static class IntentChain
    {
        public static Intent Pick(string transcript, Intent claude, Intent wit, Intent local)
        {
            if (string.IsNullOrWhiteSpace(transcript))
            {
                return Intent.I17Unclear;
            }
            if (claude != Intent.None)
            {
                return claude;
            }
            if (wit != Intent.None && wit != Intent.I17Unclear)
            {
                return wit;
            }
            return local != Intent.None ? local : Intent.I17Unclear;
        }
    }
}

namespace MyVrGame.Radio
{
    /// <summary>
    /// Stand-in until a real speech-to-text is approved: every press of A "says" <see cref="Phrase"/> ("hint" by default),
    /// so A works as "ask for a hint" in the demo and tests can script other phrases.
    /// </summary>
    public sealed class StubSpeechToText : ISpeechToText
    {
        public string Phrase { get; set; } = "hint";

        public string LastTranscript() => Phrase;
    }
}

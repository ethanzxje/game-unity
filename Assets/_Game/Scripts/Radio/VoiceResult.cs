namespace MyVrGame.Radio
{
    /// <summary>What the speech service made of one A press: the intent to answer, what it heard, or a failure.</summary>
    public readonly struct VoiceResult
    {
        public readonly Intent Intent;
        public readonly string Transcript;

        /// <summary>No answer from the service (network, token, no microphone): the radio falls back to I02.</summary>
        public readonly bool Failed;

        public VoiceResult(Intent intent, string transcript, bool failed)
        {
            Intent = intent;
            Transcript = transcript ?? "";
            Failed = failed;
        }

        public static VoiceResult Failure => new VoiceResult(Intent.None, "", true);
    }
}

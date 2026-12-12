namespace MyVrGame.Radio
{
    /// <summary>Speech to text behind an interface (Voice SDK later, with the user's OK). Called when A is released.</summary>
    public interface ISpeechToText
    {
        /// <summary>Transcript of the last recording ("" = nothing heard).</summary>
        string LastTranscript();
    }
}

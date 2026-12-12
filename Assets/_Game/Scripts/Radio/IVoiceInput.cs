namespace MyVrGame.Radio
{
    /// <summary>
    /// The microphone behind the father's radio (docs/game/radio/README.md): hold A = <see cref="BeginListening"/>,
    /// release = <see cref="EndListening"/>, then one <see cref="VoiceResult"/> arrives (Wit.ai speech to text and intent).
    /// The Voice SDK bridge lives in its own module and registers through <see cref="VoiceInputAnchor"/>.
    /// </summary>
    public interface IVoiceInput
    {
        /// <summary>True when the microphone may record and the service is configured; false → the offline stub.</summary>
        bool Ready { get; }

        void BeginListening();

        /// <summary>Stop recording and send; the result follows through <see cref="TryTakeResult"/>.</summary>
        void EndListening();

        /// <summary>Drop the recording or the pending answer (focus loss, radio silenced).</summary>
        void Cancel();

        /// <summary>The result of the last recording, once; false while it is still on its way.</summary>
        bool TryTakeResult(out VoiceResult result);
    }
}

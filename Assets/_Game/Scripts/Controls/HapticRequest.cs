namespace MyVrGame.Controls
{
    /// <summary>
    /// One haptic pulse for <see cref="InputGateway"/>: amplitude 0..1 for a duration in seconds. Continuous effects
    /// (blade drag) send a short request every frame with the current amplitude; the strongest active request wins.
    /// </summary>
    public readonly struct HapticRequest
    {
        public readonly Hand Hand;
        public readonly float Amplitude;
        public readonly float DurationSeconds;

        public HapticRequest(Hand hand, float amplitude, float durationSeconds)
        {
            Hand = hand;
            Amplitude = amplitude;
            DurationSeconds = durationSeconds;
        }
    }
}

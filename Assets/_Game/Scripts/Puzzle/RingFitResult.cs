namespace MyVrGame.Puzzle
{
    /// <summary>How far a Fresnel ring is from its groove: position (m) and angle (degrees, notch + tilt).</summary>
    public readonly struct RingFitResult
    {
        public readonly float PositionError;
        public readonly float AngleError;
        public readonly bool Fits;

        public RingFitResult(float positionError, float angleError, bool fits)
        {
            PositionError = positionError;
            AngleError = angleError;
            Fits = fits;
        }
    }
}

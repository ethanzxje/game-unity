namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Where a released lens panel is taken onto its socket (02-gameplay.md §5 parameter table): a ball around the
    /// socket's centre, for a panel whose outward normal is within <see cref="MaxAngleDegrees"/> of the socket's.
    /// </summary>
    public struct RingCaptureZone
    {
        /// <summary>Largest distance of the panel's centre from its socket's centre, m.</summary>
        public float Radius;

        /// <summary>Largest angle between the panel's outward normal (+Z) and the socket's, degrees.</summary>
        public float MaxAngleDegrees;
    }
}

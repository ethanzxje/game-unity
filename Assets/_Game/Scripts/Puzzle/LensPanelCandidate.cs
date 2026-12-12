namespace MyVrGame.Puzzle
{
    /// <summary>One lens panel the game may take out: where it sits around the lens axis and how high.</summary>
    public struct LensPanelCandidate
    {
        /// <summary>Angle of the panel around the lens axis, degrees (any range; compared on the circle).</summary>
        public float AzimuthDegrees;

        /// <summary>Height of the panel's centre above the floor, m.</summary>
        public float HeightAboveFloor;
    }
}

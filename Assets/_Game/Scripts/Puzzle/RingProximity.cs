namespace MyVrGame.Puzzle
{
    /// <summary>How near a held lens piece is to its own slot (<see cref="RingStack.Proximity"/>).</summary>
    public enum RingProximity
    {
        /// <summary>Out of the preview ball (or turned beyond the allowed angle).</summary>
        Far,

        /// <summary>The ghost shows at the slot and the hand ticks.</summary>
        Preview,

        /// <summary>The piece leaves the hand, slides into the slot and locks.</summary>
        Capture,
    }
}

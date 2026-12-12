namespace MyVrGame.Puzzle
{
    /// <summary>How a held object follows the hand.</summary>
    public enum GrabMode
    {
        /// <summary>Position and rotation follow the hand (match, ring, matchbox, music box).</summary>
        Free,
        /// <summary>Rotates with the hand about a fixed pivot, position fixed (mirror on its swivel stand).</summary>
        Swivel,
        /// <summary>Turns about the world vertical through its pivot, following the hand around it (lens frame).</summary>
        Yaw,
        /// <summary>Slides along its local +Z between 0 and a travel (matchbox tray).</summary>
        Slide,
        /// <summary>Twists about its local +Z with the hand's roll (music box key).</summary>
        Twist,
    }
}

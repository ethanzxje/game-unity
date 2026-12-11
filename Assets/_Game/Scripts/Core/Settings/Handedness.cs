namespace MyVrGame.Core.Settings
{
    /// <summary>The player's dominant hand (which hand points, which hand holds the menu).</summary>
    public enum Handedness
    {
        Right,
        Left,
        /// <summary>Taken from the first grip (07-comfort.md Settings). Appended: keeps saved values.</summary>
        Auto,
    }
}

namespace MyVrGame.Shore
{
    /// <summary>Where the player is (02-gameplay.md 4b).</summary>
    public enum ShoreState
    {
        /// <summary>In the boat, rowing.</summary>
        Seated,
        /// <summary>Behind the fade, between boat and dock.</summary>
        Stepping,
        /// <summary>Walking ashore.</summary>
        OnFoot,
    }
}

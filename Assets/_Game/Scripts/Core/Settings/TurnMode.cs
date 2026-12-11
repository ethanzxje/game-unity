namespace MyVrGame.Core.Settings
{
    /// <summary>How the thumbstick turns the player (comfort setting).</summary>
    public enum TurnMode
    {
        Snap,
        Smooth,
        /// <summary>No stick turning (v1: the boat turns by paddling, 07-comfort.md). Appended: keeps saved values.</summary>
        None,
    }
}

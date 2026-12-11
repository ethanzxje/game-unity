namespace MyVrGame.Core.Settings
{
    /// <summary>
    /// How much the game helps with the oars (02-gameplay.md "Rowing", decision log 2026-12-12). Easy (default): the
    /// player only pushes and pulls the handles — a blade drops into the water on the push and lifts on the way back —
    /// and the boat holds its course while both oars push together. Realistic: the hands also lower and raise the
    /// blades and nothing steadies the course.
    /// </summary>
    public enum RowingStyle
    {
        Easy = 0,
        Realistic = 1,
    }
}

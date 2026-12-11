namespace MyVrGame.Core.Pause
{
    /// <summary>
    /// Plain C# pause bookkeeping: the game is paused while any reason is set and resumes only when every reason is
    /// cleared (e.g. focus regained while the menu is still open keeps the game paused).
    /// </summary>
    public sealed class PauseState
    {
        /// <summary>Active reasons.</summary>
        public PauseReason Reasons { get; private set; }

        /// <summary>True while any reason is set.</summary>
        public bool IsPaused => Reasons != PauseReason.None;

        /// <summary>Set or clear one reason; returns true when <see cref="IsPaused"/> changed.</summary>
        public bool Set(PauseReason reason, bool active)
        {
            bool was = IsPaused;
            Reasons = active ? Reasons | reason : Reasons & ~reason;
            return was != IsPaused;
        }
    }
}

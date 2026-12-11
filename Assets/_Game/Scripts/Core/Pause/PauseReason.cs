using System;

namespace MyVrGame.Core.Pause
{
    /// <summary>Why the game is paused; several can be active at once (flags).</summary>
    [Flags]
    public enum PauseReason
    {
        None = 0,
        /// <summary>System menu open, headset off the head (input focus lost).</summary>
        FocusLost = 1,
        /// <summary>Application paused by the OS (sleep, home).</summary>
        AppPaused = 2,
        /// <summary>The player opened the in-game menu.</summary>
        Menu = 4,
    }
}

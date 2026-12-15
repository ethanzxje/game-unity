using MyVrGame.Core.Flow;

namespace MyVrGame.Radio
{
    /// <summary>
    /// When the father's radio is on (plain C#, 02-gameplay.md §9): from scene 2, not in the memory (it has its own
    /// voice) nor on the title / credits, and not after the ending's fade. A new run (start screen or intro) clears the
    /// ending's fade, so the radio speaks again after credits → start (review 2026-12-14).
    /// </summary>
    public static class RadioActivity
    {
        public static bool IsActive(ChapterState state, bool fading)
        {
            return state >= ChapterState.IntoBoat && state != ChapterState.Memory && state != ChapterState.Title &&
                   state != ChapterState.StartScreen && !fading;
        }

        /// <summary>True for the states that start a new run: the ending's fade and the hint progress are cleared.</summary>
        public static bool StartsNewRun(ChapterState state)
        {
            return state == ChapterState.StartScreen || state == ChapterState.Intro;
        }
    }
}

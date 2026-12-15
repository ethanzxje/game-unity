namespace MyVrGame.Core.Flow
{
    /// <summary>
    /// What happened in the game that may move the chapter on. Each one arrives through its own event channel
    /// (BoatDocked, LightIsLit, KeepsakeOpened, MemoryFinished …); <see cref="SceneReady"/> comes from GameFlow itself.
    /// </summary>
    public enum ChapterSignal
    {
        Start,
        IntroFinished,
        TutorialFinished,
        BoatDocked,
        SceneReady,
        LightIsLit,
        LightSequenceFinished,
        KeepsakeSeen,
        KeepsakeOpened,
        MemoryFinished,
        EndingFinished,
        /// <summary>The credits after the title are over (at most 15 s).</summary>
        CreditsFinished,
        /// <summary>Start pressed on the start screen.</summary>
        StartPressed,
        /// <summary>New Journey chosen in the pause menu during the chapter: back to the start screen (review 2026-12-14).</summary>
        NewJourney,
    }
}

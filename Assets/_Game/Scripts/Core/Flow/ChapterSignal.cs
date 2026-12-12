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
    }
}

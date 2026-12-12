namespace MyVrGame.Story
{
    /// <summary>
    /// Cue tables of Chapter 1. Intro: a cut scene built in Unity from fixed third-person viewpoints joined by fades
    /// (16-scene-script.md scene 1, user decision 2026-12-12; audio times kept from 15-video-360.md). Memory: 15 s
    /// (user decision 2026-12-12). Ending: 03-content.md §5 (30 s; the order is from the doc, the exact seconds are
    /// tuning values).
    /// </summary>
    public static class ChapterTimelines
    {
        public const int FadeOut = 1;
        public const int FadeIn = 2;
        public const int RadioClick = 10;
        public const int RadioStatic = 11;
        public const int IntroLine1 = 12;
        public const int IntroLine2 = 13;
        public const int IntroLine3 = 14;
        public const int WoodCrack = 15;
        public const int JumpThud = 16;
        public const int JumpPulse = 17;
        /// <summary>Intro viewpoint cuts (only while the screen is black): the father's room, then the floor crack.</summary>
        public const int ShotRoom = 20;
        public const int ShotCrack = 21;
        /// <summary>The child figure lifts the radio off the desk (an object moves, never the camera).</summary>
        public const int RadioPickUp = 22;
        public const int MemoryNarration = 30;
        public const int ShipTurns = 40;
        public const int Horn1 = 41;
        public const int Horn2 = 42;
        public const int EndingLine = 43;
        public const int LastLine = 44;
        public const int RadioFade = 45;
        public const int Title = 46;

        public const float IntroSeconds = 48f;
        public const float MemorySeconds = 15f;

        /// <summary>Fade to black / back to clear around an intro viewpoint cut, s (shorter than the 0.5 s cue gap).</summary>
        public const float CutFadeSeconds = 0.4f;

        /// <summary>Extra time between a cut fade's end and the cut itself, s.</summary>
        public const float CutMarginSeconds = 0.25f;
        public const float EndingSeconds = 30f;

        /// <summary>
        /// Intro, 48 s: porch view of the 7 dark lights (0–10 s) → cut → the father's room seen from the side, the child
        /// lifts the radio, click, static and the father's 3 lines (10.5–37 s) → cut → the floor cracks (37.5–44 s) →
        /// black, thud and a light pulse: the jump into the boat. Every viewpoint cut sits 0.65 s after a FadeOut (0.4 s
        /// fade + 0.25 s margin) and before the next FadeIn (the screen is black, 07-comfort.md).
        /// </summary>
        public static CueTimeline Intro() => new CueTimeline(new[]
        {
            new Cue(10f, FadeOut), new Cue(10.65f, ShotRoom), new Cue(10.75f, FadeIn),
            new Cue(11.5f, RadioPickUp),
            new Cue(13f, RadioClick), new Cue(13f, RadioStatic),
            new Cue(15f, IntroLine1), new Cue(20f, IntroLine2), new Cue(31f, IntroLine3),
            new Cue(37f, FadeOut), new Cue(37.65f, ShotCrack), new Cue(37.75f, FadeIn),
            new Cue(39f, WoodCrack),
            new Cue(44f, FadeOut), new Cue(44.5f, JumpThud), new Cue(45f, JumpPulse),
        }, IntroSeconds);

        /// <summary>Memory, 15 s (16-scene-script.md scene 8, user decision 2026-12-12).</summary>
        public static CueTimeline Memory() => new CueTimeline(new[]
        {
            new Cue(0f, FadeIn), new Cue(0.5f, MemoryNarration), new Cue(14f, FadeOut),
        }, MemorySeconds);

        /// <summary>Ending, 30 s (03-content.md §5).</summary>
        public static CueTimeline Ending() => new CueTimeline(new[]
        {
            new Cue(3f, ShipTurns), new Cue(10f, Horn1), new Cue(11.5f, Horn2),
            new Cue(13f, EndingLine), new Cue(20f, LastLine), new Cue(26f, RadioFade), new Cue(27f, Title),
        }, EndingSeconds);
    }
}

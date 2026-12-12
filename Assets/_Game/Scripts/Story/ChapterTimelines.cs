namespace MyVrGame.Story
{
    /// <summary>
    /// Cue tables of Chapter 1: intro and memory from 15-video-360.md (shot and audio tables), ending from
    /// 03-content.md §5 (30 s; the order is from the doc, the exact seconds are tuning values).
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
        public const int MemoryNarration = 30;
        public const int ShipTurns = 40;
        public const int Horn1 = 41;
        public const int Horn2 = 42;
        public const int EndingLine = 43;
        public const int LastLine = 44;
        public const int RadioFade = 45;
        public const int Title = 46;

        public const float IntroSeconds = 48f;
        public const float MemorySeconds = 25f;
        public const float EndingSeconds = 30f;

        /// <summary>Intro, 48 s (15-video-360.md Video 1).</summary>
        public static CueTimeline Intro() => new CueTimeline(new[]
        {
            new Cue(10f, FadeOut), new Cue(10.5f, FadeIn),
            new Cue(13f, RadioClick), new Cue(13f, RadioStatic),
            new Cue(15f, IntroLine1), new Cue(20f, IntroLine2), new Cue(31f, IntroLine3),
            new Cue(40f, WoodCrack),
            new Cue(44f, FadeOut), new Cue(44.5f, JumpThud), new Cue(45f, JumpPulse),
        }, IntroSeconds);

        /// <summary>Memory, 25 s (15-video-360.md Video 2).</summary>
        public static CueTimeline Memory() => new CueTimeline(new[]
        {
            new Cue(0f, FadeIn), new Cue(1f, MemoryNarration), new Cue(24f, FadeOut),
        }, MemorySeconds);

        /// <summary>Ending, 30 s (03-content.md §5).</summary>
        public static CueTimeline Ending() => new CueTimeline(new[]
        {
            new Cue(3f, ShipTurns), new Cue(10f, Horn1), new Cue(11.5f, Horn2),
            new Cue(13f, EndingLine), new Cue(20f, LastLine), new Cue(26f, RadioFade), new Cue(27f, Title),
        }, EndingSeconds);
    }
}

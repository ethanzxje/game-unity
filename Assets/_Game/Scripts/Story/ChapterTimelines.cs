namespace MyVrGame.Story
{
    /// <summary>
    /// Cue tables of Chapter 1. Intro: a cut scene built in Unity from fixed viewpoints joined by fades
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
        public const int MemoryNarration = 30;
        public const int ShipTurns = 40;
        public const int Horn1 = 41;
        public const int Horn2 = 42;
        public const int EndingLine = 43;
        public const int LastLine = 44;
        public const int RadioFade = 45;
        public const int Title = 46;

        public const float IntroSeconds = 35f;

        /// <summary>Time of the intro's last fade to black (the jump into the boat), s.</summary>
        public const float IntroJumpFadeAt = 32.5f;
        public const float MemorySeconds = 15f;

        /// <summary>Fade to black / back to clear around an intro viewpoint cut, s (shorter than the 0.5 s cue gap).</summary>
        public const float CutFadeSeconds = 0.4f;

        /// <summary>Extra time between a cut fade's end and the cut itself, s.</summary>
        public const float CutMarginSeconds = 0.25f;
        public const float EndingSeconds = 30f;

        /// <summary>
        /// Intro, 35 s (shortened from 48 s, user decision 2026-12-12; no character figure): porch view of the 3 dark
        /// lights (0–4 s) → cut → the father's room, the radio on the desk clicks, static and the father's 3 lines back
        /// to back (4.75–29 s; placeholder lines 4 / 10 / 6 s) → cut → the floor cracks (29.75–32.5 s) → black, thud and
        /// a light pulse: the jump into the boat. Every viewpoint cut sits 0.65 s after a FadeOut (0.4 s fade + 0.25 s
        /// margin) and before the next FadeIn (the screen is black, 07-comfort.md).
        /// </summary>
        public static CueTimeline Intro() => new CueTimeline(new[]
        {
            new Cue(4f, FadeOut), new Cue(4.65f, ShotRoom), new Cue(4.75f, FadeIn),
            new Cue(6f, RadioClick), new Cue(6f, RadioStatic),
            new Cue(7.5f, IntroLine1), new Cue(12f, IntroLine2), new Cue(22.5f, IntroLine3),
            new Cue(29f, FadeOut), new Cue(29.65f, ShotCrack), new Cue(29.75f, FadeIn),
            new Cue(30.5f, WoodCrack),
            new Cue(IntroJumpFadeAt, FadeOut), new Cue(33f, JumpThud), new Cue(33.5f, JumpPulse),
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

using System;

namespace MyVrGame.Story
{
    /// <summary>Chapter cues on game time, paused with the chapter.</summary>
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

        public const float ClickAt = 4f;
        public const float StaticAt = 4.65f;
        public const float VoiceAt = 5.5f;
        public const float IntroSeconds = 20f;
        public const float MemorySeconds = 15f;

        /// <summary>Fade to black / back to clear around an intro viewpoint cut, s (shorter than the 0.5 s cue gap).</summary>
        public const float CutFadeSeconds = 0.4f;

        /// <summary>Extra time between a cut fade's end and the cut itself, s.</summary>
        public const float CutMarginSeconds = 0.25f;
        // Strong final phrase in the existing recording (100 ms RMS peak at 19.9–20.0 s).
        public const float TitleAt = 19.95f;
        public const float EndingSeconds = 26f;

        /// <summary>Three button presses. GameFlow owns the single fade on IntroFinished.</summary>
        public static CueTimeline Intro() => new CueTimeline(new[]
        {
            new Cue(ClickAt, RadioClick), new Cue(StaticAt, RadioStatic),
            new Cue(VoiceAt, IntroLine1), new Cue(7.75f, IntroLine2), new Cue(16f, IntroLine3),
        }, IntroSeconds);

        /// <summary>The father's narration starts this long after the memory opens (after its fade in), s.</summary>
        public const float MemoryNarrationAt = 0.5f;

        /// <summary>Quiet time between the end of the narration and the memory's fade out, s.</summary>
        public const float MemoryTailSeconds = 0.5f;

        /// <summary>The final dimming and tune fade before the memory ends, s.</summary>
        public const float MemoryFadeOutSeconds = 1f;

        /// <summary>
        /// Length of the memory for a narration of <paramref name="narrationSeconds"/>: at least the 15 s of the script,
        /// longer when the recorded narration needs it, so the father is never cut off (decision log 2026-12-14: the
        /// memory length comes from the clip).
        /// </summary>
        public static float MemoryLength(float narrationSeconds)
        {
            float needed = MemoryNarrationAt + Math.Max(0f, narrationSeconds) + MemoryTailSeconds + MemoryFadeOutSeconds;
            return Math.Max(MemorySeconds, needed);
        }

        /// <summary>
        /// Memory (16-scene-script.md scene 8): fade in, the narration at 0.5 s, the fade out 1 s before the end. Its
        /// length is <see cref="MemoryLength"/> of the narration clip (15 s with no clip).
        /// </summary>
        public static CueTimeline Memory(float narrationSeconds = 0f)
        {
            float length = MemoryLength(narrationSeconds);
            return new CueTimeline(new[]
            {
                new Cue(0f, FadeIn), new Cue(MemoryNarrationAt, MemoryNarration), new Cue(length - MemoryFadeOutSeconds, FadeOut),
            }, length);
        }

        /// <summary>
        /// Credits after the title (goal 2026-12-13: at most 15 s), then the chapter fades back to the start screen.
        /// </summary>
        public const float CreditsSeconds = 12f;

        /// <summary>Credits pages: the team, then the sound credits (CC-BY authors, 11-open-questions.md).</summary>
        public const int CreditsTeam = 50;
        public const int CreditsSound = 51;

        /// <summary>Credits, <see cref="CreditsSeconds"/>: team page, then the sound credits page halfway.</summary>
        public static CueTimeline Credits() => new CueTimeline(new[]
        {
            new Cue(0f, CreditsTeam), new Cue(CreditsSeconds * 0.5f, CreditsSound),
        }, CreditsSeconds);

        /// <summary>Cues relative to beam contact. The ship waits for the player before this clock starts.</summary>
        public static CueTimeline Ending() => new CueTimeline(new[]
        {
            new Cue(0f, ShipTurns), new Cue(0f, Horn1), new Cue(1.5f, Horn2),
            new Cue(5.6f, EndingLine), new Cue(14.5f, LastLine), new Cue(18.5f, RadioFade), new Cue(TitleAt, Title),
        }, EndingSeconds);
    }
}

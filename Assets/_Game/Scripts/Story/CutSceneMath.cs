namespace MyVrGame.Story
{
    /// <summary>
    /// Plain math of the intro cut scene (16-scene-script.md scene 1): object easing and the comfort check that every
    /// viewpoint cut happens while the screen is black (07-comfort.md: the camera never moves in view).
    /// </summary>
    public static class CutSceneMath
    {
        /// <summary>Smooth 0→1 ease of <paramref name="t"/> over <paramref name="seconds"/> (clamped; 1 when seconds ≤ 0).</summary>
        public static float Ease(float t, float seconds)
        {
            if (seconds <= 0f)
            {
                return 1f;
            }
            float x = t / seconds;
            x = x < 0f ? 0f : x > 1f ? 1f : x;
            return x * x * (3f - 2f * x);
        }

        /// <summary>True when <paramref name="id"/> is a viewpoint cut of the intro.</summary>
        public static bool IsCut(int id) => id == ChapterTimelines.ShotRoom || id == ChapterTimelines.ShotCrack;

        /// <summary>
        /// True when every cut cue comes at least <paramref name="fadeSeconds"/> after a FadeOut, with no FadeIn in
        /// between, and is followed by a FadeIn before the timeline ends.
        /// </summary>
        public static bool CutsHappenInBlack(CueTimeline timeline, float fadeSeconds)
        {
            float lastFadeOut = -1f;
            bool black = false;
            bool waitingFadeIn = false;
            for (int i = 0; i < timeline.Count; i++)
            {
                Cue c = timeline.CueAt(i);
                if (c.Id == ChapterTimelines.FadeOut)
                {
                    black = true;
                    lastFadeOut = c.Time;
                }
                else if (c.Id == ChapterTimelines.FadeIn)
                {
                    black = false;
                    waitingFadeIn = false;
                }
                else if (IsCut(c.Id))
                {
                    if (!black || c.Time - lastFadeOut + 1e-4f < fadeSeconds) // float times: 10.65f - 10f < 0.65f
                    {
                        return false;
                    }
                    waitingFadeIn = true;
                }
            }
            return !waitingFadeIn;
        }
    }
}

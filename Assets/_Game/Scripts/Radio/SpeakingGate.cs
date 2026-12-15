namespace MyVrGame.Radio
{
    /// <summary>
    /// "The father is speaking" for the mix (05-audio.md Mix: music and ambience duck under the voice): on at once when a
    /// line starts (its static included), off only after <c>hold</c> seconds of silence, so two lines back to back do
    /// not pump the music up and down between them. Plain C#, time injected.
    /// </summary>
    public sealed class SpeakingGate
    {
        private readonly float hold;
        private float quiet;

        public SpeakingGate(float holdSeconds)
        {
            hold = holdSeconds > 0f ? holdSeconds : 0f;
        }

        public bool Speaking { get; private set; }

        /// <summary>+1 = started speaking, −1 = stopped, 0 = no change.</summary>
        public int Update(bool speakingNow, float deltaTime)
        {
            if (speakingNow)
            {
                quiet = 0f;
                if (Speaking)
                {
                    return 0;
                }
                Speaking = true;
                return 1;
            }
            if (!Speaking)
            {
                return 0;
            }
            quiet += deltaTime > 0f ? deltaTime : 0f;
            if (quiet < hold)
            {
                return 0;
            }
            Speaking = false;
            return -1;
        }

        /// <summary>Radio silenced or faded: stop now (−1 if it was speaking).</summary>
        public int ForceOff()
        {
            quiet = 0f;
            if (!Speaking)
            {
                return 0;
            }
            Speaking = false;
            return -1;
        }
    }
}

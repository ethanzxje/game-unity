namespace MyVrGame.UI
{
    /// <summary>
    /// When a subtitle is on screen (plain C#): shown for the voice's length plus a short linger so the end can be read,
    /// at least <see cref="MinSeconds"/>; a new line replaces the old one; off when subtitles are switched off.
    /// </summary>
    public sealed class SubtitleTimer
    {
        public const float LingerSeconds = 0.6f;
        public const float MinSeconds = 1.5f;

        private float left;

        public bool Visible => left > 0f;

        /// <summary>Show a line whose voice lasts <paramref name="voiceSeconds"/>. False (nothing shown) when disabled or empty.</summary>
        public bool Show(string text, float voiceSeconds, bool enabled)
        {
            if (!enabled || string.IsNullOrEmpty(text))
            {
                return false;
            }
            float v = voiceSeconds > 0f ? voiceSeconds : 0f;
            left = v + LingerSeconds < MinSeconds ? MinSeconds : v + LingerSeconds;
            return true;
        }

        /// <summary>Advance; returns true on the frame the subtitle goes away.</summary>
        public bool Tick(float deltaTime)
        {
            if (left <= 0f)
            {
                return false;
            }
            left -= deltaTime;
            return left <= 0f;
        }

        public void Hide()
        {
            left = 0f;
        }
    }
}

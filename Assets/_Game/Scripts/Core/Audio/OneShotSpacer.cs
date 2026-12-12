namespace MyVrGame.Core.Audio
{
    /// <summary>
    /// Keeps a repeated one-shot sound from piling up (user 2026-12-12: "fewer sounds, spaced apart, nothing piercing"):
    /// a request is played only if at least <see cref="MinInterval"/> seconds passed since the last one that played,
    /// and each played request picks the next of <c>variants</c> clips in turn, so the same sample never repeats back to
    /// back. Plain C#, no allocations; the caller passes the time.
    /// </summary>
    public sealed class OneShotSpacer
    {
        private readonly int variants;
        private float lastPlayed = float.NegativeInfinity;
        private int next;

        public OneShotSpacer(float minInterval, int variants)
        {
            MinInterval = minInterval < 0f ? 0f : minInterval;
            this.variants = variants < 1 ? 1 : variants;
        }

        public float MinInterval { get; }

        /// <summary>Returns the variant index to play now, or -1 if the request falls inside the gap and is dropped.</summary>
        public int Request(float now)
        {
            if (now - lastPlayed < MinInterval)
            {
                return -1;
            }
            lastPlayed = now;
            int v = next;
            next = (next + 1) % variants;
            return v;
        }
    }
}

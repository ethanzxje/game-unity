namespace MyVrGame.Controls
{
    /// <summary>
    /// Plain C# haptic mixer: keeps one active pulse per hand (amplitude + end time). A new request replaces the
    /// active one when it is stronger or the active one has ended; a weaker overlapping request extends nothing.
    /// Time is passed in (unscaled seconds), so tests need no clock.
    /// </summary>
    public sealed class HapticScheduler
    {
        private readonly float[] amplitude = new float[2];
        private readonly float[] endTime = new float[2];

        /// <summary>Add a pulse for <paramref name="hand"/> starting at <paramref name="now"/>.</summary>
        public void Request(Hand hand, float amp, float duration, float now)
        {
            int i = (int)hand;
            amp = amp < 0f ? 0f : (amp > 1f ? 1f : amp);
            if (duration <= 0f || amp <= 0f)
            {
                return;
            }
            bool activeEnded = now >= endTime[i];
            if (activeEnded || amp >= amplitude[i])
            {
                amplitude[i] = amp;
                endTime[i] = now + duration;
            }
        }

        /// <summary>Amplitude to output for <paramref name="hand"/> at <paramref name="now"/> (0 when nothing is active).</summary>
        public float AmplitudeAt(Hand hand, float now)
        {
            int i = (int)hand;
            return now < endTime[i] ? amplitude[i] : 0f;
        }

        /// <summary>Stop every pulse at once (pause, focus loss).</summary>
        public void Clear()
        {
            amplitude[0] = amplitude[1] = 0f;
            endTime[0] = endTime[1] = 0f;
        }
    }
}

using System;

namespace MyVrGame.Story
{
    /// <summary>
    /// Fires cues in time order as time advances (360° video audio, the ending). Cues passed by a seek fire once;
    /// none fires twice. 0 allocations per advance.
    /// </summary>
    public sealed class CueTimeline
    {
        private readonly Cue[] cues;
        private int next;
        private float time;

        public event Action<Cue> Fired;

        /// <param name="cues">Sorted by time (sorted here as well).</param>
        public CueTimeline(Cue[] cues, float length)
        {
            this.cues = (Cue[])cues.Clone();
            // Insertion sort: stable, so cues at the same time fire in the order they are listed.
            for (int i = 1; i < this.cues.Length; i++)
            {
                Cue c = this.cues[i];
                int j = i - 1;
                while (j >= 0 && this.cues[j].Time > c.Time)
                {
                    this.cues[j + 1] = this.cues[j];
                    j--;
                }
                this.cues[j + 1] = c;
            }
            Length = length;
        }

        public float Length { get; }

        /// <summary>Number of cues.</summary>
        public int Count => cues.Length;

        /// <summary>Cue <paramref name="index"/> in time order.</summary>
        public Cue CueAt(int index) => cues[index];
        public float Time => time;
        public bool Finished => time >= Length;

        /// <summary>Time of the first cue with <paramref name="id"/>, or −1.</summary>
        public float TimeOf(int id)
        {
            for (int i = 0; i < cues.Length; i++)
            {
                if (cues[i].Id == id)
                {
                    return cues[i].Time;
                }
            }
            return -1f;
        }

        public void Advance(float deltaTime)
        {
            SeekTo(time + deltaTime);
        }

        /// <summary>Jump to <paramref name="t"/> (re-align to the video time); later cues stay pending.</summary>
        public void SeekTo(float t)
        {
            if (t > time)
            {
                time = t;
            }
            while (next < cues.Length && cues[next].Time <= time)
            {
                Fired?.Invoke(cues[next]);
                next++;
            }
        }

        /// <summary>15-video-360.md: re-align when audio and video drift apart by more than the tolerance.</summary>
        public static bool NeedsResync(float audioTime, float videoTime, float tolerance)
        {
            float d = audioTime - videoTime;
            return d > tolerance || d < -tolerance;
        }
    }
}

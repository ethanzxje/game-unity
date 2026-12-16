using UnityEngine;

namespace MyVrGame.Environment
{
    // Separate streams keep a dolphin leap, a camera look or a dropped frame from choosing the next bird.
    public struct WildlifeRandom
    {
        private uint state;
        public WildlifeRandom(int seed) => state = unchecked((uint)seed) ^ 0xA92175C3u;
        public uint Next()
        {
            if (state == 0) state = 0x6E624EB7u;
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return state;
        }
        public float Range(float lo, float hi) => Mathf.Lerp(lo, hi, (Next() >> 8) * (1f / 16777216f));
        public int Index(int count) => (int)(Next() % (uint)count);
    }

    public readonly struct WildlifeEvent
    {
        public readonly int Kind;
        public readonly int Count;
        public readonly float Seconds;
        public readonly float QuietAfter;

        public WildlifeEvent(int kind, int count, float seconds, float quietAfter)
        {
            Kind = kind;
            Count = count;
            Seconds = seconds;
            QuietAfter = quietAfter;
        }
    }

    public struct WildlifeRhythm
    {
        public const int GullPass=0, GullSoar=1, Tern=2, Cormorant=3, Landing=4;
        private WildlifeRandom random;
        private int previous;
        public WildlifeRhythm(int seed)
        {
            random = new WildlifeRandom(seed ^ 0x5C17D305);
            previous = -1;
        }
        public float FirstDelay() => random.Range(4.4f, 8.9f);

        public WildlifeEvent Next()
        {
            // Weighted independent choices, excluding the immediately preceding behavior—not a round-robin.
            int Weight(int k) => k == Landing ? 6 : k == Tern ? 5 : 4;
            const int size = 5;
            int total = 0;
            for (int i = 0; i < size; i++) if (i != previous) total += Weight(i);
            int ticket = random.Index(total), kind = 0;
            for (; kind < size; kind++)
            {
                if (kind == previous) continue;
                ticket -= Weight(kind);
                if (ticket < 0) break;
            }
            previous = kind;
            int count = kind == Landing ? 1 : kind == Cormorant ? 1 + random.Index(2) :
                kind == GullSoar ? 2 + random.Index(4) : 2 + random.Index(3);
            float seconds = random.Range(8f, 15f);
            float quiet = random.Range(7.0f, 14.5f);
            if (random.Index(5) == 0) quiet += random.Range(9.0f, 21f);
            return new WildlifeEvent(kind, count, seconds, quiet);
        }
    }
}

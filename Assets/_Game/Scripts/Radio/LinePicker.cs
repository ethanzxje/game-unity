namespace MyVrGame.Radio
{
    /// <summary>Rotates the variants of each line so the line just played never plays twice in a row (§9 rule 5).</summary>
    public sealed class LinePicker
    {
        private readonly int[] last;

        public LinePicker(int entries)
        {
            last = new int[entries < 1 ? 1 : entries];
            for (int i = 0; i < last.Length; i++)
            {
                last[i] = -1;
            }
        }

        /// <summary>Variant index (0..count−1) to play for <paramref name="entry"/>.</summary>
        public int Next(int entry, int count)
        {
            if (count <= 1 || entry < 0 || entry >= last.Length)
            {
                return 0;
            }
            int v = (last[entry] + 1) % count;
            last[entry] = v;
            return v;
        }
    }
}

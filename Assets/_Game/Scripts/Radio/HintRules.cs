namespace MyVrGame.Radio
{
    /// <summary>02-gameplay.md §10 numbers.</summary>
    public struct HintRules
    {
        /// <summary>No progress this long → first check-in, s (20 s).</summary>
        public float FirstCheckInSeconds;
        /// <summary>Second check-in after the first, s (40 s).</summary>
        public float SecondCheckInSeconds;
        /// <summary>Highest hint level (3).</summary>
        public int MaxLevel;

        public static HintRules Default => new HintRules
        {
            FirstCheckInSeconds = 20f,
            SecondCheckInSeconds = 40f,
            MaxLevel = 3,
        };
    }
}

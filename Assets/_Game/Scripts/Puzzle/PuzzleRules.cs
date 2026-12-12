namespace MyVrGame.Puzzle
{
    /// <summary>Plain values the puzzle logic needs (copied from <see cref="PuzzleTuning"/>; tests build their own).</summary>
    public struct PuzzleRules
    {
        /// <summary>Mirror spot dwell on the wick, s (02-gameplay.md §5: 2 s).</summary>
        public float MirrorDwellSeconds;
        /// <summary>Strikes before the father mentions the sun (§5: 2).</summary>
        public int StrikesBeforeSunLine;
        /// <summary>Lens direction threshold, degrees (§5: 10°).</summary>
        public float LensAngleDegrees;
        /// <summary>Fresnel rings to seat (3; cut plan: 1).</summary>
        public int RingCount;
        /// <summary>Step 7 is played (cut plan: false = the lamp faces the sea by itself).</summary>
        public bool LensTurnRequired;

        public static PuzzleRules Default => new PuzzleRules
        {
            MirrorDwellSeconds = 2f,
            StrikesBeforeSunLine = 2,
            LensAngleDegrees = 10f,
            RingCount = 3,
            LensTurnRequired = true,
        };
    }
}

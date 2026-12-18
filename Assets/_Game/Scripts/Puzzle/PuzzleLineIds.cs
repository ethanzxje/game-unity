namespace MyVrGame.Puzzle
{
    /// <summary>Line ids of the father's radio for the lamp room (Data/Radio/father_lines.csv) and hint contexts.</summary>
    public static class PuzzleLineIds
    {
        private static readonly string[] Lines =
        {
            "puzzle.wickout", "puzzle.damp", "puzzle.wickpraise", "puzzle.ringpraise", "puzzle.facesea",
            "puzzle.lensnofire", "puzzle.firenolens", "lamp.arrive", "puzzle.ringorder",
        };

        private static readonly string[] Steps =
        {
            "puzzle.0", "puzzle.1", "puzzle.2", "puzzle.3", "puzzle.4", "puzzle.5", "puzzle.6", "puzzle.7", "puzzle.lit",
        };

        public const string LeftSomething = "keepsake.leftsomething";
        public const string Remember = "keepsake.remember";
        public const string WindItUp = "keepsake.windit";
        public const string FindContext = "keepsake.find";
        public const string WindContext = "keepsake.wind";

        /// <summary>Line id of a scripted puzzle line (no allocation).</summary>
        public static string Line(PuzzleLine line) => Lines[(int)line];

        /// <summary>Hint context of a puzzle step 0–8 (no allocation).</summary>
        public static string Step(int step) => Steps[step < 0 ? 0 : step >= Steps.Length ? Steps.Length - 1 : step];
    }
}

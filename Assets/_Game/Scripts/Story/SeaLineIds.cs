namespace MyVrGame.Story
{
    /// <summary>Line ids (Data/Radio/father_lines.tsv) of the sea beats and hint contexts of the tutorial steps.</summary>
    public static class SeaLineIds
    {
        private static readonly string[] Beats =
        {
            "row.takeoars", "row.straight", "row.turn", "row.praise", "row.turnaround", "sea.bell", "sea.followbell",
            "sea.reef", "sea.halfway", "sea.almost", "sea.firstlight", "row.stuck", "row.circle",
        };

        // Step 1 has no hints (both oars are already held, no grip button: decision 2026-12-12), so NotStarted and Grip
        // share the straight-rowing hints.
        private static readonly string[] Steps =
        {
            "row.straight", "row.straight", "row.straight", "row.turn", "sea.crossing", "sea.crossing",
        };

        public const string TurnAroundContext = "row.turnaround";
        public const string CrossingContext = "sea.crossing";

        public static string Beat(SeaBeat beat) => Beats[(int)beat];

        public static string Step(TutorialStep step) => Steps[(int)step];
    }
}

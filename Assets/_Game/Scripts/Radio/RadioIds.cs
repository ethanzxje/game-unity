namespace MyVrGame.Radio
{
    /// <summary>Ids of the non-hint lines in father_lines.csv (no allocation at lookup).</summary>
    public static class RadioIds
    {
        public const string CheckIn = "checkin";
        public const string Later = "later";
        public const string Unclear = "intent.I17";
        public const string Dizzy = "intent.I22";
        public const string RepeatLeadIn = "repeat.leadin";
        public const string Encourage = "encourage";
        /// <summary>Hint context of "find the keepsake" (= PuzzleLineIds.FindContext; Radio cannot reference Puzzle): its hints start at level 3.</summary>
        public const string KeepsakeFindContext = "keepsake.find";

        private static readonly string[] Intents =
        {
            "intent.none", "intent.I01", "intent.I02", "intent.I03", "intent.I04", "intent.I05", "intent.I06",
            "intent.I07", "intent.I08", "intent.I09", "intent.I10", "intent.I11", "intent.I12", "intent.I13",
            "intent.I14", "intent.I15", "intent.I16", "intent.I17", "intent.I18", "intent.I19", "intent.I20",
            "intent.I21", "intent.I22",
        };

        public static string Intent(Intent intent) => Intents[(int)intent];
    }
}

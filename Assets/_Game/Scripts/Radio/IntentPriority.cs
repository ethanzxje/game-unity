namespace MyVrGame.Radio
{
    /// <summary>02-gameplay.md §9 rule 3: I22 → I04/I02 → others → I17 (→ nothing).</summary>
    public static class IntentPriority
    {
        public static int Rank(Intent intent)
        {
            switch (intent)
            {
                case Intent.I22DizzyTired: return 0;
                case Intent.I04PuzzleHelp:
                case Intent.I02WhatNext: return 1;
                case Intent.I17Unclear: return 3;
                case Intent.None: return 4;
                default: return 2;
            }
        }

        /// <summary>The intent that wins when a line matches both.</summary>
        public static Intent Pick(Intent a, Intent b)
        {
            return Rank(b) < Rank(a) ? b : a;
        }
    }
}

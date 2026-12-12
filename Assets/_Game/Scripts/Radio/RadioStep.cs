namespace MyVrGame.Radio
{
    /// <summary>
    /// Where the player is in the demo, as far as the radio cares (team sheet O6 steps, O7 scenes). The game raises
    /// the current step on an event channel; the radio picks hints and fallbacks by it.
    /// </summary>
    public enum RadioStep
    {
        None = 0,          // intro, cut scenes: the radio does not hint
        RowStraight,       // O6 rowing 2: go straight
        RowTurn,           // O6 rowing 3: turn
        RowTurnAround,     // O6 rowing 5: facing away from the lighthouse
        RowToLighthouse,   // O7 scene 3: crossing, follow the bell
        FindMatches,       // O6 step 0: notice the matchbox
        OpenBox,           // O6 step 1: open the tray, take a match
        StrikeMatch,       // O6 step 2: matches are damp (decoy)
        Mirror,            // O6 step 3: mirror the sunlight onto the wick
        Fresnel1,          // O6 step 4
        Fresnel2,          // O6 step 5
        Fresnel3,          // O6 step 6
        RotateLens,        // O6 step 7: turn the lens to the sea
        FindMusicBox,      // O7 6→7: look under the window
        WindMusicBox,      // O7 scene 7: wind the key
        Memory,            // O7 scene 8: 360° memory
        Ending,            // O7 scene 9
    }

    /// <summary>Line pools and rules that depend on the step (team sheet O5/O6).</summary>
    public static class RadioSteps
    {
        /// <summary>True when the step has a hint ladder (pools HINT.&lt;step&gt;.L1..L3) and idle check-ins.</summary>
        public static bool HasHints(RadioStep step)
        {
            switch (step)
            {
                case RadioStep.RowStraight:
                case RadioStep.RowTurn:
                case RadioStep.RowTurnAround:
                case RadioStep.FindMatches:
                case RadioStep.OpenBox:
                case RadioStep.StrikeMatch:
                case RadioStep.Mirror:
                case RadioStep.Fresnel1:
                case RadioStep.Fresnel2:
                case RadioStep.Fresnel3:
                case RadioStep.RotateLens:
                case RadioStep.FindMusicBox:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Hint level of the first ask in the step: 1, except the music box where the sheet says to give level 3
        /// straight away (O6 music box block, decided 12/12).
        /// </summary>
        public static int FirstHintLevel(RadioStep step) => step == RadioStep.FindMusicBox ? 3 : 1;

        /// <summary>True for the rowing tutorial steps (I03 answers with the hint ladder there).</summary>
        public static bool IsRowingTutorial(RadioStep step) =>
            step == RadioStep.RowStraight || step == RadioStep.RowTurn || step == RadioStep.RowTurnAround;

        /// <summary>Pool of hint level <paramref name="level"/> (1–3) of the step.</summary>
        public static string HintPool(RadioStep step, int level)
        {
            switch (level)
            {
                case 1: return HintPools1[(int)step];
                case 2: return HintPools2[(int)step];
                default: return HintPools3[(int)step];
            }
        }

        /// <summary>
        /// I02 pool ("what now") for the step; also the fallback when no answer comes back (O5 network loss row).
        /// Null where the father has nothing to point at (intro, memory, ending).
        /// </summary>
        public static string WhatNextPool(RadioStep step)
        {
            switch (step)
            {
                case RadioStep.RowStraight:
                case RadioStep.RowTurn:
                case RadioStep.RowTurnAround:
                case RadioStep.RowToLighthouse:
                    return "I02.Rowing";
                case RadioStep.FindMatches:
                case RadioStep.OpenBox:
                    return "I02.Matches";
                case RadioStep.StrikeMatch:
                case RadioStep.Mirror:
                    return "I02.Sunlight";
                case RadioStep.Fresnel1:
                case RadioStep.Fresnel2:
                case RadioStep.Fresnel3:
                    return "I02.Rings";
                case RadioStep.RotateLens:
                    return "I02.Lens";
                case RadioStep.FindMusicBox:
                    return "I02.MusicBox";
                case RadioStep.WindMusicBox:
                    return "I02.WindKey";
                default:
                    return null;
            }
        }

        private const int StepCount = (int)RadioStep.Ending + 1;
        private static readonly string[] HintPools1 = BuildPools(1);
        private static readonly string[] HintPools2 = BuildPools(2);
        private static readonly string[] HintPools3 = BuildPools(3);

        private static string[] BuildPools(int level)
        {
            var pools = new string[StepCount];
            for (int i = 0; i < StepCount; i++)
            {
                pools[i] = "HINT." + (RadioStep)i + ".L" + level;
            }
            return pools;
        }
    }
}

namespace MyVrGame.Radio
{
    /// <summary>What the lamp room puzzle has reached (team sheet O6), as the puzzle reports it.</summary>
    public struct LampPuzzleProgress
    {
        public bool BoxOpened;
        public bool MatchInHand;
        public int Strikes;
        public bool WickLit;
        public int RingsLocked;
        public bool LensAligned;
    }

    /// <summary>
    /// The radio step for the lamp room puzzle (team sheet O6). The flame (steps 1–3) and the rings (steps 4–6) may be
    /// done in either order: rings already started → hint the next ring; all rings in but no flame → hint the flame
    /// with the "glass is in, but no flame" opener; flame lit and all rings in → turn the lens.
    /// </summary>
    public static class LampPuzzleSteps
    {
        /// <summary>Failed strikes after which the father moves from "damp matches" to the mirror (O7 scene 5).</summary>
        public const int StrikesBeforeMirror = 2;

        /// <summary>Rings in the lens frame (O6 steps 4–6).</summary>
        public const int RingCount = 3;

        /// <summary>The step to hint, and whether the glass is in without a flame.</summary>
        public static RadioStep StepFor(in LampPuzzleProgress p, out bool glassInButNoFlame)
        {
            glassInButNoFlame = false;
            if (p.WickLit && p.RingsLocked >= RingCount) return p.LensAligned ? RadioStep.None : RadioStep.RotateLens;
            if (p.RingsLocked > 0 && p.RingsLocked < RingCount) return RadioStep.Fresnel1 + p.RingsLocked;
            if (p.WickLit) return RadioStep.Fresnel1;

            glassInButNoFlame = p.RingsLocked >= RingCount;
            if (p.Strikes >= StrikesBeforeMirror) return RadioStep.Mirror;
            if (p.MatchInHand || p.Strikes > 0) return RadioStep.StrikeMatch;
            if (p.BoxOpened) return RadioStep.OpenBox;
            return RadioStep.FindMatches;
        }
    }
}

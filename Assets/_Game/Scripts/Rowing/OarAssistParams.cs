namespace MyVrGame.Rowing
{
    /// <summary>Values of easy rowing for <see cref="OarAssist"/> (from <see cref="OarTuning"/>).</summary>
    public struct OarAssistParams
    {
        /// <summary>Sweep rate toward the bow above which the blade drops in, rad/s.</summary>
        public float DipRate;

        /// <summary>Sweep rate under which the blade lifts out again, rad/s (below <see cref="DipRate"/>).</summary>
        public float LiftRate;

        /// <summary>Depth of the blade centre while in, m.</summary>
        public float Depth;

        /// <summary>Height of the blade tip above the water while out, m.</summary>
        public float Clearance;

        /// <summary>Smoothing time of the measured sweep rate, s.</summary>
        public float Smoothing;

        /// <summary>How unequal the two sweep rates may be (0..1 of the faster) with the course still held.</summary>
        public float StraightTolerance;

        /// <summary>Share of the course hold kept while both blades are out (gliding), 0..1.</summary>
        public float GlideShare;
    }
}

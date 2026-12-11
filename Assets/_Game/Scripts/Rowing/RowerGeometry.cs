namespace MyVrGame.Rowing
{
    /// <summary>
    /// How the scripted rower of <see cref="RowingScript"/> moves the oars besides the stroke table: timing shares of
    /// the catch and the release and how high the blades are carried back. Starting points tuned with the scenarios;
    /// the values in use are recorded in 02-gameplay.md "Tuning table".
    /// </summary>
    public struct RowerGeometry
    {
        /// <summary>Height of the oarlock pins above the water at rest, m.</summary>
        public float PinHeight;

        /// <summary>Height of the blade tip above the water while the oar is carried back, m.</summary>
        public float TipClearance;

        /// <summary>Share of the drive time in which the blade speed ramps up (and down at the end).</summary>
        public float RampShare;

        /// <summary>Share of the drive time in which the blade drops to its depth at the catch.</summary>
        public float PlungeShare;

        /// <summary>Share of the drive time the blade takes to leave the water at the release.</summary>
        public float LiftShare;

        /// <summary>The rower for oars whose pins are <paramref name="pinHeight"/> m above the water.</summary>
        public static RowerGeometry Default(float pinHeight)
        {
            return new RowerGeometry
            {
                PinHeight = pinHeight, TipClearance = 0.15f, RampShare = 0.15f, PlungeShare = 0.15f, LiftShare = 0.15f,
            };
        }
    }
}

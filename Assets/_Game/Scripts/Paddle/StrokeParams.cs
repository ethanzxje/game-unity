using MyVrGame.Boat;

namespace MyVrGame.Paddle
{
    /// <summary>
    /// One scripted stroke pattern for <see cref="StrokeScript"/>: side, rate, depth, power (08-architecture.md test
    /// seam) plus the in-water duration. Presets = the stroke table of 02-gameplay.md "Paddling".
    /// </summary>
    public struct StrokeParams
    {
        public StrokeKind Kind;

        /// <summary>Side of the first stroke.</summary>
        public BoatSide Side;

        /// <summary>Switch sides after every stroke.</summary>
        public bool Alternate;

        /// <summary>Strokes per minute (catch to catch).</summary>
        public float RatePerMinute;

        /// <summary>Depth of the blade centre under the water during the pull, m (negative = held in the air).</summary>
        public float Depth;

        /// <summary>Power: peak speed of the blade through the water, m/s.</summary>
        public float Power;

        /// <summary>Longest time from catch to exit, s (shorter when the blade runs out of reach first).</summary>
        public float Duration;

        /// <summary>
        /// True (default presets): the paddler holds the blade's speed THROUGH THE WATER on the profile, as a person
        /// pulling against the load does — the hands move faster in the boat when the boat moves. False: the profile
        /// is the blade's speed in the boat frame, whatever the boat does (open loop).
        /// </summary>
        public bool WaterReferenced;

        /// <summary>Normal: peak 1.2 m/s, 1.0 s, 0.25 m deep, 0.5 s recovery → 40 strokes/min.</summary>
        public static StrokeParams Normal(BoatSide side, bool alternate)
        {
            return new StrokeParams
            {
                Kind = StrokeKind.Normal, Side = side, Alternate = alternate, RatePerMinute = 40f, Depth = 0.25f,
                Power = 1.2f, Duration = 1.0f, WaterReferenced = true,
            };
        }

        /// <summary>Hard: peak 2.5 m/s, 0.7 s, 0.30 m deep, 0.3 s recovery → 60 strokes/min.</summary>
        public static StrokeParams Hard(BoatSide side, bool alternate)
        {
            return new StrokeParams
            {
                Kind = StrokeKind.Hard, Side = side, Alternate = alternate, RatePerMinute = 60f, Depth = 0.30f,
                Power = 2.5f, Duration = 0.7f, WaterReferenced = true,
            };
        }

        /// <summary>Sweep: peak 1.2 m/s on a wide arc, 1.2 s, 0.20 m deep, 0.5 s recovery.</summary>
        public static StrokeParams Sweep(BoatSide side)
        {
            return new StrokeParams
            {
                Kind = StrokeKind.Sweep, Side = side, Alternate = false, RatePerMinute = 60f / 1.7f, Depth = 0.20f,
                Power = 1.2f, Duration = 1.2f, WaterReferenced = true,
            };
        }
    }
}

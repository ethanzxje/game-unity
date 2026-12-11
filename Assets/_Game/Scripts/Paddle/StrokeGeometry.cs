namespace MyVrGame.Paddle
{
    /// <summary>
    /// Body geometry of the scripted paddler in the boat frame (origin = waterline, midship; +Z bow, +X starboard):
    /// where the blade enters, how far it can reach, where the hands sit on the shaft. Starting points (inference),
    /// tuned with the scenarios; the values in use are recorded in 02-gameplay.md "Tuning table".
    /// </summary>
    public struct StrokeGeometry
    {
        /// <summary>Seat position along the boat, m.</summary>
        public float SeatZ;

        /// <summary>Forward stroke: distance of the blade from the centreline, m.</summary>
        public float Lateral;

        /// <summary>Forward stroke: catch point ahead of the seat, m.</summary>
        public float CatchAhead;

        /// <summary>Forward stroke: longest blade path in the boat frame (reach), m.</summary>
        public float MaxTravel;

        /// <summary>Forward stroke: share of the blade's travel the top hand follows (1 = shaft stays upright, 0 = top hand fixed).</summary>
        public float TopHandFollow;

        /// <summary>Forward stroke: how far ahead of the blade's mid-stroke point the top hand sits, m (leans the shaft).</summary>
        public float TopHandLead;

        /// <summary>Top hand: distance from the centreline towards the stroke side, and height above the water, m.</summary>
        public float TopHandLateral;
        public float TopHandHeight;

        /// <summary>Sweep: blade radius from the pivot ahead of the seat, start and end angle from the bow, degrees.</summary>
        public float SweepRadius;
        public float SweepStartDegrees;
        public float SweepEndDegrees;
        public float SweepTopHandHeight;

        /// <summary>Height of the blade centre above the water while it is carried forward, m.</summary>
        public float AirHeight;

        /// <summary>Blade centre, lower hand and top hand along the shaft, m from the blade tip.</summary>
        public float BladeCenterY;
        public float LowerGripY;
        public float TopGripY;

        /// <summary>Share of the stroke duration spent lowering the blade in / lifting it out.</summary>
        public float PlungeShare;
        public float LiftShare;

        /// <summary>Share of the stroke duration the blade speed takes to ramp up (and down).</summary>
        public float RampShare;

        public static StrokeGeometry Default => new StrokeGeometry
        {
            SeatZ = -0.15f,
            Lateral = 0.62f,
            CatchAhead = 0.85f,
            MaxTravel = 1.6f,
            TopHandFollow = 0.62f,
            TopHandLead = 0f,
            TopHandLateral = 0.12f,
            TopHandHeight = 0.75f,
            SweepRadius = 1.25f,
            SweepStartDegrees = 40f,
            SweepEndDegrees = 140f,
            SweepTopHandHeight = 0.55f,
            AirHeight = 0.33f,
            BladeCenterY = 0.225f,
            LowerGripY = 0.825f,
            TopGripY = 1.42f,
            PlungeShare = 0.18f,
            LiftShare = 0.15f,
            RampShare = 0.25f,
        };
    }
}

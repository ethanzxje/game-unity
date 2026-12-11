namespace MyVrGame.Boat
{
    /// <summary>
    /// Parameters of the procedural canoe-like placeholder hull (02-gameplay.md: 3.0 × 0.85 m). Origin = design
    /// waterline, midship, centreline; +Z bow, +Y up, +X starboard. Values tuned so 115 kg floats at 0.10–0.14 m.
    /// </summary>
    public struct CanoeShape
    {
        /// <summary>Length overall, m.</summary>
        public float Length;

        /// <summary>Beam at the gunwale, midship, m.</summary>
        public float Beam;

        /// <summary>Keel depth below the origin (design draft), m.</summary>
        public float KeelDepth;

        /// <summary>Height of the chine above the keel, midship, m.</summary>
        public float ChineHeight;

        /// <summary>Gunwale height above the origin, midship, m.</summary>
        public float GunwaleHeight;

        /// <summary>Stations along the length (≥ 3). Triangles = (stations − 1) × 18.</summary>
        public int Stations;

        /// <summary>The placeholder boat: 3.0 × 0.85 m, 144 triangles.</summary>
        public static CanoeShape Default => new CanoeShape
        {
            Length = 3.0f,
            Beam = 0.85f,
            KeelDepth = 0.12f,
            ChineHeight = 0.105f,
            GunwaleHeight = 0.26f,
            Stations = 9,
        };
    }
}

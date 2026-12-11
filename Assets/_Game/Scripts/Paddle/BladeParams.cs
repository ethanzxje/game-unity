namespace MyVrGame.Paddle
{
    /// <summary>Coefficients of <see cref="BladeForces"/> for one blade sample point.</summary>
    public struct BladeParams
    {
        /// <summary>Water density, kg/m³.</summary>
        public float Density;

        /// <summary>Normal-force coefficient of the flat blade (drag at 90°; lift follows as C·sin α·cos α).</summary>
        public float NormalCoefficient;

        /// <summary>Tangential (skin friction, edge) coefficient for flow along the blade.</summary>
        public float TangentCoefficient;

        /// <summary>Blade area represented by this sample point, m².</summary>
        public float SampleArea;

        /// <summary>
        /// Pressure the blade can hold before it ventilates, N/m² (0 = no cap): above it the normal force stops
        /// growing with v². Keeps the hardest stroke inside the comfort acceleration (07-comfort.md: ≤ 1.5 m/s²).
        /// </summary>
        public float PressureCap;
    }
}

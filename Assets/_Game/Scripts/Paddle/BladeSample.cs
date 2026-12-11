using UnityEngine;

namespace MyVrGame.Paddle
{
    /// <summary>Result of <see cref="BladeForces.Compute"/> for one sample point.</summary>
    public struct BladeSample
    {
        /// <summary>Water force on the blade at the sample point, N (world).</summary>
        public Vector3 Force;

        /// <summary>The same force as a damper along the blade normal: force = −NormalDamping × normal speed, N·s/m.</summary>
        public float NormalDamping;

        /// <summary>The same for flow along the blade, N·s/m.</summary>
        public float TangentDamping;

        /// <summary>Speed of the point through the water along the blade normal, m/s (signed).</summary>
        public float NormalSpeed;
    }
}

using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>
    /// Comfort safety net (07-comfort.md "Limits", 02-gameplay.md rule 4): clamps the boat's horizontal speed and yaw
    /// rate to the hard limits. The limits are reached by drag tuning; this only catches what tuning missed, and
    /// counts every clamp so tests can prove it stayed idle (<see cref="ClampCount"/> = 0 on every scenario).
    /// </summary>
    public sealed class BoatLimits
    {
        private readonly float maxSpeed;
        private readonly float maxYawRate;

        /// <param name="maxSpeed">Max horizontal speed, m/s.</param>
        /// <param name="maxYawRateDegrees">Max yaw rate, °/s.</param>
        public BoatLimits(float maxSpeed, float maxYawRateDegrees)
        {
            this.maxSpeed = maxSpeed;
            maxYawRate = maxYawRateDegrees * Mathf.Deg2Rad;
        }

        /// <summary>Number of steps in which a clamp was applied.</summary>
        public int ClampCount { get; private set; }

        /// <summary>Clamp in place; true when anything was changed.</summary>
        public bool Apply(ref Vector3 velocity, ref Vector3 angularVelocity)
        {
            bool clamped = false;
            float h2 = velocity.x * velocity.x + velocity.z * velocity.z;
            if (h2 > maxSpeed * maxSpeed)
            {
                float k = maxSpeed / Mathf.Sqrt(h2);
                velocity.x *= k;
                velocity.z *= k;
                clamped = true;
            }
            if (Mathf.Abs(angularVelocity.y) > maxYawRate)
            {
                angularVelocity.y = Mathf.Sign(angularVelocity.y) * maxYawRate;
                clamped = true;
            }
            if (clamped)
            {
                ClampCount++;
            }
            return clamped;
        }
    }
}

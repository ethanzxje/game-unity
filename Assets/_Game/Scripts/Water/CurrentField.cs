using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>
    /// Straight current lane flowing along +X (RowingPool lane, 07-comfort.md "Currents"): speed
    /// <c>speed</c> inside |z − laneZ| ≤ coreHalfWidth, a linear ramp to 0 over <c>rampWidth</c> on each side, and
    /// the same linear ramp along the flow from <c>xMin</c> (entry) and to <c>xMax</c> (exit). Linear ramps keep the
    /// gradient at speed / ramp = 0.1 (m/s)/m (limit 0.15) and the speed continuous (no step). Constant in time,
    /// no allocation.
    /// </summary>
    public sealed class CurrentField : ICurrentField
    {
        private readonly float laneZ;
        private readonly float coreHalfWidth;
        private readonly float rampWidth;
        private readonly float speed;
        private readonly float xMin;
        private readonly float xMax;

        public CurrentField(float laneZ, float coreHalfWidth, float rampWidth, float speed, float xMin, float xMax)
        {
            this.laneZ = laneZ;
            this.coreHalfWidth = coreHalfWidth;
            this.rampWidth = Mathf.Max(rampWidth, 0.001f);
            this.speed = speed;
            this.xMin = xMin;
            this.xMax = xMax;
        }

        public float Speed => speed;

        public Vector2 VelocityAt(float x, float z)
        {
            float across = Mathf.Clamp01((coreHalfWidth + rampWidth - Mathf.Abs(z - laneZ)) / rampWidth);
            float along = Mathf.Clamp01(Mathf.Min(x - xMin, xMax - x) / rampWidth);
            return new Vector2(speed * across * along, 0f);
        }
    }
}

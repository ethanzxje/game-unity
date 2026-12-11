using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>
    /// Horizontal water current (world X/Z, m/s) at a point. Implementations keep the comfort limits of
    /// 07-comfort.md: speed ≤ 0.8 m/s, gradient across the flow ≤ 0.15 (m/s)/m, edge ramp 0 → full ≥ 5 m, path
    /// curvature radius ≥ 15 m. Contract: no allocation, constant in time within a physics step.
    /// </summary>
    public interface ICurrentField
    {
        /// <summary>Current velocity at world (x, z): x → world X, y → world Z, m/s.</summary>
        Vector2 VelocityAt(float x, float z);
    }
}

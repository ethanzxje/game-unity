using UnityEngine;

namespace MyVrGame.Paddle
{
    /// <summary>
    /// Water force on a flat paddle blade (kit boat-physics, reference §2; 02-gameplay.md rule 2), per sample point,
    /// from the point's velocity relative to the water (current and orbital velocity already in the water velocity):
    /// a normal force ½·ρ·C_n·A·|v|·v_n against the blade's motion through the water — which is drag C_n·sin²α plus
    /// lift C_n·sin α·cos α — and a small friction along the blade, both scaled by the submerged fraction. Plain C#.
    /// </summary>
    public static class BladeForces
    {
        /// <summary>
        /// Submerged fraction (0..1) of a blade segment whose ends are at heights <paramref name="yLow"/> ≤
        /// <paramref name="yHigh"/> under a surface at <paramref name="surfaceY"/>. A level segment switches over
        /// <paramref name="minBand"/> metres, so a flat blade does not pop in and out in one step.
        /// </summary>
        public static float SubmergedFraction(float surfaceY, float yLow, float yHigh, float minBand = 0.02f)
        {
            if (yHigh < yLow)
            {
                float t = yLow;
                yLow = yHigh;
                yHigh = t;
            }
            float band = yHigh - yLow;
            if (band < minBand)
            {
                float mid = 0.5f * (yLow + yHigh);
                yLow = mid - 0.5f * minBand;
                band = minBand;
            }
            return Mathf.Clamp01((surfaceY - yLow) / band);
        }

        /// <summary>
        /// Force on one sample point: <paramref name="normal"/> = unit blade normal (world),
        /// <paramref name="pointVelocity"/> / <paramref name="waterVelocity"/> in m/s (world),
        /// <paramref name="submerged"/> = fraction 0..1.
        /// </summary>
        public static void Compute(Vector3 normal, Vector3 pointVelocity, Vector3 waterVelocity, float submerged,
            in BladeParams p, out BladeSample result)
        {
            result = default;
            if (submerged <= 0f)
            {
                return;
            }
            Vector3 v = pointVelocity - waterVelocity;
            float speed = v.magnitude;
            float vn = Vector3.Dot(v, normal);
            result.NormalSpeed = vn;
            if (speed < 1e-6f)
            {
                return;
            }
            float area = p.SampleArea * submerged;
            float dynamic = 0.5f * p.Density * area * speed; // N·s/m per unit coefficient
            float normalDamping = dynamic * p.NormalCoefficient;
            if (p.PressureCap > 0f)
            {
                // Smooth minimum of the v² law and the cap: within 2 % of v² up to half the cap.
                float ratio = normalDamping * Mathf.Abs(vn) / (p.PressureCap * area);
                float r2 = ratio * ratio;
                normalDamping /= Mathf.Sqrt(Mathf.Sqrt(1f + r2 * r2));
            }
            float tangentDamping = dynamic * p.TangentCoefficient;
            Vector3 vt = v - normal * vn;
            result.NormalDamping = normalDamping;
            result.TangentDamping = tangentDamping;
            result.Force = normal * (-normalDamping * vn) - vt * tangentDamping;
        }
    }
}

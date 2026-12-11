using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>
    /// Soft contact math (07-comfort.md: collision deceleration ≤ 3 m/s², "no instant stop"): the bumper brakes with
    /// the constant deceleration that stops the hull just before the obstacle, and only once that is needed, so slow
    /// approaches still reach the wall and fast ones never stop in one step.
    /// </summary>
    public static class BumperMath
    {
        /// <summary>Constant deceleration (m/s²) that stops <paramref name="closingSpeed"/> within the gap minus the skin.</summary>
        public static float RequiredDeceleration(float closingSpeed, float distance, float skin)
        {
            if (closingSpeed <= 0f)
            {
                return 0f;
            }
            float room = Mathf.Max(distance - skin, 1e-3f);
            return closingSpeed * closingSpeed / (2f * room);
        }

        /// <summary>
        /// Deceleration to apply: 0 until <paramref name="required"/> reaches the engage value (80 % of it once
        /// engaged, so it does not flicker), never above <paramref name="max"/>, and never more than stops the
        /// closing speed within this step.
        /// </summary>
        public static float BrakeDeceleration(float required, float closingSpeed, float engage, float max, bool engaged, float dt)
        {
            float threshold = engaged ? engage * 0.8f : engage;
            if (required < threshold || closingSpeed <= 0f)
            {
                return 0f;
            }
            float a = Mathf.Min(required, max);
            return dt > 0f ? Mathf.Min(a, closingSpeed / dt) : a;
        }
    }
}

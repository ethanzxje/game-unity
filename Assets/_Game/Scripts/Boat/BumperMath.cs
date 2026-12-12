using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>
    /// Soft contact math (07-comfort.md: collision deceleration ≤ 3 m/s², "no instant stop"): the bumper brakes with
    /// the constant deceleration that brings the hull down to the touch speed just before the obstacle, and only once
    /// that is needed, so slow approaches still reach the wall and fast ones never stop in one step. The touch speed
    /// is what the contact solver may take away in one step (it stops the closing speed within a single step), so
    /// the last step of a stop is inside the comfort limit too.
    /// </summary>
    public static class BumperMath
    {
        /// <summary>
        /// Largest closing speed (m/s) left for the contact itself: the solver stops it in one step of
        /// <paramref name="dt"/>, which the rider feels as <paramref name="touchDeceleration"/> m/s².
        /// </summary>
        public static float TouchSpeed(float touchDeceleration, float dt)
        {
            return Mathf.Max(touchDeceleration, 0f) * Mathf.Max(dt, 0f);
        }

        /// <summary>
        /// Constant deceleration (m/s²) that slows <paramref name="closingSpeed"/> to <paramref name="touchSpeed"/>
        /// within the gap minus the skin. 0 at or under the touch speed (nothing to do); <see cref="float.MaxValue"/>
        /// when faster than that with no room left (inside the skin): brake as hard as allowed.
        /// </summary>
        public static float RequiredDeceleration(float closingSpeed, float distance, float skin, float touchSpeed)
        {
            if (closingSpeed <= 0f || closingSpeed <= touchSpeed)
            {
                return 0f;
            }
            float room = distance - skin;
            if (room <= 0f)
            {
                return float.MaxValue;
            }
            return (closingSpeed * closingSpeed - touchSpeed * touchSpeed) / (2f * room);
        }

        /// <summary>
        /// Deceleration to apply: 0 until <paramref name="required"/> reaches the engage value (80 % of it once
        /// engaged, so it does not flicker), never above <paramref name="max"/>, and never more than slows the
        /// closing speed to <paramref name="touchSpeed"/> within this step.
        /// </summary>
        public static float BrakeDeceleration(float required, float closingSpeed, float engage, float max, bool engaged,
            float dt, float touchSpeed)
        {
            float threshold = engaged ? engage * 0.8f : engage;
            if (required < threshold || closingSpeed <= 0f || closingSpeed <= touchSpeed)
            {
                return 0f;
            }
            float a = Mathf.Min(required, max);
            return dt > 0f ? Mathf.Min(a, (closingSpeed - touchSpeed) / dt) : a;
        }
    }
}

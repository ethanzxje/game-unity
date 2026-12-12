using UnityEngine;

namespace MyVrGame.Shore
{
    /// <summary>
    /// Plain C# walking math (02-gameplay.md 4b): stick → head-relative desired velocity on the ground plane, then an
    /// acceleration-capped step toward it. No turning: the stick never rotates the player.
    /// </summary>
    public static class WalkMath
    {
        /// <summary>
        /// Radial dead zone with rescale: |stick| ≤ <paramref name="deadZone"/> → 0, full travel → length 1 (clamped).
        /// A non-finite stick reads as zero.
        /// </summary>
        public static Vector2 ApplyDeadZone(Vector2 stick, float deadZone)
        {
            if (!IsFinite(stick.x) || !IsFinite(stick.y))
            {
                return Vector2.zero;
            }
            float m = stick.magnitude;
            if (m <= deadZone || m <= 0f)
            {
                return Vector2.zero;
            }
            float scaled = Mathf.Clamp01((m - deadZone) / Mathf.Max(1e-4f, 1f - deadZone));
            return stick * (scaled / m);
        }

        /// <summary>
        /// Desired horizontal velocity (m/s, world): stick up = where the head looks (yaw only, degrees, 0 = +Z),
        /// stick right = the head's right.
        /// </summary>
        public static Vector3 DesiredVelocity(Vector2 stick, float headYawDegrees, in WalkParams p)
        {
            Vector2 s = ApplyDeadZone(stick, p.DeadZone);
            if (s == Vector2.zero)
            {
                return Vector3.zero;
            }
            float rad = headYawDegrees * Mathf.Deg2Rad;
            float sin = Mathf.Sin(rad);
            float cos = Mathf.Cos(rad);
            // forward = (sin, 0, cos), right = (cos, 0, -sin)
            Vector3 dir = new Vector3(s.y * sin + s.x * cos, 0f, s.y * cos - s.x * sin);
            return dir * p.MaxSpeed;
        }

        /// <summary>Horizontal velocity after one step toward <paramref name="desired"/>, change capped at accel·dt.</summary>
        public static Vector3 StepVelocity(Vector3 current, Vector3 desired, float acceleration, float dt)
        {
            current.y = 0f;
            desired.y = 0f;
            if (dt <= 0f)
            {
                return current;
            }
            return Vector3.MoveTowards(current, desired, acceleration * dt);
        }

        private static bool IsFinite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
    }
}

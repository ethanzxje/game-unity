using UnityEngine;

namespace MyVrGame.Shore
{
    /// <summary>
    /// Plain C# walking math (02-gameplay.md 4b, 07-comfort.md): quantized speed (stopped or walking, switched with a
    /// stick threshold with hysteresis), head-relative direction on the ground plane, back/side steps slower than
    /// forward, a brief acceleration-capped step toward the target, and a slope cap on the vertical speed.
    /// No turning: the stick never rotates the player.
    /// </summary>
    public static class WalkMath
    {
        /// <summary>
        /// True while walking: starts when the stick's length passes <see cref="WalkParams.StartThreshold"/>, stops when
        /// it falls under <see cref="WalkParams.StopThreshold"/> (a thumb resting near one edge does not toggle).
        /// A non-finite stick reads as released.
        /// </summary>
        public static bool IsWalking(Vector2 stick, bool wasWalking, in WalkParams p)
        {
            if (!IsFinite(stick.x) || !IsFinite(stick.y))
            {
                return false;
            }
            float m = stick.magnitude;
            return wasWalking ? m >= p.StopThreshold : m > p.StartThreshold;
        }

        /// <summary>
        /// Stick direction (unit) to walk along: the stick's own direction once it is pushed past
        /// <see cref="WalkParams.StartThreshold"/>; nearer the centre (still walking, between the stop and start
        /// thresholds) the direction is noisy, so <paramref name="lastDirection"/> is kept. Zero when there is none.
        /// </summary>
        public static Vector2 WalkStickDirection(Vector2 stick, Vector2 lastDirection, in WalkParams p)
        {
            if (IsFinite(stick.x) && IsFinite(stick.y))
            {
                float m = stick.magnitude;
                if (m >= p.StartThreshold && m > 1e-4f)
                {
                    return stick / m;
                }
            }
            float lm = lastDirection.magnitude;
            return lm > 1e-4f && IsFinite(lm) ? lastDirection / lm : Vector2.zero;
        }

        /// <summary>
        /// Speed share for a stick direction (unit, y = forward): 1 straight ahead, <paramref name="sideBackFactor"/>
        /// for a pure side or back step, blended by the forward part in between.
        /// </summary>
        public static float DirectionSpeedFactor(Vector2 unitStick, float sideBackFactor)
        {
            float side = Mathf.Clamp01(sideBackFactor);
            return side + (1f - side) * Mathf.Clamp01(unitStick.y);
        }

        /// <summary>
        /// Desired horizontal velocity (m/s, world). Zero unless <paramref name="walking"/>; otherwise the stick's
        /// direction only (its length does not scale the speed): stick up = <paramref name="yawDegrees"/> (0 = +Z),
        /// stick right = that heading's right, at <see cref="WalkParams.MaxSpeed"/> × <see cref="DirectionSpeedFactor"/>.
        /// </summary>
        public static Vector3 DesiredVelocity(Vector2 stick, float yawDegrees, bool walking, in WalkParams p)
        {
            if (!walking || !IsFinite(stick.x) || !IsFinite(stick.y))
            {
                return Vector3.zero;
            }
            float m = stick.magnitude;
            if (m < 1e-4f)
            {
                return Vector3.zero;
            }
            Vector2 s = stick / m;
            float speed = p.MaxSpeed * DirectionSpeedFactor(s, p.SideBackFactor);
            float rad = yawDegrees * Mathf.Deg2Rad;
            float sin = Mathf.Sin(rad);
            float cos = Mathf.Cos(rad);
            // forward = (sin, 0, cos), right = (cos, 0, -sin)
            Vector3 dir = new Vector3(s.y * sin + s.x * cos, 0f, s.y * cos - s.x * sin);
            return dir * speed;
        }

        /// <summary>
        /// Largest horizontal speed (m/s) along <paramref name="horizontalDirection"/> on ground with this
        /// <paramref name="groundNormal"/> that keeps the vertical speed ≤ <paramref name="maxVerticalSpeed"/>
        /// (up or down). Flat ground, walking across a slope or an invalid normal → no cap (+∞).
        /// </summary>
        public static float SlopeSpeedCap(Vector3 groundNormal, Vector3 horizontalDirection, float maxVerticalSpeed)
        {
            if (!IsFinite(groundNormal.x) || !IsFinite(groundNormal.y) || !IsFinite(groundNormal.z) || groundNormal.y <= 0.05f)
            {
                return float.PositiveInfinity;
            }
            Vector3 n = groundNormal.normalized;
            Vector3 d = new Vector3(horizontalDirection.x, 0f, horizontalDirection.z);
            float dl = d.magnitude;
            if (dl < 1e-6f)
            {
                return float.PositiveInfinity;
            }
            // Height change per metre walked along d on the plane n·x = c: −(n_h·d)/n_y.
            float rise = Mathf.Abs(n.x * d.x + n.z * d.z) / (dl * n.y);
            if (rise < 1e-4f)
            {
                return float.PositiveInfinity;
            }
            return Mathf.Max(0f, maxVerticalSpeed) / rise;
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

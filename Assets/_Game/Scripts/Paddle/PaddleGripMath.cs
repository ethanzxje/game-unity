using UnityEngine;

namespace MyVrGame.Paddle
{
    /// <summary>What the grip does with a hand at a given separation (07-comfort.md: ghost 30 mm, release 300 mm).</summary>
    public enum GripSeparation
    {
        Hold = 0,
        Ghost = 1,
        Release = 2,
    }

    /// <summary>
    /// Plain C# math of the two-hand paddle grip (skill vr-hands): where a hand closes on the shaft, the separation
    /// policy, and the clamped PD drive that turns the paddle about its shaft to the hands' orientation.
    /// </summary>
    public static class PaddleGripMath
    {
        /// <summary>Shaft coordinate (m from the blade tip) closest to a point given in the paddle frame, kept on the grippable part.</summary>
        public static float ShaftCoordinate(Vector3 pointInPaddleFrame, float minY, float maxY)
        {
            return Mathf.Clamp(pointInPaddleFrame.y, minY, maxY);
        }

        /// <summary>Hold below the ghost threshold, show the ghost hand above it, release above the hard limit.</summary>
        public static GripSeparation Evaluate(float separation, float ghost, float release)
        {
            if (separation > release)
            {
                return GripSeparation.Release;
            }
            return separation > ghost ? GripSeparation.Ghost : GripSeparation.Hold;
        }

        /// <summary>
        /// Signed angle (rad) that turns <paramref name="from"/> onto <paramref name="to"/> about the unit
        /// <paramref name="axis"/>; both are projected on the plane normal to the axis first. 0 when either has no
        /// component in that plane.
        /// </summary>
        public static float SignedAngleAbout(Vector3 axis, Vector3 from, Vector3 to)
        {
            from -= axis * Vector3.Dot(from, axis);
            to -= axis * Vector3.Dot(to, axis);
            if (from.sqrMagnitude < 1e-10f || to.sqrMagnitude < 1e-10f)
            {
                return 0f;
            }
            return Mathf.Atan2(Vector3.Dot(axis, Vector3.Cross(from, to)), Vector3.Dot(from, to));
        }

        /// <summary>
        /// Angular acceleration (rad/s²) of a critically shaped PD drive: ω_n²·error − 2·ζ·ω_n·rate, clamped to
        /// ±<paramref name="maxAcceleration"/>. Explicit integration is stable while 2·ζ·ω_n·dt &lt; 1.
        /// </summary>
        public static float PdAcceleration(float error, float rate, float naturalFrequency, float dampingRatio, float maxAcceleration)
        {
            float a = naturalFrequency * naturalFrequency * error - 2f * dampingRatio * naturalFrequency * rate;
            return Mathf.Clamp(a, -maxAcceleration, maxAcceleration);
        }

        /// <summary>
        /// Torque (N·m) of a stiff PD hold on one axis, integrated implicitly: the gains are divided by
        /// 1 + 2·ζ·ω_n·dt + ω_n²·dt², so the hold cannot overshoot or ring at any stiffness or step, and it is clamped
        /// to ±<paramref name="maxTorque"/> (what wrists can hold).
        /// </summary>
        public static float ImplicitPdTorque(float error, float rate, float inertia, float naturalFrequency,
            float dampingRatio, float dt, float maxTorque)
        {
            float w = naturalFrequency;
            float c = 2f * dampingRatio * w;
            float a = (w * w * error - c * rate) / (1f + c * dt + w * w * dt * dt);
            return Mathf.Clamp(inertia * a, -maxTorque, maxTorque);
        }

        /// <summary>Rotation error <paramref name="current"/> → <paramref name="target"/> as axis × angle (rad, world), shortest arc.</summary>
        public static Vector3 RotationError(Quaternion current, Quaternion target)
        {
            Quaternion q = target * Quaternion.Inverse(current);
            if (q.w < 0f)
            {
                q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            }
            Vector3 v = new Vector3(q.x, q.y, q.z);
            float s = v.magnitude;
            if (s < 1e-7f)
            {
                return Vector3.zero;
            }
            float angle = 2f * Mathf.Atan2(s, q.w);
            return v * (angle / s);
        }
    }
}

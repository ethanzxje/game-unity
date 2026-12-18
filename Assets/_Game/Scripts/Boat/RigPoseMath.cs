using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>
    /// Plain C# math for the seated boat rig (07-comfort.md, "Hard rules" and "Recenter and height"):
    /// the rig follows the boat's position and yaw only, rigidly; the recenter offset puts the head on the seat's eye
    /// point facing the boat's forward; pitch/roll/heave reach the camera only through the "Boat motion" setting.
    /// </summary>
    public static class RigPoseMath
    {
        /// <summary>Share of the boat's pitch/roll passed to the view with "Subtle" (07-comfort.md).</summary>
        public const float SubtleTiltShare = 0.125f;

        /// <summary>Max camera pitch/roll from the boat with "Subtle", degrees.</summary>
        public const float SubtleTiltMaxDegrees = 1f;

        /// <summary>Max camera heave from the boat with "Subtle", meters.</summary>
        public const float SubtleHeaveMaxMeters = 0.015f;

        /// <summary>On foot: largest vertical speed of the eye, m/s (07-comfort.md "Eye height on foot").</summary>
        public const float FootEyeMaxVerticalSpeed = 0.6f;

        /// <summary>On foot: the eye never lags the walking body's height by more than this, m.</summary>
        public const float FootEyeMaxLag = 0.35f;

        /// <summary>
        /// On foot: the feet height the eye is placed over this frame — moves toward <paramref name="target"/> at no
        /// more than <paramref name="maxSpeed"/> (a step or a bump becomes a short glide, not a pop) and never lags it by
        /// more than <paramref name="maxLag"/>. A non-finite current height snaps to the target; a non-finite target
        /// keeps the current height (the rig never gets a NaN).
        /// </summary>
        public static float FollowHeight(float current, float target, float maxSpeed, float maxLag, float dt)
        {
            if (float.IsNaN(target) || float.IsInfinity(target))
            {
                return float.IsNaN(current) || float.IsInfinity(current) ? 0f : current;
            }
            if (float.IsNaN(current) || float.IsInfinity(current))
            {
                return target;
            }
            float next = dt > 0f ? Mathf.MoveTowards(current, target, Mathf.Max(0f, maxSpeed) * dt) : current;
            float lag = Mathf.Max(0f, maxLag);
            return Mathf.Clamp(next, target - lag, target + lag);
        }

        /// <summary>Yaw (degrees, -180..180] of a rotation: the heading of its forward vector on the XZ plane.</summary>
        public static float Yaw(Quaternion rotation)
        {
            Vector3 f = rotation * Vector3.forward;
            if (f.x * f.x + f.z * f.z < 1e-8f)
            {
                // Looking straight up/down: use the up vector's heading instead.
                Vector3 u = rotation * Vector3.up;
                f = f.y > 0f ? -u : u;
            }
            return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// Rig root pose from the boat: position = boat position + yaw-only rotation of the seat offset (so boat
        /// roll/pitch do not sway the head sideways), height = <paramref name="restEyeY"/> (no heave), rotation =
        /// yaw only.
        /// </summary>
        public static void FollowPose(Vector3 boatPosition, Quaternion boatRotation, Vector3 seatLocalOffset,
            float restEyeY, out Vector3 rigPosition, out Quaternion rigRotation)
        {
            rigRotation = Quaternion.Euler(0f, Yaw(boatRotation), 0f);
            rigPosition = boatPosition + rigRotation * seatLocalOffset;
            rigPosition.y = restEyeY;
        }

        /// <summary>
        /// Offset (child of the rig root, parent of the tracking space) that moves the tracked head from
        /// <paramref name="headInTracking"/> (head pose in tracking space) to the rig root's origin, facing its +Z.
        /// </summary>
        public static void RecenterOffset(Vector3 headInTracking, Quaternion headRotationInTracking,
            out Vector3 offsetPosition, out Quaternion offsetRotation)
        {
            offsetRotation = Quaternion.Euler(0f, -Yaw(headRotationInTracking), 0f);
            offsetPosition = -(offsetRotation * headInTracking);
        }

        /// <summary>
        /// Camera tilt passed from the boat for the "Boat motion" setting: none → 0; subtle → 12.5 % clamped to 1°.
        /// Angles in degrees, signed (-180..180].
        /// </summary>
        public static float PassedTilt(float boatTiltDegrees, bool subtle)
        {
            if (!subtle)
            {
                return 0f;
            }
            return Mathf.Clamp(boatTiltDegrees * SubtleTiltShare, -SubtleTiltMaxDegrees, SubtleTiltMaxDegrees);
        }

        // Ignore wave drift and small steering corrections. Only the vignette eases, never the head pose.
        public static float BoatVignetteShare(float previous, float speed, float yawRate, float dt)
        {
            float target = Mathf.Max(Mathf.InverseLerp(2f, 2.5f, speed), Mathf.InverseLerp(20f, 30f, Mathf.Abs(yawRate)));
            float seconds = target > previous ? .2f : .4f;
            return Mathf.MoveTowards(previous, target, Mathf.Clamp(dt, 0f, 1f / 30f) / seconds);
        }

        /// <summary>Heave passed to the camera: none → 0; subtle → clamped to ±1.5 cm.</summary>
        public static float PassedHeave(float boatHeaveMeters, bool subtle)
        {
            if (!subtle)
            {
                return 0f;
            }
            return Mathf.Clamp(boatHeaveMeters * 0.5f, -SubtleHeaveMaxMeters, SubtleHeaveMaxMeters);
        }
    }
}

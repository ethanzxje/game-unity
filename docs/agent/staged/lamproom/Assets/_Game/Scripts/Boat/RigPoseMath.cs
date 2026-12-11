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
        public const float SubtleTiltShare = 0.25f;

        /// <summary>Max camera pitch/roll from the boat with "Subtle", degrees.</summary>
        public const float SubtleTiltMaxDegrees = 2f;

        /// <summary>Max camera heave from the boat with "Subtle", meters.</summary>
        public const float SubtleHeaveMaxMeters = 0.03f;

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
        /// Rig root pose for a standing spot without a boat (<c>PlayerSpawnPoint</c>): position = spawn point raised by
        /// <paramref name="eyeHeight"/> (the recenter puts the head at the rig origin), rotation = yaw of
        /// <paramref name="facing"/> only (never pitch/roll on the rig).
        /// </summary>
        public static void SpawnPose(Vector3 spawnPosition, Quaternion facing, float eyeHeight,
            out Vector3 rigPosition, out Quaternion rigRotation)
        {
            rigRotation = Quaternion.Euler(0f, Yaw(facing), 0f);
            rigPosition = spawnPosition;
            rigPosition.y += eyeHeight;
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
        /// Camera tilt passed from the boat for the "Boat motion" setting: none → 0; subtle → 25 % clamped to 2°.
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

        /// <summary>Heave passed to the camera: none → 0; subtle → clamped to ±3 cm.</summary>
        public static float PassedHeave(float boatHeaveMeters, bool subtle)
        {
            if (!subtle)
            {
                return 0f;
            }
            return Mathf.Clamp(boatHeaveMeters, -SubtleHeaveMaxMeters, SubtleHeaveMaxMeters);
        }
    }
}

using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Capture of the three nested lens pieces L, M and S by their own slots (02-gameplay.md §5, lamp room v4, user
    /// 2026-12-12: any order, any facing, 15 cm). The three slots share the hole centre, so a piece is only ever tested
    /// against the slot of its own index: a held piece within the capture radius of its slot leaves the hand, slides in and
    /// locks. A piece's pose and its slot's pose are the same frame (the piece's pivot is the hole centre), so seating
    /// means matching the two poses.
    /// </summary>
    public static class RingStack
    {
        /// <summary>
        /// How close a held piece is to its OWN slot: <see cref="RingProximity.Capture"/> within
        /// <paramref name="captureRadius"/>, <see cref="RingProximity.Preview"/> within <paramref name="previewRadius"/>
        /// (the ghost shows), else <see cref="RingProximity.Far"/>. The axis angle must be within
        /// <paramref name="maxAngleDegrees"/> (180 = any facing).
        /// </summary>
        public static RingProximity Proximity(Vector3 pieceCentre, Vector3 pieceAxis, Vector3 slotCentre, Vector3 slotAxis,
            float captureRadius, float previewRadius, float maxAngleDegrees)
        {
            if (AngleDegrees(pieceAxis, slotAxis) > maxAngleDegrees)
            {
                return RingProximity.Far;
            }
            float sq = (pieceCentre - slotCentre).sqrMagnitude;
            if (sq <= captureRadius * captureRadius)
            {
                return RingProximity.Capture;
            }
            return sq <= previewRadius * previewRadius ? RingProximity.Preview : RingProximity.Far;
        }

        /// <summary>Angle between two directions, 0..180° (180 for a zero vector: never aligned).</summary>
        public static float AngleDegrees(Vector3 a, Vector3 b)
        {
            if (a.sqrMagnitude < 1e-12f || b.sqrMagnitude < 1e-12f)
            {
                return 180f;
            }
            float cos = Vector3.Dot(a.normalized, b.normalized);
            return Mathf.Acos(Mathf.Clamp(cos, -1f, 1f)) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// Pose of a sliding panel <paramref name="elapsed"/> s after release: eased from where it was let go to its seat
        /// over <paramref name="seconds"/>; the seat pose once the time is up (or with no slide time).
        /// </summary>
        public static Pose SlidePose(Pose from, Pose seat, float elapsed, float seconds)
        {
            if (seconds <= 0f || elapsed >= seconds)
            {
                return seat;
            }
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / seconds));
            return new Pose(Vector3.Lerp(from.position, seat.position, k), Quaternion.Slerp(from.rotation, seat.rotation, k));
        }
    }
}

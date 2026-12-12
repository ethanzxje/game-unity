using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Socket capture of the lens panels (02-gameplay.md §5, user 2026-12-12: the pieces fit into the big lens; replaces
    /// the spindle). Headset feedback the same day ("when it is close, let it go in"): a held panel is taken as soon as
    /// its centre comes near any free socket, whatever its facing; it leaves the hand, slides to the socket and locks. A panel's pose and its socket's pose are the same frame
    /// (origin = panel centre, +Z = outward, +Y = up), so seating means matching the two poses.
    /// </summary>
    public static class RingStack
    {
        /// <summary>
        /// True when a panel centred at <paramref name="panelCentre"/> with outward normal <paramref name="panelNormal"/>
        /// is inside the capture zone of the socket at <paramref name="socketCentre"/> facing
        /// <paramref name="socketNormal"/>.
        /// </summary>
        public static bool InCaptureZone(Vector3 panelCentre, Vector3 panelNormal, Vector3 socketCentre, Vector3 socketNormal,
            RingCaptureZone zone)
        {
            if ((panelCentre - socketCentre).sqrMagnitude > zone.Radius * zone.Radius)
            {
                return false;
            }
            return AngleDegrees(panelNormal, socketNormal) <= zone.MaxAngleDegrees;
        }

        /// <summary>
        /// Index of the free socket nearest to a held panel within <paramref name="radius"/> (user 2026-12-12: bring a
        /// panel close to any gap and it goes in; any loose panel fits any missing gap), or -1 when none. The panel's
        /// facing is checked against <paramref name="zone"/>'s angle (180° = any facing). Only the first
        /// <paramref name="count"/> entries are read, so callers reuse preallocated arrays.
        /// </summary>
        public static int NearestFreeSocket(Vector3 panelCentre, Vector3 panelNormal, Vector3[] socketCentres,
            Vector3[] socketNormals, bool[] free, int count, float radius, float maxAngleDegrees)
        {
            int best = -1;
            float bestSq = radius * radius;
            for (int j = 0; j < count; j++)
            {
                if (!free[j])
                {
                    continue;
                }
                float sq = (panelCentre - socketCentres[j]).sqrMagnitude;
                if (sq > bestSq || AngleDegrees(panelNormal, socketNormals[j]) > maxAngleDegrees)
                {
                    continue;
                }
                best = j;
                bestSq = sq;
            }
            return best;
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

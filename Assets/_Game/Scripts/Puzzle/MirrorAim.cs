using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>Where the sunlight reflected by the mirror lands relative to the wick (02-gameplay.md §5 step 3).</summary>
    public static class MirrorAim
    {
        /// <summary>
        /// Distance (m) from <paramref name="wick"/> to the reflected ray from the mirror centre; +∞ when the sun hits
        /// the mirror's back or the wick lies behind the mirror. <paramref name="sunTravel"/> = direction the light travels.
        /// </summary>
        public static float SpotDistance(Vector3 mirror, Vector3 normal, Vector3 sunTravel, Vector3 wick)
        {
            if (Vector3.Dot(sunTravel, normal) >= 0f)
            {
                return float.PositiveInfinity;
            }
            Vector3 reflected = Vector3.Reflect(sunTravel.normalized, normal.normalized);
            Vector3 toWick = wick - mirror;
            float along = Vector3.Dot(toWick, reflected);
            if (along <= 0f)
            {
                return float.PositiveInfinity;
            }
            return (toWick - reflected * along).magnitude;
        }

        public static float Strength(float missMetres) => Mathf.Lerp(0.22f, 0.035f, missMetres / 0.5f);

        /// <summary>
        /// Hot/cold of the aim, 0..1: 0 at <paramref name="nearRadius"/> m or more from the wick (or no reflection),
        /// 1 on it. Drives the spot's warmth and brightness (02-gameplay.md §5 step 3).
        /// </summary>
        public static float Heat(float missMetres, float nearRadius)
        {
            if (nearRadius <= 0f || float.IsInfinity(missMetres) || float.IsNaN(missMetres))
            {
                return 0f;
            }
            return 1f - Mathf.Clamp01(missMetres / nearRadius);
        }

        /// <summary>
        /// Alpha of the aim halo on the wick at <paramref name="time"/> s: a slow sine between <paramref name="min"/>
        /// and <paramref name="max"/>, one pulse every <paramref name="period"/> s (a faint breath, never a flash).
        /// </summary>
        public static float HaloAlpha(float time, float min, float max, float period)
        {
            float phase = period > 1e-3f ? time / period : 0f;
            return Mathf.Lerp(min, max, 0.5f - 0.5f * Mathf.Cos(phase * 2f * Mathf.PI));
        }

        /// <summary>
        /// Where a ray leaves the round room when no collider stops it (window glass, open door): the nearest of the
        /// wall cylinder about the room axis, the floor and the ceiling, so the light spot is never drawn in mid-air.
        /// Returns the distance along <paramref name="direction"/> (unit), m.
        /// </summary>
        public static float RoomExit(Vector3 origin, Vector3 direction, float wallRadius, float floorY, float ceilingY)
        {
            float best = float.PositiveInfinity;
            float a = direction.x * direction.x + direction.z * direction.z;
            if (a > 1e-8f)
            {
                float b = origin.x * direction.x + origin.z * direction.z;
                float c = origin.x * origin.x + origin.z * origin.z - wallRadius * wallRadius;
                float disc = b * b - a * c;
                if (disc >= 0f)
                {
                    float t = (-b + Mathf.Sqrt(disc)) / a;
                    if (t > 0f)
                    {
                        best = t;
                    }
                }
            }
            if (direction.y < -1e-5f)
            {
                best = Mathf.Min(best, (floorY - origin.y) / direction.y);
            }
            else if (direction.y > 1e-5f)
            {
                best = Mathf.Min(best, (ceilingY - origin.y) / direction.y);
            }
            return Mathf.Max(0f, best);
        }

        /// <summary>Direction of the reflected sunlight (unit vector).</summary>
        public static Vector3 Reflected(Vector3 normal, Vector3 sunTravel)
        {
            return Vector3.Reflect(sunTravel.normalized, normal.normalized);
        }
    }
}

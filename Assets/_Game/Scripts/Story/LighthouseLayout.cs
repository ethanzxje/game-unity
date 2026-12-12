using UnityEngine;

namespace MyVrGame.Story
{
    /// <summary>
    /// Where the dark lighthouses of the intro stand (user decision 2026-12-12: three lighthouses at random places, not
    /// a regular pattern; one is the nearest to the father's house — lighthouse 1, the one the player rows to — and the
    /// other two stand far from it at random distances). All three inside the porch shot (bearing within
    /// ±<see cref="MaxBearing"/>° of the view) and inside the Sunset fog end (320 m), so they read as silhouettes.
    /// Plain logic: same seed, same layout.
    /// </summary>
    public static class LighthouseLayout
    {
        public const int Count = 3;
        /// <summary>Nearest lighthouse: distance from the viewpoint, m (Sea1: lighthouse 1 is 116 m from the start).</summary>
        public const float NearMin = 105f, NearMax = 140f;
        /// <summary>Far lighthouses: distance from the viewpoint, m (fog end 320 m).</summary>
        public const float FarMin = 200f, FarMax = 300f;
        /// <summary>Bearing of the near one / of every one from the view direction, degrees.</summary>
        public const float NearBearing = 22f, MaxBearing = 42f;
        /// <summary>Least gap between a far lighthouse and the near one, and between the two far ones, m.</summary>
        public const float MinGapToNear = 90f, MinGapFar = 70f;
        private const int Tries = 64;

        /// <summary>
        /// Fills <paramref name="bearings"/> (degrees from <paramref name="forward"/> about +Y) and
        /// <paramref name="positions"/> (Y = <paramref name="origin"/>.y) for <see cref="Count"/> lighthouses; index 0
        /// is the nearest. Both arrays need at least <see cref="Count"/> elements.
        /// </summary>
        public static void Generate(int seed, Vector3 origin, Vector3 forward, float[] bearings, Vector3[] positions)
        {
            var rng = new System.Random(seed);
            forward.y = 0f;
            forward = forward.sqrMagnitude > 1e-6f ? forward.normalized : Vector3.forward;
            bearings[0] = Range(rng, -NearBearing, NearBearing);
            positions[0] = At(origin, forward, bearings[0], Range(rng, NearMin, NearMax));
            for (int i = 1; i < Count; i++)
            {
                float bearing = 0f;
                Vector3 p = origin;
                for (int t = 0; t < Tries; t++)
                {
                    bearing = Range(rng, -MaxBearing, MaxBearing);
                    p = At(origin, forward, bearing, Range(rng, FarMin, FarMax));
                    if (Clear(p, positions, i))
                    {
                        break;
                    }
                }
                if (!Clear(p, positions, i))
                {
                    // Every try too close (never seen with these bands): mirror the near one, far out.
                    bearing = i == 1 ? -Mathf.Sign(bearings[0] + 0.01f) * MaxBearing : Mathf.Sign(bearings[0] + 0.01f) * MaxBearing;
                    p = At(origin, forward, bearing, i == 1 ? FarMax : FarMin + 20f);
                }
                bearings[i] = bearing;
                positions[i] = p;
            }
        }

        private static bool Clear(Vector3 p, Vector3[] placed, int count)
        {
            if (Flat(p - placed[0]) < MinGapToNear)
            {
                return false;
            }
            for (int j = 1; j < count; j++)
            {
                if (Flat(p - placed[j]) < MinGapFar)
                {
                    return false;
                }
            }
            return true;
        }

        private static Vector3 At(Vector3 origin, Vector3 forward, float bearing, float distance)
        {
            Vector3 p = origin + Quaternion.Euler(0f, bearing, 0f) * forward * distance;
            p.y = origin.y;
            return p;
        }

        private static float Flat(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);

        private static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}

using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>
    /// Placement rules of the upright current cues along a lane (04-art-direction.md "Water: Currents", decision log
    /// 2026-12-11): reed clumps on both lane edges (0.8–1.5 m tall, every 3–5 m, leaning 10–25° with the current speed)
    /// and a float rope anchored on the lane edges, bowed downstream by the current. A flat surface texture foreshortens
    /// ~20:1 at the seated eye, so these stand up. Pure functions, no allocation (the caller owns the buffers).
    /// </summary>
    public static class LaneDressing
    {
        public const float MinReedLeanDeg = 10f;
        public const float MaxReedLeanDeg = 25f;

        /// <summary>Speed of the full lean (m/s): the comfort limit of a current (07-comfort.md).</summary>
        public const float FullLeanSpeed = 0.8f;

        /// <summary>Below this speed (m/s) the water counts as still: reeds stand upright.</summary>
        public const float StillSpeed = 0.02f;

        public const float MinClumpSpacing = 3f;
        public const float MaxClumpSpacing = 5f;
        public const float MinReedHeight = 0.8f;
        public const float MaxReedHeight = 1.5f;

        /// <summary>Largest downstream bow of the float rope in the lane core (m).</summary>
        public const float RopeMaxBow = 2.5f;

        /// <summary>Clumps start this far inside the lane entry / exit (m).</summary>
        public const float EndMargin = 6f;

        public const int MaxClumps = 64;

        /// <summary>Lean of a reed in a current of <paramref name="speed"/> m/s: 0 in still water, else 10° → 25° up to 0.8 m/s.</summary>
        public static float ReedLeanDegrees(float speed)
        {
            if (speed < StillSpeed)
            {
                return 0f;
            }
            return Mathf.Lerp(MinReedLeanDeg, MaxReedLeanDeg, speed / FullLeanSpeed);
        }

        /// <summary>Distance of the reed lines from the lane axis (m): the middle of the edge ramp, where the speed is half.</summary>
        public static float EdgeOffset(CurrentLaneSettings lane)
        {
            return lane.coreHalfWidth + 0.5f * lane.rampWidth;
        }

        /// <summary>
        /// Clump positions (x, z) on both edges, upstream to downstream per edge (first the −z edge, then the +z edge),
        /// spaced 3–5 m along the flow, ±0.5 m jitter across. Returns the count written into <paramref name="result"/>.
        /// </summary>
        public static int ClumpPositions(CurrentLaneSettings lane, int seed, Vector2[] result)
        {
            float off = EdgeOffset(lane);
            int n = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = lane.xMin + EndMargin;
                int k = 0;
                while (x < lane.xMax - EndMargin && n < result.Length)
                {
                    float z = lane.laneZ + side * off + (Hash(k, seed + side * 31) - 0.5f);
                    result[n++] = new Vector2(x, z);
                    x += Mathf.Lerp(MinClumpSpacing, MaxClumpSpacing, Hash(k, seed + side * 17 + 3));
                    k++;
                }
            }
            return n;
        }

        /// <summary>Tallest blade of clump <paramref name="index"/> (m), 0.8–1.5 m.</summary>
        public static float ReedHeight(int index, int seed)
        {
            return Mathf.Lerp(MinReedHeight, MaxReedHeight, Hash(index, seed + 101));
        }

        /// <summary>
        /// Downstream offset (m) of a float rope crossing the lane at (x, z): proportional to the local current speed,
        /// <see cref="RopeMaxBow"/> in the core, 0 at the anchors in still water. The rope's shape draws the lane profile.
        /// </summary>
        public static float RopeBow(ICurrentField field, CurrentLaneSettings lane, float x, float z)
        {
            if (lane.speed <= 0f)
            {
                return 0f;
            }
            return RopeMaxBow * Mathf.Clamp01(field.VelocityAt(x, z).magnitude / lane.speed);
        }

        /// <summary>Deterministic 0..1 hash.</summary>
        public static float Hash(int i, int salt)
        {
            float s = Mathf.Sin((i + 1) * 12.9898f + salt * 78.233f) * 43758.5453f;
            return s - Mathf.Floor(s);
        }
    }
}

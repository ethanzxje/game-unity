using UnityEngine;

namespace MyVrGame.Environment
{
    /// <summary>
    /// Project-owned cloud sky for Sea1 (04-art-direction.md "Sea1 Showcase", Sky row: "Paint cloud layers at different
    /// scales"). Three layers in direction space, so the lat-long image has no seam: a low cumulus belt near the
    /// horizon (large, soft), mid-level fleece patches (medium) and high cirrus streaks along the wind (thin, stretched).
    /// <see cref="Density"/> feeds the R channel of the SkyGradient cloud mask (soft edges, the shader's coverage
    /// thins it), <see cref="Shade"/> the G channel (0.5 = average; brighter on the side facing the sun and on top).
    /// Low frequencies only: the finest octave is about 1.5 degrees wide, so it does not shimmer at Quest 3 resolution.
    /// </summary>
    public static class Sea1CloudLayers
    {
        /// <summary>Cirrus streaks run along this horizontal direction (mask space).</summary>
        public static readonly Vector3 Wind = new Vector3(0.8f, 0f, 0.6f);

        /// <summary>
        /// Mask value (R) for a density: SkyGradient shows <c>smoothstep(1 - coverage, 1.35 - coverage, R)</c>, so
        /// density 0 sits below the Sea1 threshold (coverage 0.38 = 0.62) and the bodies of the clouds rise above it with
        /// a soft edge.
        /// </summary>
        /// <summary>The Sea1 preset cloud coverage <see cref="EncodeDensity"/> is made for (Sea1SkyBuilder checks it).</summary>
        public const float DesignCoverage = 0.38f;

        public static float EncodeDensity(float density) => density <= 0f ? 0f : 0.5f + 0.5f * Mathf.Sqrt(Mathf.Clamp01(density));

        /// <summary>Cloud density 0..1 for a unit direction (mask space). Zero below the horizon.</summary>
        public static float Density(Vector3 d)
        {
            float elev = Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg;
            if (elev <= 0f) return 0f;

            // Low cumulus belt: 2-30 degrees, squashed vertically (seen edge-on near the horizon), flat-ish base.
            float belt = Smooth(2f, 7f, elev) * (1f - Smooth(18f, 32f, elev));
            Vector3 warp = new Vector3(Fbm(d * 1.3f + new Vector3(5.1f, 0f, 2.3f), 2), 0f, Fbm(d * 1.3f + new Vector3(-3.7f, 0f, 8.9f), 2)) * 0.35f;
            // Break up the broad belt with smaller rising lobes and wispy gaps along the edges.
            Vector3 detail = new Vector3(d.x * 17f, d.y * 27f, d.z * 17f) + warp * 3f;
            float billows = Fbm(detail, 3) - 0.5f;
            warp.y = billows * 0.42f;
            float cumulus = Fbm(new Vector3(d.x * 3.2f, d.y * 7.5f, d.z * 3.2f) + warp, 4) + billows * 0.22f;
            // The belt swells and thins around the horizon so its puffs do not repeat.
            float swell = Mathf.Lerp(0.6f, 1.25f, Smooth(0.30f, 0.70f, Fbm(d * 0.9f + new Vector3(-4.4f, 0f, 7.1f), 2)));
            cumulus = Mathf.Clamp01(Smooth(0.44f, 0.74f, cumulus) * belt * swell);

            // Mid fleece: patches 15-60 degrees, gathered into a few large groups.
            float midBand = Smooth(12f, 22f, elev) * (1f - Smooth(50f, 70f, elev));
            float groups = Smooth(0.40f, 0.62f, Fbm(d * 1.4f + new Vector3(11.3f, 4.1f, -6.2f), 2));
            float fleece = Smooth(0.42f, 0.80f, Fbm(d * 4.2f + new Vector3(-7.7f, 2.9f, 3.3f), 3) + billows * 0.25f) * groups * midBand * 0.85f;

            // High cirrus: long streaks along the wind, 25-85 degrees, faint.
            Vector3 across = new Vector3(-Wind.z, 0f, Wind.x);
            float along = Vector3.Dot(d, Wind), side = Vector3.Dot(d, across);
            float streak = Fbm(new Vector3(along * 1.8f, d.y * 10f, side * 11f) + new Vector3(2.2f, -9.4f, 5.5f), 3);
            float cirrusBand = Smooth(25f, 40f, elev) * (1f - Smooth(70f, 88f, elev));
            float cirrus = Smooth(0.40f, 0.86f, streak) * cirrusBand * 0.65f; // wide ramp: soft streak edges

            return 1f - (1f - cumulus) * (1f - fleece) * (1f - cirrus);
        }

        /// <summary>
        /// Local shading 0..1 (0.5 = average) for direction <paramref name="d"/> and the sun <paramref name="sun"/>,
        /// both in mask space: the side of a cloud that faces the sun and its top are lighter, the base darker.
        /// </summary>
        public static float Shade(Vector3 d, Vector3 sun)
        {
            const float eps = 0.014f;
            Vector3 toSun = (sun - Vector3.Dot(sun, d) * d);
            toSun = toSun.sqrMagnitude > 1e-8f ? toSun.normalized : Vector3.up;
            Vector3 up = (Vector3.up - d.y * d);
            up = up.sqrMagnitude > 1e-8f ? up.normalized : toSun;
            float here = Density(d);
            float sunSide = here - Density((d + toSun * eps).normalized); // > 0: thinner toward the sun = lit edge
            float topSide = here - Density((d + up * eps).normalized);
            float shadow = Density((d + toSun * 0.065f).normalized);
            return Mathf.Clamp01(0.54f + sunSide * 0.86f + topSide * 0.55f - here * 0.09f - shadow * 0.16f);
        }

        /// <summary>Unit direction for pixel (x, y) of a w×h lat-long image (Unity's cube-from-lat-long layout:
        /// x = 0 at -Z, increasing toward +X; y = 0 at the top).</summary>
        public static Vector3 LatLongDirection(int x, int y, int w, int h)
        {
            float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
            float phi = (u - 0.5f) * 2f * Mathf.PI;   // longitude
            float theta = (0.5f - v) * Mathf.PI;      // latitude
            float c = Mathf.Cos(theta);
            return new Vector3(Mathf.Sin(phi) * c, Mathf.Sin(theta), -Mathf.Cos(phi) * c);
        }

        private static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        private static float Fbm(Vector3 p, int octaves)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Noise(p) * amp;
                norm += amp;
                p = p * 2.03f + new Vector3(17.1f, 31.7f, 9.3f);
                amp *= 0.5f;
            }
            return sum / norm;
        }

        // Value noise with smooth interpolation, hashed lattice: deterministic on every platform.
        private static float Noise(Vector3 p)
        {
            int ix = Mathf.FloorToInt(p.x), iy = Mathf.FloorToInt(p.y), iz = Mathf.FloorToInt(p.z);
            float fx = p.x - ix, fy = p.y - iy, fz = p.z - iz;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            fz = fz * fz * (3f - 2f * fz);
            float a = Mathf.Lerp(Lattice(ix, iy, iz), Lattice(ix + 1, iy, iz), fx);
            float b = Mathf.Lerp(Lattice(ix, iy + 1, iz), Lattice(ix + 1, iy + 1, iz), fx);
            float c = Mathf.Lerp(Lattice(ix, iy, iz + 1), Lattice(ix + 1, iy, iz + 1), fx);
            float e = Mathf.Lerp(Lattice(ix, iy + 1, iz + 1), Lattice(ix + 1, iy + 1, iz + 1), fx);
            return Mathf.Lerp(Mathf.Lerp(a, b, fy), Mathf.Lerp(c, e, fy), fz);
        }

        private static float Lattice(int x, int y, int z)
        {
            uint h = (uint)x * 73856093u ^ (uint)y * 19349663u ^ (uint)z * 83492791u;
            h ^= h >> 13;
            h *= 0x5bd1e995u;
            h ^= h >> 15;
            return (h & 0xFFFFFF) / 16777216f;
        }
    }
}

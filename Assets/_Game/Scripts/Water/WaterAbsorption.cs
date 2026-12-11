using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>
    /// The water body as an absorbing, scattering layer over the bed (per-channel Beer-Lambert), plain C#; Water.shader
    /// evaluates the same formulas per pixel (04-art-direction.md "Water: Color / Clarity"). Colours are linear RGB at
    /// the reference irradiance (the shader scales them by the actual sun + ambient irradiance, so the water goes dark at
    /// night). No depth or opaque texture: the depth comes from the baked bed height.
    /// <para>Light reaching the eye through the water: bed * T + inscatter * (1 - T), with T = exp(-k * path) per
    /// channel and path = depth / cos(refracted view angle) + depth (down-welling light to the bed).</para>
    /// </summary>
    public static class WaterAbsorption
    {
        /// <summary>Cosine of the refracted angle under the surface for a view cosine <paramref name="ndv"/> (n = 1.333).</summary>
        public static float CosRefracted(float ndv)
        {
            float c = Mathf.Clamp01(ndv);
            float n = WaterOptics.RefractiveIndex;
            return Mathf.Sqrt(Mathf.Max(1f - (1f - c * c) / (n * n), 1e-4f));
        }

        /// <summary>Optical path through the water to the bed and back up for the light, m.</summary>
        public static float PathLength(float depth, float ndv)
        {
            float d = Mathf.Max(depth, 0f);
            return d / CosRefracted(ndv) + d;
        }

        /// <summary>Per-channel transmittance exp(-k * path).</summary>
        public static Vector3 Transmittance(Vector3 k, float depth, float ndv)
        {
            float p = PathLength(depth, ndv);
            return new Vector3(Mathf.Exp(-k.x * p), Mathf.Exp(-k.y * p), Mathf.Exp(-k.z * p));
        }

        /// <summary>How much of the real bed shows through (the alpha-blend weight of the bed): mean transmittance.</summary>
        public static float BedVisibility(Vector3 k, float depth, float ndv)
        {
            Vector3 t = Transmittance(k, depth, ndv);
            return (t.x + t.y + t.z) / 3f;
        }

        /// <summary>Colour of the water body seen from above (no surface reflection), linear, reference irradiance.</summary>
        public static Vector3 BodyColor(Vector3 k, Vector3 inscatter, Vector3 bedColor, float depth, float ndv)
        {
            Vector3 t = Transmittance(k, depth, ndv);
            return new Vector3(
                bedColor.x * t.x + inscatter.x * (1f - t.x),
                bedColor.y * t.y + inscatter.y * (1f - t.y),
                bedColor.z * t.z + inscatter.z * (1f - t.z));
        }

        /// <summary>
        /// The bed colour term that makes <see cref="BodyColor"/> equal <paramref name="shallow"/> at the reference depth
        /// and view: the palette's shallow colour is reproduced exactly there, deeper water converges to the in-scatter
        /// (deep) colour. Clamped to [0, 1].
        /// </summary>
        public static Vector3 BedColorForShallow(Vector3 k, Vector3 inscatter, Vector3 shallow, float refDepth, float refNdv)
        {
            Vector3 t = Transmittance(k, refDepth, refNdv);
            return new Vector3(
                Mathf.Clamp01((shallow.x - inscatter.x * (1f - t.x)) / Mathf.Max(t.x, 1e-4f)),
                Mathf.Clamp01((shallow.y - inscatter.y * (1f - t.y)) / Mathf.Max(t.y, 1e-4f)),
                Mathf.Clamp01((shallow.z - inscatter.z * (1f - t.z)) / Mathf.Max(t.z, 1e-4f)));
        }
    }
}

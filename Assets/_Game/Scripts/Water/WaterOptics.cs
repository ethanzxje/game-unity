using System;
using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>
    /// Surface optics of the water shader in plain C# (the HLSL in Water.shader mirrors these formulas; EditMode tests
    /// pin them). Slope statistics follow Cox-Munk for light wind (04-art-direction.md "Water: Reflection / Specular").
    /// </summary>
    public static class WaterOptics
    {
        /// <summary>Normal-incidence reflectance of water (IOR 1.333).</summary>
        public const float F0 = 0.02f;

        /// <summary>Refractive index of water.</summary>
        public const float RefractiveIndex = 1.333f;

        /// <summary>
        /// Effective Fresnel of a rough surface (Bruneton, Neyret and Holzschuch 2010 fit):
        /// F = R + (1 - R) (1 - cos theta)^5 exp(-2.69 sigma) / (1 + 22.7 sigma^1.5), sigma = RMS of the unresolved
        /// slope in the view direction. sigma = 0 gives Schlick.
        /// </summary>
        public static float EffectiveFresnel(float cosTheta, float sigma)
        {
            float c = Mathf.Clamp01(cosTheta);
            float s = Mathf.Max(sigma, 0f);
            float m = 1f - c;
            float m5 = m * m * m * m * m;
            return F0 + (1f - F0) * m5 * Mathf.Exp(-2.69f * s) / (1f + 22.7f * Mathf.Pow(s, 1.5f));
        }

        /// <summary>GGX / Beckmann alpha for a per-axis slope RMS <paramref name="sigmaPerAxis"/> (alpha^2 = 2 sigma^2).</summary>
        public static float Alpha(float sigmaPerAxis)
        {
            return Mathf.Sqrt(2f) * Mathf.Max(sigmaPerAxis, 0f);
        }

        /// <summary>Exact Fresnel reflectance of unpolarised light at an air-water interface, for reference checks.</summary>
        public static float ExactFresnel(float cosTheta)
        {
            double ci = Math.Max(Math.Min(cosTheta, 1.0), 0.0);
            double n = RefractiveIndex;
            double st2 = (1.0 - ci * ci) / (n * n);
            if (st2 >= 1.0)
            {
                return 1f;
            }
            double ct = Math.Sqrt(1.0 - st2);
            double rs = (ci - n * ct) / (ci + n * ct);
            double rp = (n * ci - ct) / (n * ci + ct);
            return (float)(0.5 * (rs * rs + rp * rp));
        }

        /// <summary>
        /// Per-axis slope variance the shader moves from the normal into roughness for one cascade: the cascade keeps
        /// waves longer than 4 pixel footprints in its normal (2x Nyquist margin against VR shimmer) and hands the rest
        /// to sigma^2, so the total variance is constant at every distance.
        /// </summary>
        public static float SubPixelVariance(float cascadeVariancePerAxis, float footprint, float minWavelength, float maxWavelength)
        {
            float resolved = RippleSpectrum.ResolvedFraction(4f * footprint, minWavelength, maxWavelength);
            return cascadeVariancePerAxis * (1f - resolved);
        }
    }
}

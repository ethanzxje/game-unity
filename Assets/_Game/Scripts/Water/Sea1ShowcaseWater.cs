using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>
    /// Plain C# copy of the Sea1 Showcase water terms that the <c>_SEA1_SHOWCASE</c> branch of Sea1Pelagic.shader
    /// evaluates per pixel: the rough air-water Fresnel, rock-edge foam reach and coverage, and the shallow caustic
    /// envelope. The shader uses the same constants; EditMode tests pin the physical limits (2 % at normal incidence,
    /// no foam or caustic energy outside its band) so a later art tweak cannot silently break them.
    /// </summary>
    public static class Sea1ShowcaseWater
    {
        /// <summary>Foam reaches this far from the rock (m) at slack water.</summary>
        public const float FoamReachCalm = 0.55f;

        /// <summary>Extra foam reach (m) at the top of a rising swell.</summary>
        public const float FoamReachSurge = 1.6f;

        /// <summary>Beyond this distance from rock (m) the shader never adds foam, whatever the swell.</summary>
        public const float FoamMaxReach = FoamReachCalm + FoamReachSurge;

        /// <summary>Caustic cell frequency on the bed (radians per metre); cells about 0.7 m across.</summary>
        public const float CausticFrequency = 9.0f;

        /// <summary>No caustic energy below this water depth (m); the focal length of the ripples is longer.</summary>
        public const float CausticMinDepth = 0.08f;

        /// <summary>Caustics fade to nothing by this depth (m), matching the bed trace limit.</summary>
        public const float CausticMaxDepth = 4.3f;

        /// <summary>Most of the sky the reflection may cover, so grazing water keeps its teal body colour.</summary>
        public const float FresnelCap = 0.42f;

        /// <summary>Mean of the two-web caustic pattern; the value every web resolves to at a coarse footprint.</summary>
        public const float CausticMean = 0.16f * 0.62f + 0.16f * 0.38f + 0.16f * 0.16f * 0.9f;

        /// <summary>Caustic contrast about its mean (0.7 = 30 % softer than the raw focal web).</summary>
        public const float CausticContrast = 0.7f;

        /// <summary>
        /// Unpolarised Fresnel reflectance at an air-water interface for a rough surface: the shader replaces the
        /// cosine by sqrt(cos^2 + variance (1 - cos^2)) before the exact dielectric term.
        /// </summary>
        public static float RoughFresnel(float cosTheta, float slopeVariance)
        {
            float c = Mathf.Clamp01(cosTheta);
            float v = Mathf.Max(0f, slopeVariance);
            float rough = Mathf.Sqrt(c * c + v * (1f - c * c));
            return WaterOptics.ExactFresnel(rough);
        }

        /// <summary>How far (m) foam runs out from the rock for a swell height <paramref name="surge"/> (m).</summary>
        public static float FoamReach(float surge)
        {
            return FoamReachCalm + FoamReachSurge * Mathf.Clamp01(surge * 3f + 0.4f);
        }

        /// <summary>
        /// Fraction of the water surface covered by foam at <paramref name="shore"/> metres from the nearest rock and
        /// swell height <paramref name="surge"/>, before the lace pattern breaks it up.
        /// </summary>
        public static float FoamCoverage(float shore, float surge)
        {
            float reach = FoamReach(surge);
            return 1f - SmoothStep(reach * 0.35f, reach, Mathf.Max(0f, shore));
        }

        /// <summary>Caustic strength envelope (0..1) over the bed depth <paramref name="depth"/> (m).</summary>
        public static float CausticEnvelope(float depth)
        {
            float d = Mathf.Max(0f, depth);
            return SmoothStep(CausticMinDepth, 0.4f, d) * Mathf.Exp(-d * 0.55f) * (1f - SmoothStep(3.2f, CausticMaxDepth, d));
        }

        /// <summary>Caustic web value after the contrast pull toward its mean; keeps the mean light on the bed.</summary>
        public static float ShapeCaustic(float raw)
        {
            return Mathf.Max(0f, CausticMean + (raw - CausticMean) * CausticContrast);
        }

        /// <summary>Reflection weight actually used: the rough Fresnel, never above <see cref="FresnelCap"/>.</summary>
        public static float ReflectionWeight(float cosTheta, float slopeVariance)
        {
            return Mathf.Min(RoughFresnel(cosTheta, slopeVariance), FresnelCap);
        }

        /// <summary>HLSL smoothstep.</summary>
        public static float SmoothStep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }
    }
}

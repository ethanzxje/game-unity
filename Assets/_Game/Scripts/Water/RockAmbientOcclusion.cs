using System;
using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>
    /// Per-vertex ambient occlusion for the Sea1 Showcase stone (04-art-direction.md "Stone": occluded joints in
    /// vertex colour). Cosine-weighted, deterministic hemisphere directions; the caller supplies the ray test so the
    /// logic runs without the engine in EditMode tests. Result 1 = fully open sky, 0 = fully enclosed.
    /// </summary>
    public static class RockAmbientOcclusion
    {
        /// <summary>Hemisphere samples per vertex used by the Sea1 rock bake.</summary>
        public const int DefaultSamples = 24;

        /// <summary>Rays shorter than this (m) are ignored so a vertex does not occlude itself.</summary>
        public const float SelfOffset = 0.02f;

        /// <summary>Unit direction <paramref name="index"/> of <paramref name="count"/> on the cosine-weighted
        /// hemisphere around +Y (Fibonacci spiral, no randomness).</summary>
        public static Vector3 HemisphereDirection(int index, int count)
        {
            float u = (index + 0.5f) / count;
            float r = Mathf.Sqrt(u);
            float phi = index * 2.39996323f; // golden angle
            return new Vector3(r * Mathf.Cos(phi), Mathf.Sqrt(Mathf.Max(0f, 1f - u)), r * Mathf.Sin(phi));
        }

        /// <summary>
        /// Openness of a surface point: fraction of cosine-weighted rays within <paramref name="maxDistance"/>
        /// that escape. <paramref name="blocked"/> gets origin, direction and distance, and returns true on a hit.
        /// </summary>
        public static float Openness(Vector3 point, Vector3 normal, float maxDistance, int samples,
            Func<Vector3, Vector3, float, bool> blocked)
        {
            if (samples <= 0) throw new ArgumentOutOfRangeException(nameof(samples));
            Vector3 n = normal.sqrMagnitude > 1e-8f ? normal.normalized : Vector3.up;
            Quaternion toNormal = Quaternion.FromToRotation(Vector3.up, n);
            Vector3 origin = point + n * SelfOffset;
            int open = 0;
            for (int i = 0; i < samples; i++)
            {
                Vector3 dir = toNormal * HemisphereDirection(i, samples);
                if (!blocked(origin, dir, maxDistance)) open++;
            }
            return (float)open / samples;
        }

        /// <summary>Vertex colour byte for an openness value: a soft curve so joints darken and faces stay bright.</summary>
        public static byte Encode(float openness)
        {
            float o = Mathf.Clamp01(openness);
            float shaded = Mathf.Lerp(0.18f, 1f, Mathf.Pow(o, 0.8f));
            return (byte)Mathf.RoundToInt(shaded * 255f);
        }
    }
}

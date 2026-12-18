using System.Collections.Generic;
using UnityEngine;

namespace MyVrGame.Environment
{
    /// <summary>
    /// Deterministic placement of Sea1 ground-cover tufts (Sea1 Showcase, vegetation: grass and low scrub). At most one
    /// tuft per grid cell, taken from a ground sample in the inner part of the cell, so neighbours keep at least
    /// <see cref="MinSpacing"/> apart; slope, height above the sea and a per-cell keep chance thin it out so the cover
    /// reads in patches, not a carpet. Over budget, cells are dropped by hash (spread evenly), never by sample order.
    /// </summary>
    public static class GroundCoverScatter
    {
        /// <summary>Grid cell size (m); at most one tuft per cell.</summary>
        public const float CellSize = 0.28f;

        /// <summary>A sample counts for its cell only within this distance of the cell centre (fraction of the cell).</summary>
        public const float InnerRadius = 0.35f;

        /// <summary>Guaranteed distance between two tufts (m): two inner disks of neighbouring cells never touch closer.</summary>
        public const float MinSpacing = CellSize * (1f - 2f * InnerRadius);

        /// <summary>Steepest ground (degrees from up) that still carries tufts.</summary>
        public const float MaxSlopeDegrees = 38f;

        /// <summary>No tufts below this height above the sea (m): spray and the wet band.</summary>
        public const float MinHeightAboveSea = 0.9f;

        /// <summary>Fraction of eligible cells that get a tuft.</summary>
        public const float KeepChance = 0.55f;

        /// <summary>Hard cap on tufts in Sea1, from the vegetation GPU row (1.40 ms) at <see cref="TrianglesPerTuft"/> each.</summary>
        public const int MaxTufts = 48000 / TrianglesPerTuft;

        /// <summary>One instanced blade fan or a crossed shrub/flower, plus a moss pad. Three quads and a four-triangle moss crown.</summary>
        public const int TrianglesPerTuft = 10;

        /// <summary>One placed tuft: position on the ground, its up (ground normal blended to world up), yaw, scale.</summary>
        public struct Tuft
        {
            public Vector3 Position;
            public Vector3 Normal;
            public Vector3 Up => Vector3.Slerp(Vector3.up, Normal, .5f);
            public float Yaw;
            public float Scale;
        }

        /// <summary>
        /// Places tufts on <paramref name="samples"/> (ground points with normals, any order). Same input and seed give
        /// the same output. At most one tuft per <see cref="CellSize"/> cell and never more than
        /// <see cref="MaxTufts"/>.
        /// </summary>
        public static List<Tuft> Place(IReadOnlyList<(Vector3 point, Vector3 normal)> samples, int seed)
        {
            var taken = new HashSet<long>();
            var result = new List<Tuft>();
            var order = new List<float>();
            float cosMax = Mathf.Cos(MaxSlopeDegrees * Mathf.Deg2Rad);
            float inner = InnerRadius * CellSize;
            // The seed also shifts the grid, so another seed moves every tuft, not only which cells keep one.
            float ox = Unit(Hash((uint)seed, 101u, 7u)) * CellSize, oz = Unit(Hash((uint)seed, 103u, 13u)) * CellSize;
            foreach (var (point, normal) in samples)
            {
                Vector3 n = normal.sqrMagnitude > 1e-8f ? normal.normalized : Vector3.up;
                if (n.y < cosMax || point.y < MinHeightAboveSea) continue;
                int cx = Mathf.FloorToInt((point.x - ox) / CellSize);
                int cz = Mathf.FloorToInt((point.z - oz) / CellSize);
                float dx = point.x - ox - (cx + 0.5f) * CellSize, dz = point.z - oz - (cz + 0.5f) * CellSize;
                if (dx * dx + dz * dz > inner * inner) continue;
                long key = ((long)cx << 32) ^ (uint)cz;
                if (taken.Contains(key)) continue;
                taken.Add(key);
                uint h = Hash((uint)cx, (uint)cz, (uint)seed);
                float patch = Patchiness(point);
                if (Unit(h) > KeepChance * patch) continue;
                result.Add(new Tuft
                {
                    Position = point,
                    Normal = n,
                    Yaw = Unit(Hash(h, 17u, 3u)) * 360f,
                    // Tufts grow fuller in the heart of a drift and thinner at its edge.
                    Scale = Mathf.Lerp(0.6f, 1.3f, Unit(Hash(h, 29u, 5u))) * Mathf.Lerp(0.7f, 1.2f, patch / 1.8f),
                });
                order.Add(Unit(Hash(h, 41u, 11u)));
            }
            if (result.Count <= MaxTufts) return result;
            // Over budget: keep the MaxTufts cells with the lowest hash, in their original order (even thinning).
            var index = new List<int>(result.Count);
            for (int i = 0; i < result.Count; i++) index.Add(i);
            index.Sort((a, b) => order[a] != order[b] ? order[a].CompareTo(order[b]) : a.CompareTo(b));
            index.RemoveRange(MaxTufts, index.Count - MaxTufts);
            index.Sort();
            var kept = new List<Tuft>(MaxTufts);
            foreach (int i in index) kept.Add(result[i]);
            return kept;
        }

        /// <summary>Distance (m) at which a LODGroup of world size <paramref name="size"/> drops below
        /// <paramref name="screenHeight"/> of a view with vertical field of view <paramref name="fovDegrees"/>.</summary>
        public static float CullDistance(float size, float fovDegrees, float screenHeight)
            => size / (2f * Mathf.Tan(fovDegrees * 0.5f * Mathf.Deg2Rad) * screenHeight);

        /// <summary>0..1.8 patch field: dense drifts with fully bare gaps between them, a few metres across.</summary>
        public static float Patchiness(Vector3 p)
        {
            float a = Mathf.Sin(p.x * 0.61f + Mathf.Sin(p.z * 0.37f) * 1.7f);
            float b = Mathf.Sin(p.z * 0.53f - Mathf.Sin(p.x * 0.29f) * 1.3f);
            float t = Mathf.Clamp01((a * b + 0.15f) / 0.75f);
            return 1.8f * t * t * (3f - 2f * t);
        }

        private static uint Hash(uint x, uint y, uint z)
        {
            uint h = x * 73856093u ^ y * 19349663u ^ z * 83492791u;
            h ^= h >> 13;
            h *= 0x5bd1e995u;
            h ^= h >> 15;
            return h;
        }

        private static float Unit(uint h) => (h & 0xFFFFFF) / 16777216f;
    }
}

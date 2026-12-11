using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>
    /// Height of the lagoon bed (the seabed under the water and the bank around it) as a function of world (x, z),
    /// plus the distance to the shore line. The scene builder bakes it into the lagoon data texture the water shader
    /// reads (no depth texture on Quest, 04-art-direction.md "Water: Color"): depth = level − bed. Square lagoon of
    /// half size <c>halfSize</c>: deep floor in the middle, shallows sloping up over <c>shallowsWidth</c> to
    /// <c>shallowDepth</c> at the edge, then a bank rising to <c>bankHeight</c> above the level over <c>bankWidth</c>.
    /// </summary>
    public sealed class LagoonBed
    {
        private readonly float level;
        private readonly float halfSize;
        private readonly float deepDepth;
        private readonly float shallowDepth;
        private readonly float shallowsWidth;
        private readonly float bankWidth;
        private readonly float bankHeight;
        private readonly Vector4[] boxes;
        private readonly float shelfWidth;
        private readonly float shelfDepth;

        /// <param name="boxes">Rectangles (minX, minZ, maxX, maxZ) that are land at the waterline (rock wall footprint).</param>
        public LagoonBed(float level, float halfSize, float deepDepth, float shallowDepth, float shallowsWidth,
            float bankWidth, float bankHeight, Vector4[] boxes)
            : this(level, halfSize, deepDepth, shallowDepth, shallowsWidth, bankWidth, bankHeight, boxes, 0f, 0f)
        {
        }

        /// <param name="shelfWidth">Rubble shelf around each box footprint: the bed rises from the floor to <paramref name="shelfDepth"/> below the level at the footprint over this distance, m.</param>
        public LagoonBed(float level, float halfSize, float deepDepth, float shallowDepth, float shallowsWidth,
            float bankWidth, float bankHeight, Vector4[] boxes, float shelfWidth, float shelfDepth)
        {
            this.shelfWidth = shelfWidth;
            this.shelfDepth = shelfDepth;
            this.level = level;
            this.halfSize = halfSize;
            this.deepDepth = deepDepth;
            this.shallowDepth = shallowDepth;
            this.shallowsWidth = shallowsWidth;
            this.bankWidth = Mathf.Max(bankWidth, 0.01f);
            this.bankHeight = bankHeight;
            this.boxes = boxes ?? new Vector4[0];
        }

        /// <summary>Distance outside the water edge (±halfSize, Chebyshev) where the bank crosses the water level, m.</summary>
        public float ShoreOffset => bankWidth * shallowDepth / (shallowDepth + bankHeight);

        /// <summary>World Y of the bed (or the bank) at (x, z).</summary>
        public float HeightAt(float x, float z)
        {
            float e = halfSize - Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            float rel;
            if (e >= shallowsWidth)
            {
                rel = -deepDepth;
            }
            else if (e >= 0f)
            {
                rel = Mathf.Lerp(-shallowDepth, -deepDepth, e / shallowsWidth);
            }
            else
            {
                rel = Mathf.Lerp(-shallowDepth, bankHeight, Mathf.Clamp01(-e / bankWidth));
            }
            float h = level + rel;
            if (InsideBox(x, z))
            {
                h = Mathf.Max(h, level + bankHeight);
            }
            else if (shelfWidth > 0f)
            {
                for (int i = 0; i < boxes.Length; i++)
                {
                    float d = DistanceToBox(boxes[i], x, z);
                    if (d < shelfWidth)
                    {
                        h = Mathf.Max(h, Mathf.Lerp(level - shelfDepth, h, d / shelfWidth));
                    }
                }
            }
            return h;
        }

        /// <summary>Depth of the water at (x, z), m (0 on land).</summary>
        public float DepthAt(float x, float z)
        {
            return Mathf.Max(0f, level - HeightAt(x, z));
        }

        /// <summary>Distance from (x, z) to the nearest shore line (bank or rock footprint) in the water, m; 0 on land.</summary>
        public float ShoreDistanceAt(float x, float z)
        {
            if (HeightAt(x, z) >= level)
            {
                return 0f;
            }
            float e = halfSize - Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            float d = e + ShoreOffset;
            for (int i = 0; i < boxes.Length; i++)
            {
                d = Mathf.Min(d, DistanceToBox(boxes[i], x, z));
            }
            return Mathf.Max(d, 0f);
        }

        private static float DistanceToBox(Vector4 b, float x, float z)
        {
            float dx = Mathf.Max(Mathf.Max(b.x - x, x - b.z), 0f);
            float dz = Mathf.Max(Mathf.Max(b.y - z, z - b.w), 0f);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private bool InsideBox(float x, float z)
        {
            for (int i = 0; i < boxes.Length; i++)
            {
                Vector4 b = boxes[i];
                if (x >= b.x && x <= b.z && z >= b.y && z <= b.w)
                {
                    return true;
                }
            }
            return false;
        }
    }
}

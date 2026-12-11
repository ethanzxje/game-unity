using System;

namespace MyVrGame.Water
{
    /// <summary>Shape of the camera-centred radial water mesh (04-art-direction.md "Water": 0.15 m within 10 m, ≤ 40 k triangles).</summary>
    [Serializable]
    public struct WaterMeshSettings
    {
        /// <summary>Radius of the finest zone, m.</summary>
        public float innerRadius;

        /// <summary>Vertex spacing (radial and along the ring) inside <see cref="innerRadius"/>, m.</summary>
        public float innerSpacing;

        /// <summary>Beyond the inner zone the spacing grows as innerSpacing·exp((r − innerRadius) / growthLength).</summary>
        public float growthLength;

        /// <summary>Spacing never exceeds this fraction of the radius (keeps every ring at ≥ minSegments).</summary>
        public float maxSpacingPerRadius;

        /// <summary>Outer radius, m: must cover the lagoon corners (50·√2 = 70.7 m) and reach the bank.</summary>
        public float outerRadius;

        public int minSegments;

        public static WaterMeshSettings Default => new WaterMeshSettings
        {
            innerRadius = 10f,
            innerSpacing = 0.15f,
            growthLength = 2f,
            maxSpacingPerRadius = 0.39f,
            outerRadius = 80f,
            minSegments = 16,
        };

        /// <summary>Vertex spacing at radius <paramref name="r"/>, m.</summary>
        public float SpacingAt(float r)
        {
            if (r < innerRadius)
            {
                return innerSpacing;
            }
            float grown = innerSpacing * UnityEngine.Mathf.Exp(UnityEngine.Mathf.Min((r - innerRadius) / growthLength, 20f));
            return UnityEngine.Mathf.Min(grown, maxSpacingPerRadius * r);
        }
    }
}

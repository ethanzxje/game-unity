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

        /// <summary>
        /// Outer radius, m. Open sea (no bed or bank since 2026-12-12): the water must reach past the fog end of every
        /// time-of-day preset (≤ 400 m), so its rim is fully fogged into the horizon colour, and stay inside the camera
        /// far clip (600 m). At 80 m the rim was a visible edge: a band of water with sky below a lighthouse 110 m away
        /// (user report 2026-12-12).
        /// </summary>
        public float outerRadius;

        public int minSegments;
        [UnityEngine.Tooltip("Optional Sea1 long-wave sampling range (0 = use the legacy mesh).")]
        public float swellMidRadius;
        public float swellMidSpacing;
        public float swellFarRadius;
        public float swellFarSpacing;

        public static WaterMeshSettings Default => new WaterMeshSettings
        {
            innerRadius = 10f,
            innerSpacing = 0.15f,
            growthLength = 2f,
            maxSpacingPerRadius = 0.39f,
            outerRadius = 580f,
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
            float spacing = UnityEngine.Mathf.Min(grown, maxSpacingPerRadius * r);
            if (swellMidSpacing > 0f && r < swellMidRadius)
            {
                spacing = UnityEngine.Mathf.Min(spacing,swellMidSpacing);
            }
            else if (swellFarSpacing > 0f && r < swellFarRadius)
            {
                spacing = UnityEngine.Mathf.Min(spacing,swellFarSpacing);
            }
            return spacing;
        }
    }
}

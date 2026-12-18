using UnityEngine;

namespace MyVrGame.Environment
{
    /// <summary>
    /// Vertex wind for Sea1 trees (Sea1 Showcase, vegetation: "vertex wind"), the plain C# copy of the
    /// <c>_COAST_WIND</c> path in ReferenceCoast.shader. A tree bends with its height above the ground: the weight is
    /// baked per vertex into vertex colour alpha as <c>1 - weight</c>, so a mesh that was never baked (alpha 255)
    /// stays still in every scene. Sway runs on the shared water clock; every period divides its 600 s wrap, so the
    /// motion never jumps when the clock wraps.
    /// </summary>
    public static class FoliageWind
    {
        /// <summary>Height above the ground (m) at which a tree reaches full sway: the tallest Sea1 wind-pruned
        /// pine (<c>Art/blender/sea1_coastal_pines.py</c>, 2.3–6.3 m), so its crown carries the motion.</summary>
        public const float ReachHeight = 6f;

        /// <summary>Largest sideways sway (m) of a fully weighted vertex: a calm sea breeze, read at distance.</summary>
        public const float MaxSway = 0.10f;

        /// <summary>Main bend period (s): 150 cycles per 600 s clock wrap.</summary>
        public const float BendPeriod = 4f;

        /// <summary>Small flutter period (s): 240 cycles per wrap.</summary>
        public const float FlutterPeriod = 2.5f;

        /// <summary>Gust envelope period (s): 20 cycles per wrap.</summary>
        public const float GustPeriod = 30f;

        /// <summary>Phase change per metre along the wind, so a gust travels through the canopy.</summary>
        public const float PhasePerMetre = 0.35f;

        /// <summary>Unit wind direction on the water plane (onshore breeze from the open sea).</summary>
        public static readonly Vector2 Direction = new Vector2(0.8f, 0.6f);

        /// <summary>Sway weight (0..1) for a vertex at <paramref name="heightAboveGround"/> metres: quadratic, so
        /// the trunk base never moves and the crown carries the motion.</summary>
        public static float SwayWeight(float heightAboveGround)
        {
            float h = Mathf.Clamp01(heightAboveGround / ReachHeight);
            return h * h;
        }

        /// <summary>Vertex colour alpha byte that stores <paramref name="weight"/> (255 = no sway).</summary>
        public static byte EncodeAlpha(float weight)
        {
            return (byte)Mathf.RoundToInt((1f - Mathf.Clamp01(weight)) * 255f);
        }

        /// <summary>Sway weight read back from a vertex colour alpha in 0..1, as the shader does.</summary>
        public static float DecodeAlpha(float alpha01)
        {
            return 1f - Mathf.Clamp01(alpha01);
        }

        /// <summary>Horizontal offset (m, x and z) of a vertex at world <paramref name="worldXZ"/> with
        /// <paramref name="weight"/>, at shared water time <paramref name="t"/>.</summary>
        public static Vector2 Offset(Vector2 worldXZ, float weight, float t)
        {
            float phase = Vector2.Dot(worldXZ, Direction) * PhasePerMetre;
            const float twoPi = 2f * Mathf.PI;
            float gust = 0.65f + 0.35f * Mathf.Sin(twoPi * t / GustPeriod - phase * 0.2f);
            float bend = Mathf.Sin(twoPi * t / BendPeriod - phase);
            float flutter = Mathf.Sin(twoPi * t / FlutterPeriod - phase * 1.7f + worldXZ.y * 0.9f);
            float along = MaxSway * weight * gust * (0.8f * bend + 0.2f * flutter);
            float across = MaxSway * weight * 0.25f * flutter;
            return Direction * along + new Vector2(-Direction.y, Direction.x) * across;
        }
    }
}

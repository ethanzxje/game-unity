using UnityEngine;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Layout of the <c>RowingPool</c> test lagoon (08-architecture.md "Scenes": flat-water lagoon 100 × 100 m, a
    /// current lane, buoys, a rock wall, floating crates, fixed capture cameras; 04-art-direction.md "Visual eval
    /// views" V1–V5). World units m, Y up, +Z forward; still water level at <see cref="WaterLevel"/>.
    /// Shared by the scene builder and the track builders (water: <see cref="WaterSurfaceBuilder"/>, boat:
    /// <see cref="BoatBuilder"/>) so every part agrees on where things are.
    /// </summary>
    public static class RowingPoolLayout
    {
        public const string SceneName = "RowingPool";

        /// <summary>Still water level, world Y (m).</summary>
        public const float WaterLevel = 0f;

        /// <summary>Lagoon half size (m): water and bed cover [-HalfSize, HalfSize] on X and Z.</summary>
        public const float HalfSize = 50f;

        /// <summary>Bed depth below the level in the open lagoon (m) and in the shallows ring near the edges (m).</summary>
        public const float DeepBedDepth = 4f;
        public const float ShallowBedDepth = 0.4f;

        /// <summary>Width of the shallows ring along the lagoon edges (m), sloping from deep to shallow.</summary>
        public const float ShallowsWidth = 10f;

        /// <summary>Boat start: position on the water and heading (yaw, degrees). Facing +Z down the lagoon.</summary>
        public static readonly Vector3 BoatStart = new Vector3(0f, WaterLevel, -35f);
        public const float BoatStartYaw = 0f;

        /// <summary>
        /// Current lane: flows along +X, centred on Z = <see cref="CurrentLaneZ"/>, full speed within ± CoreHalfWidth,
        /// ramping to 0 over <see cref="CurrentRampWidth"/> on each side. 07-comfort.md: speed ≤ 0.8 m/s, gradient
        /// ≤ 0.15 (m/s)/m → ramp ≥ 0.6 / 0.15 = 4 m; edge ramp ≥ 5 m → 6 m keeps both (0.1 (m/s)/m).
        /// Entry along the flow ramps over <see cref="CurrentRampWidth"/> from the lagoon edge.
        /// </summary>
        public const float CurrentLaneZ = 10f;
        public const float CurrentCoreHalfWidth = 3f;
        public const float CurrentRampWidth = 6f;
        public const float CurrentSpeed = 0.6f;

        /// <summary>Former rock wall spot (object removed 2026-12-12 for the redraw); still aims capture view V5.</summary>
        public const float RockWallFaceX = 25f;
        // Bottom at -4.5 m (below the 4 m deep bed), top 5.5 m above the water.
        public static readonly Vector3 RockWallCenter = new Vector3(RockWallFaceX + 4f, 0.5f, -22f);
        public static readonly Vector3 RockWallSize = new Vector3(8f, 10f, 16f);

        /// <summary>
        /// Landmarks (user's Quest3 models, 2026-12-12), clear of the boat start, the current lane (Z 1–19) and capture
        /// views V3–V5. Stilt house in the north-west shallows (0.4 m bed; piles end at the water level, README), dock
        /// and door (+Z of the model) turned toward the lagoon centre so the boat can row up to the dock. Sailboat
        /// moored in deep water (4 m bed, draft 1.6 m) to the north-east, broadside to V1 (~70 m ahead of the start).
        /// Origins of both models are on the water level.
        /// </summary>
        public static readonly Vector3 WoodHousePosition = new Vector3(-38f, WaterLevel, 36f);
        public const float WoodHouseYaw = 135f;
        public static readonly Vector3 ShipPosition = new Vector3(20f, WaterLevel, 30f);
        public const float ShipYaw = -70f;
        /// <summary>Seated eye height above the water (07-comfort.md).</summary>
        public const float EyeHeight = 0.9f;

        /// <summary>Sun: low (20° elevation) from the west so V4 (looking west) faces it; light points east (+X).</summary>
        public static readonly Vector3 SunEuler = new Vector3(20f, 90f, 0f);
    }
}

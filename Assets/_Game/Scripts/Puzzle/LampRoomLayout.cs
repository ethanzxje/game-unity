using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Where everything stands in the lamp room, the modeler's v4 (LampRoom_Quest3.fbx, interior Ø 4.4 m; user 2026-12-12:
    /// "use LampRoom_Quest3_v3 and redo everything to fit it", then "use v4"; 02-gameplay.md §5 "Layout"). The player stands
    /// still in front of the lens hole and does not walk (user 2026-12-12: no stick walking anywhere); every puzzle object is
    /// within arm's reach of the stand (<see cref="ReachLimit"/>):
    /// Unity metres, the lens on the axis (x = z = 0), the floor at y = 0, the door on +Z. Points are given in polar form
    /// (angle from +X toward +Z, radius from the axis) so the clearances can be tested. Plain math, no scene access.
    /// The numbers of the room itself were measured on the FBX in Blender; the import mirrors Blender X, so Blender
    /// (x, y, z) is Unity (−x, z, −y) and a Blender polar angle is Unity's plus 180°.
    /// </summary>
    public static class LampRoomLayout
    {
        /// <summary>
        /// Inner face of the sill wall, m: the wall is a 16-sided polygon of circumradius 2.2 m (the corners), so a body
        /// stays 2.16 m (the flat sides) from the axis.
        /// </summary>
        public const float WallRadius = 2.16f;

        /// <summary>Lens and pedestal column, m (the collider column is 0.80 m, the pedestal plate 0.82 m).</summary>
        public const float ColumnRadius = 0.85f;

        /// <summary>The walking body's capsule radius (SceneBuilder.BuildShore), m.</summary>
        public const float BodyRadius = 0.25f;

        /// <summary>Standing eye height above the floor (07-comfort.md, ShoreController), m.</summary>
        public const float EyeHeight = 1.6f;

        /// <summary>The model's <c>Spawn_Point</c> (Blender (0, −1.55, 0)), kept to check the model (BuildAll compares the two).</summary>
        public static readonly Vector3 ModelSpawn = new Vector3(0f, 0f, 1.55f);

        /// <summary>
        /// Where the player stands for the whole puzzle (no walking): 1.2 m from the axis on the door side, facing the lens,
        /// 0.48 m from the hole (which faces the door, <see cref="LensHoleRadius"/>), body clear of the lens column.
        /// </summary>
        public static readonly Vector3 Stand = new Vector3(0f, 0f, 1.2f);

        /// <summary>
        /// Largest horizontal distance from the stand to a puzzle object's centre, m (a standing or seated player reaches it
        /// with a lean, without a step).
        /// </summary>
        public const float ReachLimit = 0.72f;

        /// <summary>Yaw at the start (degrees): +Z of the player points at −Z, to the lens.</summary>
        public const float StandYaw = 180f;

        // Polar positions: (angle degrees, radius m, height m). Heights: the top surface of a table (centre of its top for
        // the repair table), the mirror's centre, the top of the shelf and of the display table.

        /// <summary>The door (hinge at the wall, 0.7 m wide, opens outward onto the balcony), polar angle, degrees.</summary>
        public const float DoorAngle = 90f;

        /// <summary>
        /// Repair table (matchbox, radio, logbook, oil can): at the player's right (−X side), slightly behind the stand,
        /// 0.6 × 0.5 m top (0.74 m), its front toward the lens.
        /// </summary>
        public static readonly Vector3 RepairTablePolar = new Vector3(114f, 1.53f, 0.72f);

        /// <summary>
        /// Lens table (a second repair table): at the player's left (+X side), holding the three lens pieces fanned out
        /// (<see cref="PieceHomes"/>). Same size and height as the repair table.
        /// </summary>
        public static readonly Vector3 LensTablePolar = new Vector3(66f, 1.53f, 0.72f);

        /// <summary>The repair table's top: width along the wall, depth toward the lens, m.</summary>
        public static readonly Vector2 RepairTableSize = new Vector2(0.6f, 0.5f);

        /// <summary>
        /// The window pane that lets the afternoon sun in onto the mirror: the sun comes from −X (azimuth 270°, 20° up), and
        /// the pane is centred on 202.5°, 0.86 m wide at the wall (±11.25° of the wall).
        /// </summary>
        public const float SunWindowAngle = 202.5f;

        /// <summary>Half the angular width of a window pane, degrees.</summary>
        public const float WindowHalfAngle = 11.25f;

        /// <summary>
        /// Mirror stand at the player's front right (−X, the sun side: the visible sun shaft from the west windows reaches
        /// it without crossing in front of the player), mirror centre 1.1 m, 0.49 m from the stand (was 0.66 m at
        /// 123° / r 1.08: user 2026-12-12 "cannot take the mirror" — its rim was at the end of a straight arm).
        /// </summary>
        public static readonly Vector3 MirrorStandPolar = new Vector3(114f, 1.02f, 1.1f);

        /// <summary>
        /// Largest horizontal distance from the stand to the mirror's centre, m: its rim (radius 13.5 cm, 0.3 m under the
        /// shoulder) is then taken with a bent arm, no lean.
        /// </summary>
        public const float MirrorReachLimit = 0.52f;

        /// <summary>How near the palm must be to the mirror's rim circle to take it, m (was 6 cm).</summary>
        public const float MirrorRimReach = 0.10f;

        /// <summary>
        /// The keepsake music box (after the light): on its own small stand at the player's front left, mirroring the
        /// mirror stand; top 0.85 m. (The model's shelf socket, <see cref="MusicBoxPolar"/>, is out of reach.) Radius
        /// 1.04 m (was 1.08): its pedestal plate keeps 5 cm from the lens table (world look pass 2026-12-15, WorldLayoutTests).
        /// </summary>
        public static readonly Vector3 KeepsakePolar = new Vector3(57f, 1.04f, 0.85f);

        /// <summary>
        /// The model's display table (v4: wooden, against the wall left of the door seen from the room: 1.1 m along the
        /// wall, 0.52 m deep, top 0.52 m; Blender centre (−1.139, −1.407), measured on the top planks). Height = the top
        /// surface. Its long axis is the tangent.
        /// </summary>
        public static readonly Vector3 DisplayTablePolar = new Vector3(51f, 1.81f, 0.52f);

        /// <summary>The display table's top: along the wall, depth toward the lens, m.</summary>
        public static readonly Vector2 DisplayTableSize = new Vector2(1.1f, 0.52f);

        /// <summary>
        /// The model's shelf (wall mounted, 1.2 m along the wall, 0.3 m deep, top 0.80 m; Blender centre (1.749, −1.051)).
        /// Height = the top surface.
        /// </summary>
        public static readonly Vector3 ShelfPolar = new Vector3(149f, 2.04f, 0.80f);

        /// <summary>The shelf: along the wall, depth toward the lens, m.</summary>
        public static readonly Vector2 ShelfSize = new Vector2(1.2f, 0.3f);

        // The model's MusicBox_Socket on the shelf (Blender (1.946, −0.703, 0.80) = Unity (−1.946, 0.80, 0.703)); BuildAll
        // compares the two and warns above 10 cm.
        public static readonly Vector3 MusicBoxPolar = new Vector3(160.1f, 2.069f, 0.80f);

        /// <summary>
        /// The lens' hole (v4: Ø 45 cm bull's-eye on the door side, brass seat ring; LensSlot_L/M/S at its centre on the
        /// lens surface): height above the floor, m, and distance from the lens axis, m. Measured on the FBX
        /// (Blender (0, −0.72, 1.86) = Unity (0, 1.86, 0.72) while the hole faces the door).
        /// </summary>
        public const float LensHoleHeight = 1.86f;
        public const float LensHoleRadius = 0.72f;
        public const float LensHoleDiameter = 0.45f;

        /// <summary>
        /// Where the three nested pieces (Prop_SpareLens_L, _M, _S; Ø 45 / 31 / 18 cm) lie on the display table: their
        /// pivots (the hole centre of each), as the model places them (Blender (−0.906, −1.595, 0.566) etc. mirrored).
        /// </summary>
        public static readonly Vector3[] SpareLensHomes =
        {
            new Vector3(0.906f, 0.566f, 1.595f), new Vector3(1.217f, 0.548f, 1.344f), new Vector3(1.450f, 0.537f, 1.155f),
        };

        /// <summary>Diameters of the three nested pieces L, M, S, m.</summary>
        public static readonly float[] SpareLensDiameters = { 0.45f, 0.31f, 0.18f };

        /// <summary>Pivot height of each piece above the surface it lies on (the domes), m, measured on the model's homes.</summary>
        public static readonly float[] SpareLensPivotAboveSurface = { 0.0464f, 0.028f, 0.017f };

        /// <summary>Thickness of each piece (L, M, S), m (mesh bounds).</summary>
        public static readonly float[] SpareLensThickness = { 0.07f, 0.05f, 0.05f };

        /// <summary>Offsets of the pieces along the lens table's length (+ = toward the player), m: fanned like coins, each on the one below.</summary>
        public static readonly float[] PieceOffsets = { -0.075f, 0.075f, 0f };

        /// <summary>
        /// Stack bottom-up S, M, L so each next piece can be lifted without pushing through another.
        /// </summary>
        public static Vector3[] PieceHomes => StackHomes(3);

        /// <summary>Excluded pieces in the short puzzle cannot support the active ones.</summary>
        public static Vector3[] StackHomes(int ringCount)
        {
            Vector3 top = LensTable;
            Vector3 along = TowardStandAlong(LensTablePolar);
            var homes = new Vector3[3];
            float surface = top.y + 0.02f; // the top surface is 2 cm above the layout point (the top's centre)
            for (int i = homes.Length - 1; i >= 0; i--)
            {
                homes[i] = top + along * PieceOffsets[i];
                homes[i].y = surface + SpareLensPivotAboveSurface[i];
                if (i < ringCount)
                {
                    surface += SpareLensThickness[i];
                }
            }
            return homes;
        }

        /// <summary>World position of a polar point (angle degrees from +X toward +Z, radius m, height m).</summary>
        public static Vector3 Point(Vector3 polar)
        {
            float a = polar.x * Mathf.Deg2Rad;
            return new Vector3(polar.y * Mathf.Cos(a), polar.z, polar.y * Mathf.Sin(a));
        }

        public static Vector3 RepairTable => Point(RepairTablePolar);

        public static Vector3 MirrorStand => Point(MirrorStandPolar);

        public static Vector3 DisplayTable => Point(DisplayTablePolar);

        public static Vector3 Shelf => Point(ShelfPolar);

        public static Vector3 MusicBox => Point(MusicBoxPolar);

        public static Vector3 LensTable => Point(LensTablePolar);

        public static Vector3 Keepsake => Point(KeepsakePolar);

        /// <summary>Unit vector along the length of a table at <paramref name="polar"/> (the wall tangent there), pointing toward the stand.</summary>
        public static Vector3 TowardStandAlong(Vector3 polar)
        {
            Vector3 t = Tangent(polar.x);
            Vector3 toStand = Stand - Point(polar);
            return Vector3.Dot(t, toStand) >= 0f ? t : -t;
        }

        /// <summary>Horizontal distance from the stand, m.</summary>
        public static float FromStand(Vector3 position)
        {
            float dx = position.x - Stand.x;
            float dz = position.z - Stand.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Unit vector along the wall (increasing polar angle) at <paramref name="angleDegrees"/>.</summary>
        public static Vector3 Tangent(float angleDegrees)
        {
            float a = angleDegrees * Mathf.Deg2Rad;
            return new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
        }

        /// <summary>Yaw (degrees) whose +Z points from <paramref name="position"/> to the axis (a table front facing the lens).</summary>
        public static float YawTowardAxis(Vector3 position)
        {
            return Mathf.Atan2(-position.x, -position.z) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// Yaw (degrees) that turns a music box's key shaft (its −right) toward the axis, so the player standing in the room
        /// sees the key. Matches the old seated layout: a box at (0, 0, −z) with the player at +Z has yaw 90°.
        /// </summary>
        public static float KeyFacingAxisYaw(Vector3 position)
        {
            // right = outward = (x, z) / r; right of yaw θ is (cos θ, 0, −sin θ).
            return Mathf.Atan2(-position.z, position.x) * Mathf.Rad2Deg;
        }

        /// <summary>Yaw (degrees) that turns a music box's key shaft (its −right) toward <paramref name="target"/>.</summary>
        public static float KeyFacingYaw(Vector3 position, Vector3 target)
        {
            return KeyFacingAxisYaw(position - new Vector3(target.x, 0f, target.z));
        }

        /// <summary>Distance from the axis, m.</summary>
        public static float Radius(Vector3 position) => Mathf.Sqrt(position.x * position.x + position.z * position.z);

        /// <summary>
        /// True when a body of <paramref name="clearance"/> m (radius) can stand at <paramref name="position"/>: outside
        /// the lens column and inside the wall.
        /// </summary>
        public static bool IsWalkable(Vector3 position, float clearance)
        {
            float r = Radius(position);
            return r >= ColumnRadius + clearance && r <= WallRadius - clearance;
        }

        /// <summary>Width of the walkable ring between the lens column and the wall, m.</summary>
        public static float RingWidth => WallRadius - ColumnRadius;
    }
}

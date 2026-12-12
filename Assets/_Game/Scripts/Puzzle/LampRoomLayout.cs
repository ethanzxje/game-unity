using UnityEngine;

namespace MyVrGame.Puzzle
{
    /// <summary>
    /// Where everything stands in the widened lamp room (Art/blender/lamproom_wide.py, 02-gameplay.md §5 "Layout", user
    /// 2026-12-12: widen the whole room so the player can move around it). The player stands and walks: Unity metres,
    /// the lens on the axis (x = z = 0), the floor at y = 0, the door on +Z. Points are given in polar form (angle from +X
    /// toward +Z, radius from the axis) so the clearances can be tested. Plain math, no scene access.
    /// </summary>
    public static class LampRoomLayout
    {
        /// <summary>Inner face of the glazed wall (the chord of a window is 2.96 m from the axis), m.</summary>
        public const float WallRadius = 2.96f;

        /// <summary>Lens and pedestal column, m (the collider column; the lens itself is 0.79 m).</summary>
        public const float ColumnRadius = 0.85f;

        /// <summary>The walking body's capsule radius (SceneBuilder.BuildShore), m.</summary>
        public const float BodyRadius = 0.25f;

        /// <summary>Standing eye height above the floor (07-comfort.md, ShoreController), m.</summary>
        public const float EyeHeight = 1.6f;

        /// <summary>Where the player starts: 2.3 m from the axis, between the door and the lens, facing the lens.</summary>
        public static readonly Vector3 Stand = new Vector3(0f, 0f, 2.3f);

        /// <summary>Yaw at the start (degrees): +Z of the player points at −Z, to the lens.</summary>
        public const float StandYaw = 180f;

        // Polar positions: (angle degrees, radius m, height m). Heights: the top surface of a table (centre of its top for
        // the repair table and the tray), the mirror's centre, the floor of the music box's desk.
        // Repair table (matchbox, radio, logbook, oil can): right of the first view, in front of the north-west windows.
        public static readonly Vector3 RepairTablePolar = new Vector3(220f, 2.35f, 0.72f);

        // Mirror stand at the west window: the afternoon sun comes from −X (azimuth 270°, 20° up) through the pane that
        // is centred on 180°, so the stand stands in that beam (z within the window's ±0.58 m).
        public static readonly Vector3 MirrorStandPolar = new Vector3(187f, 2.35f, 1.1f);

        // Ring tray on a leg between the door and the desk: the three loose lens panels lie on it.
        public static readonly Vector3 RingTrayPolar = new Vector3(60f, 2.1f, 0.75f);

        // The model's desk (a shelf on the wall under the window at 163°, top 0.80 m) = LampRoom_Wide.fbx MusicBox_Socket. The FBX
        // import mirrors Blender X: Blender (x, y, z) is Unity (−x, z, −y), so the desk is on the west side (BuildAll check).
        public static readonly Vector3 MusicBoxPolar = new Vector3(162.8f, 2.88f, 0.80f);

        /// <summary>World position of a polar point (angle degrees from +X toward +Z, radius m, height m).</summary>
        public static Vector3 Point(Vector3 polar)
        {
            float a = polar.x * Mathf.Deg2Rad;
            return new Vector3(polar.y * Mathf.Cos(a), polar.z, polar.y * Mathf.Sin(a));
        }

        public static Vector3 RepairTable => Point(RepairTablePolar);

        public static Vector3 MirrorStand => Point(MirrorStandPolar);

        public static Vector3 RingTray => Point(RingTrayPolar);

        public static Vector3 MusicBox => Point(MusicBoxPolar);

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

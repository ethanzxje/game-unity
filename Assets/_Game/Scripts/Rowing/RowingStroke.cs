using MyVrGame.Boat;

namespace MyVrGame.Rowing
{
    /// <summary>
    /// One scripted stroke pattern for <see cref="RowingScript"/> (02-gameplay.md "Rowing", stroke table): what each
    /// oar does, how far the handles travel, how fast the blades go through the water, how long the drive and the
    /// recovery take and how deep the blades go. The rower is force-limited like a person: the blade speed is given
    /// THROUGH THE WATER, so on a moving boat the handles move faster and a drive ends early when the handle travel
    /// is used up.
    /// </summary>
    public struct RowingStroke
    {
        /// <summary>What one oar does in a stroke.</summary>
        public enum OarAction
        {
            /// <summary>Held with the blade out of the water.</summary>
            Out = 0,

            /// <summary>Handle pushed toward the bow with the blade in: drives the boat forward.</summary>
            Push = 1,

            /// <summary>Handle pulled toward the stern with the blade in: drives the boat astern.</summary>
            Pull = 2,
        }

        public RowingStrokeKind Kind;
        public OarAction Left;
        public OarAction Right;

        /// <summary>Straight-line travel of a handle from catch to finish, m.</summary>
        public float HandleTravel;

        /// <summary>Peak speed of the blade centre through the water, m/s.</summary>
        public float BladeSpeed;

        /// <summary>Longest time the blades stay in the water, s (from rest; shorter once the boat moves).</summary>
        public float DriveTime;

        /// <summary>Time from blade out to the next catch at rest, s. Drive + recovery = the stroke period.</summary>
        public float RecoveryTime;

        /// <summary>Depth of the blade centre under the water in the drive, m (negative = held in the air).</summary>
        public float Depth;

        public float Period => DriveTime + RecoveryTime;

        /// <summary>Both oars, normal effort, 30 /min.</summary>
        public static RowingStroke Normal()
        {
            return new RowingStroke
            {
                Kind = RowingStrokeKind.Normal, Left = OarAction.Push, Right = OarAction.Push, HandleTravel = 0.55f,
                BladeSpeed = 1.3f, DriveTime = 1.0f, RecoveryTime = 1.0f, Depth = 0.2f,
            };
        }

        /// <summary>Both oars, hardest strokes, 46 /min.</summary>
        public static RowingStroke Hard()
        {
            return new RowingStroke
            {
                Kind = RowingStrokeKind.Hard, Left = OarAction.Push, Right = OarAction.Push, HandleTravel = 0.65f,
                BladeSpeed = 2.2f, DriveTime = 0.7f, RecoveryTime = 0.6f, Depth = 0.25f,
            };
        }

        /// <summary>Normal strokes with the oar on <paramref name="side"/> only, the other blade out: turns away from that side.</summary>
        public static RowingStroke OneOar(BoatSide side)
        {
            RowingStroke s = Normal();
            s.Kind = RowingStrokeKind.OneOar;
            s.Left = side == BoatSide.Left ? OarAction.Push : OarAction.Out;
            s.Right = side == BoatSide.Right ? OarAction.Push : OarAction.Out;
            return s;
        }

        /// <summary>Pivot on the spot toward <paramref name="toward"/>: push the oar on the other side, pull this one.</summary>
        public static RowingStroke Pivot(BoatSide toward)
        {
            return new RowingStroke
            {
                Kind = RowingStrokeKind.Pivot,
                Left = toward == BoatSide.Left ? OarAction.Pull : OarAction.Push,
                Right = toward == BoatSide.Right ? OarAction.Pull : OarAction.Push,
                HandleTravel = 0.45f, BladeSpeed = 1.0f, DriveTime = 1.0f, RecoveryTime = 1.0f, Depth = 0.2f,
            };
        }

        /// <summary>The stroke table's pattern for <paramref name="kind"/>; <paramref name="side"/> = the rowing oar (one-oar) or the turn direction (pivot).</summary>
        public static RowingStroke For(RowingStrokeKind kind, BoatSide side)
        {
            switch (kind)
            {
                case RowingStrokeKind.Hard: return Hard();
                case RowingStrokeKind.OneOar: return OneOar(side);
                case RowingStrokeKind.Pivot: return Pivot(side);
                default: return Normal();
            }
        }
    }
}

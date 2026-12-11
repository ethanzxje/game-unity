using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>
    /// Plain C# kinematics of an oar pinned in its oarlock (02-gameplay.md "Rowing" rule 3): the oar has two angles,
    /// sweep and lift (<see cref="OarGeometry"/>), so the handle lives on a sphere around the pin. Maps angles ↔ points
    /// in the boat frame, projects a tracked hand onto that sphere inside the limits, and gives the oar body's
    /// rotation. Oar body frame: origin at the pin, +Y along the shaft to the handle, +Z the blade normal (toward the
    /// bow at sweep 0), +X across the blade (vertical at lift 0).
    /// </summary>
    public static class OarMath
    {
        /// <summary>Unit direction pin → handle in the boat frame.</summary>
        public static Vector3 HandleDirection(float side, float sweep, float lift)
        {
            float c = Mathf.Cos(lift);
            return new Vector3(-side * c * Mathf.Cos(sweep), -Mathf.Sin(lift), c * Mathf.Sin(sweep));
        }

        /// <summary>The hand's grip point on the handle, boat frame.</summary>
        public static Vector3 HandlePoint(in OarGeometry g, float sweep, float lift)
        {
            return g.Pin + HandleDirection(g.Side, sweep, lift) * g.Inboard;
        }

        /// <summary>Point on the outboard shaft <paramref name="distance"/> m from the pin, boat frame.</summary>
        public static Vector3 OutboardPoint(in OarGeometry g, float distance, float sweep, float lift)
        {
            return g.Pin - HandleDirection(g.Side, sweep, lift) * distance;
        }

        /// <summary>
        /// Unit direction the blade moves in (boat frame, level) when the sweep grows, i.e. on a push stroke: aft at
        /// sweep 0.
        /// </summary>
        public static Vector3 BladePushDirection(float side, float sweep)
        {
            return new Vector3(-side * Mathf.Sin(sweep), 0f, -Mathf.Cos(sweep));
        }

        /// <summary>Rotation of the oar body in the boat frame.</summary>
        public static Quaternion Rotation(float side, float sweep, float lift)
        {
            Vector3 shaft = HandleDirection(side, sweep, lift);
            // Blade normal: horizontal, perpendicular to the shaft's ground track, toward the bow at sweep 0.
            Vector3 normal = new Vector3(side * Mathf.Sin(sweep), 0f, Mathf.Cos(sweep));
            return Quaternion.LookRotation(normal, shaft);
        }

        /// <summary>
        /// Sweep and lift of the oar whose handle points at <paramref name="point"/> (boat frame; any distance from
        /// the pin). False when the point is on the pin or straight above / below it, where the sweep is undefined:
        /// the outputs then keep the values passed in.
        /// </summary>
        public static bool AnglesTo(in OarGeometry g, Vector3 point, ref float sweep, ref float lift)
        {
            Vector3 d = point - g.Pin;
            if (!IsFinite(d))
            {
                return false;
            }
            // A hand outboard of the pin would flip the sweep by 180°: it counts as level with the pin.
            float inboard = Mathf.Max(0f, -g.Side * d.x);
            float horizontal = Mathf.Sqrt(inboard * inboard + d.z * d.z);
            if (horizontal < 1e-4f)
            {
                return false;
            }
            sweep = Mathf.Atan2(d.z, inboard);
            lift = Mathf.Atan2(-d.y, horizontal);
            return true;
        }

        /// <summary>True when every component is a finite number (a lost tracking pose can be NaN or infinite).</summary>
        public static bool IsFinite(Vector3 v)
        {
            return !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z)
                || float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z));
        }

        /// <summary>Angles kept inside the oar's limits.</summary>
        public static void Clamp(in OarGeometry g, ref float sweep, ref float lift)
        {
            sweep = Mathf.Clamp(sweep, g.SweepMin, g.SweepMax);
            lift = Mathf.Clamp(lift, g.LiftMin, g.LiftMax);
        }

        /// <summary>
        /// Where the handle goes for a hand at <paramref name="hand"/> (boat frame): the hand projected on the handle
        /// sphere, inside the limits narrowed by <paramref name="margin"/> rad (so the hand drive does not lean on the
        /// joint stops). <paramref name="sweep"/> / <paramref name="lift"/> come in as the last target (kept when the
        /// hand gives no direction) and go out as the new one.
        /// </summary>
        public static Vector3 HandleTarget(in OarGeometry g, Vector3 hand, float margin, ref float sweep, ref float lift)
        {
            AnglesTo(g, hand, ref sweep, ref lift);
            sweep = Mathf.Clamp(sweep, g.SweepMin + margin, g.SweepMax - margin);
            lift = Mathf.Clamp(lift, g.LiftMin + margin, g.LiftMax - margin);
            return HandlePoint(g, sweep, lift);
        }

        /// <summary>
        /// Move the angle pair toward a target by at most <paramref name="maxStep"/> rad (great-circle distance, small
        /// angle form): a hand that jumps (tracking back, far outside the limits) swings the oar at a bounded speed.
        /// </summary>
        public static void MoveTowards(ref float sweep, ref float lift, float targetSweep, float targetLift, float maxStep)
        {
            if (float.IsNaN(targetSweep) || float.IsNaN(targetLift) || float.IsInfinity(targetSweep) || float.IsInfinity(targetLift))
            {
                return;
            }
            float ds = (targetSweep - sweep) * Mathf.Cos(0.5f * (lift + targetLift));
            float dl = targetLift - lift;
            float distance = Mathf.Sqrt(ds * ds + dl * dl);
            if (distance <= maxStep || distance < 1e-7f)
            {
                sweep = targetSweep;
                lift = targetLift;
                return;
            }
            float k = maxStep / distance;
            sweep += (targetSweep - sweep) * k;
            lift += dl * k;
        }

        /// <summary>
        /// Lift that puts the blade centre <paramref name="depth"/> m under the water (negative = above it) when the
        /// pin is <paramref name="pinHeight"/> m above the water; clamped to the oar's limits.
        /// </summary>
        public static float LiftForBladeDepth(in OarGeometry g, float pinHeight, float depth)
        {
            float s = Mathf.Clamp((pinHeight + depth) / g.BladeCenter, -1f, 1f);
            return Mathf.Clamp(-Mathf.Asin(s), g.LiftMin, g.LiftMax);
        }

        /// <summary>Lift that holds the blade tip <paramref name="clearance"/> m above the water; clamped to the limits.</summary>
        public static float LiftForTipClearance(in OarGeometry g, float pinHeight, float clearance)
        {
            float s = Mathf.Clamp((pinHeight - clearance) / g.Outboard, -1f, 1f);
            return Mathf.Clamp(-Mathf.Asin(s), g.LiftMin, g.LiftMax);
        }
    }
}

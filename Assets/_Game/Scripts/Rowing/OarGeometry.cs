using UnityEngine;

namespace MyVrGame.Rowing
{
    /// <summary>
    /// One oar on its oarlock in the boat frame (02-gameplay.md "Rowing", Numbers): where the pin is, how long the oar
    /// is on each side of it, and how far it may swing and tilt. Angles in radians.
    /// Sweep = turn about the pin (boat up axis), 0 = athwartships, positive = handle toward the bow (push).
    /// Lift = tilt about the blade normal, 0 = level, positive = blade up (handle down).
    /// </summary>
    public struct OarGeometry
    {
        /// <summary>Oarlock pin in the boat frame, m.</summary>
        public Vector3 Pin;

        /// <summary>+1 = starboard oar (blade toward +X), −1 = port oar.</summary>
        public float Side;

        /// <summary>Pin → the hand's grip point on the handle, m.</summary>
        public float Inboard;

        /// <summary>Pin → blade tip, m.</summary>
        public float Outboard;

        /// <summary>Blade length along the shaft (it ends at the tip) and width, m.</summary>
        public float BladeLength;
        public float BladeWidth;

        /// <summary>Sweep limits (min ≤ 0 ≤ max), rad.</summary>
        public float SweepMin;
        public float SweepMax;

        /// <summary>Lift limits: min = blade deepest (negative), max = blade highest, rad.</summary>
        public float LiftMin;
        public float LiftMax;

        /// <summary>Pin → blade centre, m.</summary>
        public float BladeCenter => Outboard - 0.5f * BladeLength;

        /// <summary>The same oar mirrored to the other side of the boat.</summary>
        public OarGeometry Mirrored()
        {
            OarGeometry g = this;
            g.Pin.x = -Pin.x;
            g.Side = -Side;
            return g;
        }
    }
}

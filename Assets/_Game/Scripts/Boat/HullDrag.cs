using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>
    /// Coefficients of <see cref="HullForces"/>. Drag is per wetted area and per body axis (x sway, y heave, z
    /// surge): linear part N·s/m³, quadratic part N·s²/m⁴. The linear part stands in for viscous + radiation damping
    /// and gives the glide of 02-gameplay.md (coast-down bands need a nearly linear law).
    /// </summary>
    public struct HullDrag
    {
        /// <summary>Water density, kg/m³.</summary>
        public float Density;

        /// <summary>Gravity, m/s² (positive).</summary>
        public float Gravity;

        /// <summary>Linear drag per wetted area along body x (sway), y (heave), z (surge), N·s/m³.</summary>
        public Vector3 Linear;

        /// <summary>Quadratic drag per wetted area along body x, y, z, N·s²/m⁴.</summary>
        public Vector3 Quadratic;

        /// <summary>Extra linear angular damping about body x (pitch), y (yaw), z (roll), N·m·s/rad at the reference wetted area.</summary>
        public Vector3 AngularLinear;

        /// <summary>Extra quadratic angular damping about body x, y, z, N·m·s²/rad².</summary>
        public Vector3 AngularQuadratic;

        /// <summary>Wetted area at rest, m²: the angular damping scales with wetted / reference (0..1).</summary>
        public float ReferenceWettedArea;
    }
}

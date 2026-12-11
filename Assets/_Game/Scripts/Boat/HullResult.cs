using UnityEngine;

namespace MyVrGame.Boat
{
    /// <summary>Output of <see cref="HullForces.Compute"/>: total water force and torque about the centre of mass (world).</summary>
    public struct HullResult
    {
        /// <summary>Total force (buoyancy + drag), N, world.</summary>
        public Vector3 Force;

        /// <summary>Total torque about the centre of mass, N·m, world.</summary>
        public Vector3 Torque;

        /// <summary>Buoyancy part of <see cref="Force"/>, N.</summary>
        public Vector3 Buoyancy;

        /// <summary>Submerged volume, m³.</summary>
        public float SubmergedVolume;

        /// <summary>Wetted area, m².</summary>
        public float WettedArea;

        /// <summary>Depth of the deepest vertex below the local water surface, m (≤ 0 = out of the water).</summary>
        public float Draft;
    }
}

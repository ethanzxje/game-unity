using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>
    /// Everything a hull or blade sample needs about the water at one point: absolute surface height, normal and the
    /// water velocity (orbital + current). Produced by <see cref="WaterQuery.Sample"/>.
    /// </summary>
    public struct WaterPoint
    {
        /// <summary>World Y of the water surface above (x, z), m (still level + wave height).</summary>
        public float SurfaceY;

        /// <summary>Unit surface normal (world).</summary>
        public Vector3 Normal;

        /// <summary>Water velocity at the surface, m/s (world): orbital velocity + horizontal current.</summary>
        public Vector3 Velocity;

        /// <summary>Depth of a point below the surface, m (negative = above the water).</summary>
        public float DepthOf(float worldY)
        {
            return SurfaceY - worldY;
        }
    }
}

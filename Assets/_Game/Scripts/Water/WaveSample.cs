using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>
    /// Wave state at one horizontal point (x, z) and time: height relative to the still water level, surface normal and
    /// the water particle (orbital) velocity at the surface. Produced by <see cref="IWaveField.Sample"/>.
    /// </summary>
    public struct WaveSample
    {
        /// <summary>Surface height above the still level at (x, z), m (after the inverse Gerstner iterations).</summary>
        public float Height;

        /// <summary>Unit surface normal (world).</summary>
        public Vector3 Normal;

        /// <summary>Orbital velocity of the water at the surface, m/s (world).</summary>
        public Vector3 OrbitalVelocity;

        /// <summary>Flat calm water: height 0, normal up, no motion.</summary>
        public static WaveSample Calm => new WaveSample { Height = 0f, Normal = Vector3.up, OrbitalVelocity = Vector3.zero };
    }
}

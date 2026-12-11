using System;
using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>
    /// One Gerstner component as authored in a <see cref="WaveSet"/> (04-art-direction.md "Water": 3–4 components,
    /// wavelength 0.6–3 m, amplitude total ≤ 0.04 m). Speed is not authored: it follows deep-water dispersion and is
    /// quantized so the period divides <see cref="WaterTime.WrapSeconds"/> (see <see cref="WaveTerm"/>).
    /// </summary>
    [Serializable]
    public struct WaveComponent
    {
        /// <summary>Travel direction in the XZ plane, degrees: 0 = +X, 90 = +Z.</summary>
        public float directionDegrees;

        /// <summary>Wavelength, m.</summary>
        public float wavelength;

        /// <summary>Vertical amplitude, m.</summary>
        public float amplitude;

        /// <summary>Horizontal orbit radius as a fraction of the amplitude (1 = circular orbit, 0 = sine wave).</summary>
        [Range(0f, 1f)] public float steepness;

        /// <summary>Phase offset in cycles (0..1).</summary>
        [Range(0f, 1f)] public float phase;

        public WaveComponent(float directionDegrees, float wavelength, float amplitude, float steepness, float phase)
        {
            this.directionDegrees = directionDegrees;
            this.wavelength = wavelength;
            this.amplitude = amplitude;
            this.steepness = steepness;
            this.phase = phase;
        }
    }
}

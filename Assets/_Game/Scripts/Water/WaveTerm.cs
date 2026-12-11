using UnityEngine;

namespace MyVrGame.Water
{
    /// <summary>
    /// A <see cref="WaveComponent"/> resolved into the numbers both the C# <see cref="WaveSampler"/> and the water
    /// shader (<c>WaterWaves.hlsl</c>) evaluate. The shader receives exactly <see cref="PackA"/> / <see cref="PackB"/>.
    /// </summary>
    /// <remarks>
    /// Surface point for rest position p = (x, z) at water time t, with θ = 2π·frac(cycles):
    /// cycles = invLambda·(dir·p) − freq·t + phase; X = p + horizAmp·dir·cos θ; Y = amp·sin θ. frac() keeps the
    /// argument small, so float precision holds for any p and t ≤ 600 s. freq = n / 600 Hz with integer n: the period
    /// 600/n divides the water time wrap, so the animation has no jump at the wrap.
    /// </remarks>
    public struct WaveTerm
    {
        public const float TwoPi = 6.28318530718f;

        /// <summary>Gravity for the deep-water dispersion ω² = g·k, m/s².</summary>
        public const float Gravity = 9.81f;

        public float DirX;
        public float DirZ;

        /// <summary>1 / wavelength, cycles per m.</summary>
        public float InvLambda;

        /// <summary>Temporal frequency, cycles per s (integer multiple of 1/600).</summary>
        public float Freq;

        /// <summary>Vertical amplitude, m.</summary>
        public float Amp;

        /// <summary>Horizontal orbit radius, m (steepness × amplitude).</summary>
        public float HorizAmp;

        /// <summary>Phase offset, cycles.</summary>
        public float Phase;

        /// <summary>Spatial angular frequency 2π/λ, rad/m.</summary>
        public float K => TwoPi * InvLambda;

        /// <summary>Temporal angular frequency 2π·freq, rad/s.</summary>
        public float Omega => TwoPi * Freq;

        /// <summary>Period, s; divides <see cref="WaterTime.WrapSeconds"/> exactly.</summary>
        public float Period => 1f / Freq;

        /// <summary>Resolve a component: unit direction, dispersion frequency rounded to the nearest n / 600 Hz (n ≥ 1).</summary>
        public static WaveTerm From(in WaveComponent c)
        {
            float rad = c.directionDegrees * Mathf.Deg2Rad;
            float lambda = Mathf.Max(c.wavelength, 0.01f);
            float k = TwoPi / lambda;
            float freqIdeal = Mathf.Sqrt(Gravity * k) / TwoPi;
            int n = Mathf.Max(1, Mathf.RoundToInt(freqIdeal * WaterTime.WrapSeconds));
            WaveTerm t;
            t.DirX = Mathf.Cos(rad);
            t.DirZ = Mathf.Sin(rad);
            t.InvLambda = 1f / lambda;
            t.Freq = n / WaterTime.WrapSeconds;
            t.Amp = c.amplitude;
            t.HorizAmp = c.amplitude * Mathf.Clamp01(c.steepness);
            t.Phase = c.phase - Mathf.Floor(c.phase);
            return t;
        }

        /// <summary>Shader vector A: (dirX, dirZ, 1/λ, freq).</summary>
        public Vector4 PackA()
        {
            return new Vector4(DirX, DirZ, InvLambda, Freq);
        }

        /// <summary>Shader vector B: (amplitude, horizontal amplitude, phase, 0).</summary>
        public Vector4 PackB()
        {
            return new Vector4(Amp, HorizAmp, Phase, 0f);
        }
    }
}

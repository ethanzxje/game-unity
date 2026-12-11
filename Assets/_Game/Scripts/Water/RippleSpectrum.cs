using System;

namespace MyVrGame.Water
{
    /// <summary>
    /// Settings of one ripple cascade: a square, seamlessly tiling patch of small waves baked into a looping animated
    /// slope texture (Texture2DArray, one slice per frame) that the water shader interpolates between two frames.
    /// 04-art-direction.md "Water: Surface motion"; decision log 2026-12-12 (water rebuild).
    /// </summary>
    [Serializable]
    public struct RippleCascadeSpec
    {
        /// <summary>Tile size, m (world metres per texture repeat).</summary>
        public float tileSize;
        /// <summary>Shortest / longest wavelength in the cascade, m.</summary>
        public float minWavelength;
        public float maxWavelength;
        /// <summary>Number of wave components.</summary>
        public int components;
        /// <summary>Loop period of the animation, s (must divide <see cref="WaterTime.WrapSeconds"/>).</summary>
        public float loopSeconds;
        /// <summary>Frames per loop (texture slices).</summary>
        public int frames;
        /// <summary>Texels per side of one frame.</summary>
        public int texels;
        /// <summary>Wind direction in the cascade's texture frame, deg (world wind + <see cref="rotationDeg"/>).</summary>
        public float windDeg;
        /// <summary>The shader reads the cascade with its UVs rotated by this, deg (no axis-aligned repeats shared by both cascades).</summary>
        public float rotationDeg;
        /// <summary>Total mean-square slope of the cascade (sum of both axes) at full strength.</summary>
        public float meanSquareSlope;
        /// <summary>Fraction of the components travelling against the wind (0..1).</summary>
        public float againstWindFraction;
        /// <summary>Directional anisotropy a of the spreading density 1 + a cos(2 theta) (0 = isotropic).</summary>
        public float anisotropy;
        public int seed;

        /// <summary>Frames per second of the animation.</summary>
        public float FramesPerSecond => frames / loopSeconds;

        /// <summary>Memory of the array with ASTC 4x4 (1 byte per texel) and a full mip chain (x 4/3), bytes.</summary>
        public long Astc4x4Bytes => (long)texels * texels * frames * 4L / 3L;
    }

    /// <summary>
    /// Capillary-gravity wave physics of the ripple cascades (plain C#, EditMode-tested) and the two cascades of the
    /// lagoon. Dispersion omega^2 = g k + (sigma / rho) k^3 (deep water; the 3-25 cm ripples and 0.25-2 m wavelets
    /// are all far shorter than the 4 m depth). Every angular frequency is quantised to a multiple of 2 pi / T so the
    /// animation loops exactly at T, and T divides the 600 s water time wrap.
    /// </summary>
    public static class RippleSpectrum
    {
        public const double Gravity = 9.81;
        /// <summary>Surface tension of clean water, N/m.</summary>
        public const double SurfaceTension = 0.0728;
        /// <summary>Density of fresh water, kg/m^3.</summary>
        public const double Density = 998.0;

        /// <summary>
        /// Large cascade: 0.25-2 m wavelets on a 5.3 m tile, 128^2 x 96 frames looping every 6 s (dt 1/16 s, the fastest
        /// 0.4 s period gets 6.4 frames; frequency step 2 pi / 6 s keeps the 2 m waves within 10 % of their speed).
        /// Rotated 11 deg in the shader.
        /// </summary>
        public static readonly RippleCascadeSpec LagoonCascadeA = new RippleCascadeSpec
        {
            tileSize = 5.3f, minWavelength = 0.25f, maxWavelength = 2.0f, components = 48,
            loopSeconds = 6f, frames = 96, texels = 128, windDeg = 20f + 11f, rotationDeg = 11f,
            meanSquareSlope = 0.0030f, againstWindFraction = 0.15f, anisotropy = 0.4f, seed = 7,
        };

        /// <summary>
        /// Small cascade: 3-25 cm capillary-gravity ripples on a 1.37 m tile (tile ratio 3.87, not an integer), 256^2 x
        /// 48 frames looping every 1.5 s (dt 1/32 s). Rotated 48 deg in the shader, i.e. 37 deg against cascade A: the
        /// two lattices never share an axis, so no row / column of repeats lines up away from the viewer (user report
        /// 2026-12-12: "dots lined up in one vertical column").
        /// </summary>
        public static readonly RippleCascadeSpec LagoonCascadeB = new RippleCascadeSpec
        {
            tileSize = 1.37f, minWavelength = 0.03f, maxWavelength = 0.25f, components = 64,
            loopSeconds = 1.5f, frames = 48, texels = 256, windDeg = 20f + 48f, rotationDeg = 48f,
            meanSquareSlope = 0.0038f, againstWindFraction = 0.25f, anisotropy = 0.4f, seed = 13,
        };

        /// <summary>Angular frequency (rad/s) of a wave with wavenumber <paramref name="k"/> (rad/m).</summary>
        public static double AngularFrequency(double k)
        {
            return Math.Sqrt(Gravity * k + SurfaceTension / Density * k * k * k);
        }

        /// <summary>Phase speed (m/s) of a wave of <paramref name="wavelength"/> m.</summary>
        public static double PhaseSpeed(double wavelength)
        {
            double k = 2.0 * Math.PI / wavelength;
            return AngularFrequency(k) / k;
        }

        /// <summary>Nearest non-zero multiple of 2 pi / <paramref name="loopSeconds"/> (the wave then loops at that period).</summary>
        public static double QuantiseAngularFrequency(double omega, double loopSeconds)
        {
            double step = 2.0 * Math.PI / loopSeconds;
            return Math.Max(1.0, Math.Round(omega / step)) * step;
        }

        /// <summary>
        /// Fraction of a cascade's slope variance carried by waves longer than <paramref name="cutoff"/> m. The cascades
        /// spread equal slope variance per octave (equilibrium range), so this is linear in log2 of the cutoff. The
        /// shader uses the same formula to move sub-pixel variance from the normal into roughness.
        /// </summary>
        public static float ResolvedFraction(float cutoff, float minWavelength, float maxWavelength)
        {
            double l = Math.Log(Math.Max(cutoff, 1e-6), 2.0);
            double lo = Math.Log(minWavelength, 2.0);
            double hi = Math.Log(maxWavelength, 2.0);
            double f = (hi - l) / (hi - lo);
            return (float)Math.Max(0.0, Math.Min(1.0, f));
        }
    }

    /// <summary>
    /// One baked ripple cascade: integer lattice wave vectors (the tile is exactly periodic), log-uniform wavelengths,
    /// directional spreading 1 + a cos(2 theta) around the wind, power-law amplitude A ~ 1/k with a Rayleigh factor
    /// (on average equal slope variance per octave), normalised to the target mean-square slope. Height h = sum A cos(k.x - omega t + phi).
    /// No allocation after construction except the caller's bake buffers.
    /// </summary>
    public sealed class RippleCascade
    {
        private readonly RippleCascadeSpec spec;
        private readonly double[] kx;
        private readonly double[] ky;
        private readonly double[] amp;
        private readonly double[] omega;
        private readonly double[] phase;
        private readonly int[] latticeX;
        private readonly int[] latticeY;

        public RippleCascade(RippleCascadeSpec spec)
        {
            if (spec.components <= 0 || spec.tileSize <= 0f || spec.minWavelength <= 0f || spec.maxWavelength < spec.minWavelength)
            {
                throw new ArgumentException("RippleCascadeSpec invalid");
            }
            this.spec = spec;
            int n = spec.components;
            kx = new double[n];
            ky = new double[n];
            amp = new double[n];
            omega = new double[n];
            phase = new double[n];
            latticeX = new int[n];
            latticeY = new int[n];

            var rng = new Random(spec.seed);
            double wind = spec.windDeg * Math.PI / 180.0;
            double a = Math.Max(0.0, Math.Min(0.95, spec.anisotropy));
            int found = 0;
            int attempts = 0;
            while (found < n && attempts < n * 400)
            {
                attempts++;
                // Log-uniform wavelength, stratified per component so every octave is covered.
                double u = (found + rng.NextDouble()) / n;
                double lambda = spec.maxWavelength * Math.Pow(spec.minWavelength / (double)spec.maxWavelength, u);
                // Axis angle with density 1 + a cos(2 theta) on [-90, 90] deg, then the travel sign.
                double theta;
                do
                {
                    theta = (rng.NextDouble() - 0.5) * Math.PI;
                } while (rng.NextDouble() * (1.0 + a) > 1.0 + a * Math.Cos(2.0 * theta));
                if (rng.NextDouble() < spec.againstWindFraction)
                {
                    theta += Math.PI;
                }
                double mag = spec.tileSize / lambda; // cycles per tile
                int mx = (int)Math.Round(Math.Cos(wind + theta) * mag);
                int my = (int)Math.Round(Math.Sin(wind + theta) * mag);
                if (mx == 0 && my == 0)
                {
                    continue;
                }
                if (Used(mx, my, found) || Used(-mx, -my, found))
                {
                    continue; // distinct, non-opposite lattice vectors: the components stay orthogonal over the tile
                }
                double cycles = Math.Sqrt(mx * mx + my * my);
                double realLambda = spec.tileSize / cycles;
                if (realLambda < spec.minWavelength * 0.85 || realLambda > spec.maxWavelength * 1.15)
                {
                    continue;
                }
                latticeX[found] = mx;
                latticeY[found] = my;
                kx[found] = 2.0 * Math.PI * mx / spec.tileSize;
                ky[found] = 2.0 * Math.PI * my / spec.tileSize;
                double k = 2.0 * Math.PI * cycles / spec.tileSize;
                omega[found] = RippleSpectrum.QuantiseAngularFrequency(RippleSpectrum.AngularFrequency(k), spec.loopSeconds);
                phase[found] = rng.NextDouble() * 2.0 * Math.PI;
                // Power law A ~ 1/k (equal slope variance per octave with the log-uniform wavelengths) times a
                // Rayleigh-distributed factor: a broad band of uneven waves, not equal bumps of one size.
                amp[found] = Math.Sqrt(-Math.Log(1.0 - rng.NextDouble() * 0.999)) / k;
                found++;
            }
            if (found < n)
            {
                throw new InvalidOperationException($"RippleCascade: only {found} of {n} distinct lattice waves fit the band");
            }
            // Normalise: mean-square slope of sum A cos(..) over the tile = sum A^2 k^2 / 2 (orthogonal components).
            double scale = Math.Sqrt(spec.meanSquareSlope / Math.Max(RawMeanSquareSlope(), 1e-12));
            for (int i = 0; i < n; i++)
            {
                amp[i] *= scale;
            }
        }

        public RippleCascadeSpec Spec => spec;
        public int Count => amp.Length;
        public double Wavelength(int i) => 2.0 * Math.PI / Math.Sqrt(kx[i] * kx[i] + ky[i] * ky[i]);
        public double AngularFrequency(int i) => omega[i];
        public double Amplitude(int i) => amp[i];
        public double DirectionRadians(int i) => Math.Atan2(ky[i], kx[i]);

        /// <summary>Phase speed of component <paramref name="i"/> after the loop quantisation, m/s.</summary>
        public double PhaseSpeed(int i) => omega[i] / Math.Sqrt(kx[i] * kx[i] + ky[i] * ky[i]);

        /// <summary>Mean-square slope over the tile (both axes), analytic.</summary>
        public double MeanSquareSlope => RawMeanSquareSlope();

        /// <summary>Mean-square slope along the direction <paramref name="deg"/> (texture frame), analytic.</summary>
        public double MeanSquareSlopeAlong(double deg)
        {
            double c = Math.Cos(deg * Math.PI / 180.0);
            double s = Math.Sin(deg * Math.PI / 180.0);
            double sum = 0.0;
            for (int i = 0; i < amp.Length; i++)
            {
                double kd = kx[i] * c + ky[i] * s;
                sum += amp[i] * amp[i] * kd * kd * 0.5;
            }
            return sum;
        }

        /// <summary>Largest slope magnitude per axis the encoding stores (4 x the per-axis RMS; larger values clip).</summary>
        public float SlopeRange => (float)(4.0 * Math.Sqrt(spec.meanSquareSlope * 0.5));

        /// <summary>Slope (dh/dx, dh/dy) at tile position (x, y) m and time t s (double precision reference).</summary>
        public void SlopeAt(double x, double y, double t, out double sx, out double sy)
        {
            sx = 0.0;
            sy = 0.0;
            for (int i = 0; i < amp.Length; i++)
            {
                double s = Math.Sin(kx[i] * x + ky[i] * y - omega[i] * t + phase[i]);
                sx -= amp[i] * kx[i] * s;
                sy -= amp[i] * ky[i] * s;
            }
        }

        /// <summary>
        /// Bake frame <paramref name="frame"/> (t = frame * T / frames) at texel centres into <paramref name="sx"/> /
        /// <paramref name="sy"/> (texels^2 each, row-major, row = y). Separable phase tables: one complex multiply per
        /// texel and component instead of a sine.
        /// </summary>
        public void BakeFrame(int frame, float[] sx, float[] sy, double[] re, double[] im)
        {
            int r = spec.texels;
            if (sx.Length < r * r || sy.Length < r * r || re.Length < r || im.Length < r)
            {
                throw new ArgumentException("bake buffers too small");
            }
            Array.Clear(sx, 0, r * r);
            Array.Clear(sy, 0, r * r);
            double t = frame * (double)spec.loopSeconds / spec.frames;
            double texel = spec.tileSize / r;
            for (int c = 0; c < amp.Length; c++)
            {
                for (int i = 0; i < r; i++)
                {
                    double ax = kx[c] * (i + 0.5) * texel;
                    re[i] = Math.Cos(ax);
                    im[i] = Math.Sin(ax);
                }
                for (int j = 0; j < r; j++)
                {
                    double p = ky[c] * (j + 0.5) * texel - omega[c] * t + phase[c];
                    double cr = Math.Cos(p);
                    double ci = Math.Sin(p);
                    float gx = (float)(-amp[c] * kx[c]);
                    float gy = (float)(-amp[c] * ky[c]);
                    int row = j * r;
                    for (int i = 0; i < r; i++)
                    {
                        // sin(a + b) = sin a cos b + cos a sin b
                        float s = (float)(im[i] * cr + re[i] * ci);
                        sx[row + i] += gx * s;
                        sy[row + i] += gy * s;
                    }
                }
            }
        }

        private double RawMeanSquareSlope()
        {
            double sum = 0.0;
            for (int i = 0; i < amp.Length; i++)
            {
                sum += amp[i] * amp[i] * (kx[i] * kx[i] + ky[i] * ky[i]) * 0.5;
            }
            return sum;
        }

        private bool Used(int mx, int my, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (latticeX[i] == mx && latticeY[i] == my)
                {
                    return true;
                }
            }
            return false;
        }
    }
}

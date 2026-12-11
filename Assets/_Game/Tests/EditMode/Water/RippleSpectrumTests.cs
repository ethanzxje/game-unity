using System;
using NUnit.Framework;

namespace MyVrGame.Water.Tests
{
    // 04-art-direction.md "Water: Surface motion" (decision log 2026-12-12, water rebuild): ripples move with the real
    // capillary-gravity dispersion, loop exactly within the 600 s water time wrap, tile seamlessly and carry the
    // Cox-Munk light-wind slope statistics.
    public sealed class RippleSpectrumTests
    {
        private static readonly RippleCascadeSpec[] Specs = { RippleSpectrum.LagoonCascadeA, RippleSpectrum.LagoonCascadeB };

        [Test]
        public void PhaseSpeed_MatchesCapillaryGravityDispersion()
        {
            Assert.AreEqual(0.30, RippleSpectrum.PhaseSpeed(0.05), 0.01, "5 cm");
            Assert.AreEqual(0.56, RippleSpectrum.PhaseSpeed(0.20), 0.01, "20 cm");
            Assert.AreEqual(1.25, RippleSpectrum.PhaseSpeed(1.0), 0.01, "1 m");
        }

        [Test]
        public void PhaseSpeed_HasTheCapillaryMinimumNear17Cm()
        {
            // Minimum phase speed ~0.23 m/s at lambda ~1.7 cm: the ripples' speeds do not just grow with size.
            Assert.Less(RippleSpectrum.PhaseSpeed(0.017), RippleSpectrum.PhaseSpeed(0.005));
            Assert.Less(RippleSpectrum.PhaseSpeed(0.017), RippleSpectrum.PhaseSpeed(0.05));
            Assert.AreEqual(0.23, RippleSpectrum.PhaseSpeed(0.017), 0.01);
        }

        [Test]
        public void CascadeLoops_DivideTheWaterTimeWrap()
        {
            foreach (RippleCascadeSpec s in Specs)
            {
                double n = WaterTime.WrapSeconds / s.loopSeconds;
                Assert.AreEqual(Math.Round(n), n, 1e-6, "loop divides 600 s");
                Assert.Greater(s.frames, 0);
            }
        }

        [Test]
        public void Components_AreQuantisedToTheLoop_AndCloseToPhysicalSpeed()
        {
            foreach (RippleCascadeSpec s in Specs)
            {
                var c = new RippleCascade(s);
                Assert.AreEqual(s.components, c.Count);
                for (int i = 0; i < c.Count; i++)
                {
                    double cycles = c.AngularFrequency(i) * s.loopSeconds / (2.0 * Math.PI);
                    Assert.AreEqual(Math.Round(cycles), cycles, 1e-6, "omega multiple of 2 pi / T");
                    double physical = RippleSpectrum.PhaseSpeed(c.Wavelength(i));
                    Assert.AreEqual(physical, c.PhaseSpeed(i), physical * 0.15, "quantised phase speed within 15 %");
                    Assert.That(c.Wavelength(i), Is.InRange(s.minWavelength * 0.85, s.maxWavelength * 1.15));
                }
            }
        }

        [Test]
        public void Bake_FrameAtLoopEnd_EqualsFrameZero()
        {
            RippleCascadeSpec s = RippleSpectrum.LagoonCascadeA;
            var c = new RippleCascade(s);
            int n = s.texels * s.texels;
            float[] ax = new float[n], ay = new float[n], bx = new float[n], by = new float[n];
            double[] re = new double[s.texels], im = new double[s.texels];
            c.BakeFrame(0, ax, ay, re, im);
            c.BakeFrame(s.frames, bx, by, re, im);
            for (int i = 0; i < n; i += 37)
            {
                Assert.AreEqual(ax[i], bx[i], 1e-4f);
                Assert.AreEqual(ay[i], by[i], 1e-4f);
            }
        }

        [Test]
        public void SlopeAt_TileIsSeamless()
        {
            foreach (RippleCascadeSpec s in Specs)
            {
                var c = new RippleCascade(s);
                for (int k = 0; k < 8; k++)
                {
                    double x = 0.13 * k, y = 0.29 * k, t = 0.7 * k;
                    c.SlopeAt(x, y, t, out double sx0, out double sy0);
                    c.SlopeAt(x + s.tileSize, y, t, out double sx1, out double sy1);
                    c.SlopeAt(x, y + s.tileSize, t, out double sx2, out double sy2);
                    Assert.AreEqual(sx0, sx1, 1e-6);
                    Assert.AreEqual(sy0, sy1, 1e-6);
                    Assert.AreEqual(sx0, sx2, 1e-6);
                    Assert.AreEqual(sy0, sy2, 1e-6);
                }
            }
        }

        [Test]
        public void Bake_SlopeRms_MatchesTheTarget()
        {
            foreach (RippleCascadeSpec s in Specs)
            {
                var c = new RippleCascade(s);
                int n = s.texels * s.texels;
                float[] sx = new float[n], sy = new float[n];
                c.BakeFrame(3, sx, sy, new double[s.texels], new double[s.texels]);
                double sum = 0.0;
                for (int i = 0; i < n; i++)
                {
                    sum += sx[i] * sx[i] + sy[i] * sy[i];
                }
                Assert.AreEqual(s.meanSquareSlope, sum / n, s.meanSquareSlope * 0.03, "baked mean-square slope");
                Assert.AreEqual(s.meanSquareSlope, c.MeanSquareSlope, s.meanSquareSlope * 1e-4);
            }
        }

        [Test]
        public void Slopes_AreSlightlyLargerAlongTheWind()
        {
            // Cox-Munk at 1-2 m/s: up-/crosswind mean-square slopes differ only a little.
            double along = 0.0, across = 0.0;
            foreach (RippleCascadeSpec s in Specs)
            {
                var c = new RippleCascade(s);
                along += c.MeanSquareSlopeAlong(s.windDeg);
                across += c.MeanSquareSlopeAlong(s.windDeg + 90.0);
            }
            Assert.Greater(along / across, 1.0, "upwind > crosswind");
            Assert.Less(along / across, 2.0, "only slightly");
        }

        [Test]
        public void Cascades_AreNotAxisAlignedMultiples()
        {
            // User report 2026-12-12 (V2_OverSide): speckles lined up in columns. The two lattices must not share axes
            // or integer tile ratios.
            RippleCascadeSpec a = RippleSpectrum.LagoonCascadeA, b = RippleSpectrum.LagoonCascadeB;
            double ratio = a.tileSize / b.tileSize;
            Assert.Greater(Math.Abs(ratio - Math.Round(ratio)), 0.1, "tile ratio not an integer");
            double rel = Math.Abs(b.rotationDeg - a.rotationDeg) % 90.0;
            Assert.That(rel, Is.InRange(20.0, 70.0), "cascades rotated against each other by a non-trivial angle");
            Assert.AreNotEqual(0.0, a.rotationDeg % 90.0, "cascade A not axis-aligned in the world");
            Assert.AreNotEqual(0.0, b.rotationDeg % 90.0, "cascade B not axis-aligned in the world");
        }

        [Test]
        public void Cascades_ResolveTheirShortestWaves_AndStayInMemoryBudget()
        {
            long bytes = 0;
            foreach (RippleCascadeSpec s in Specs)
            {
                float texel = s.tileSize / s.texels;
                Assert.GreaterOrEqual(s.minWavelength / texel, 4f, "shortest wave >= 4 texels");
                // The fastest component gets >= 3.5 frames per period (two-frame interpolation stays smooth).
                double period = 2.0 * Math.PI / RippleSpectrum.AngularFrequency(2.0 * Math.PI / s.minWavelength);
                Assert.GreaterOrEqual(period * s.FramesPerSecond, 3.5);
                bytes += s.Astc4x4Bytes;
            }
            Assert.LessOrEqual(bytes, 8L * 1024 * 1024, "both arrays <= 8 MB (ASTC 4x4 with mips)");
        }

        [Test]
        public void ResolvedFraction_IsOneBelowTheBand_AndZeroAboveIt()
        {
            Assert.AreEqual(1f, RippleSpectrum.ResolvedFraction(0.01f, 0.03f, 0.25f), 1e-6f);
            Assert.AreEqual(0f, RippleSpectrum.ResolvedFraction(0.5f, 0.03f, 0.25f), 1e-6f);
            float mid = RippleSpectrum.ResolvedFraction(0.0866f, 0.03f, 0.25f); // geometric middle of the band
            Assert.AreEqual(0.5f, mid, 0.01f);
        }

        [Test]
        public void ResolvedFraction_TracksTheBakedComponents()
        {
            RippleCascadeSpec s = RippleSpectrum.LagoonCascadeB;
            var c = new RippleCascade(s);
            foreach (float cut in new[] { 0.05f, 0.09f, 0.15f })
            {
                double longer = 0.0;
                for (int i = 0; i < c.Count; i++)
                {
                    if (c.Wavelength(i) > cut)
                    {
                        double k = 2.0 * Math.PI / c.Wavelength(i);
                        longer += c.Amplitude(i) * c.Amplitude(i) * k * k * 0.5;
                    }
                }
                Assert.AreEqual(RippleSpectrum.ResolvedFraction(cut, s.minWavelength, s.maxWavelength),
                    longer / c.MeanSquareSlope, 0.2, "analytic resolved fraction vs components at " + cut + " m");
            }
        }
    }
}

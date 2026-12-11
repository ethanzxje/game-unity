using MyVrGame.Water;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Water.Tests
{
    // 04-art-direction.md "Water": 3-4 components, wavelength 0.6-3 m, amplitude <= 0.04 m, every period divides the
    // 600 s water time wrap, 2 inverse iterations.
    public sealed class WaveSamplerTests
    {
        private static readonly WaveComponent[] Lagoon =
        {
            new WaveComponent(20f, 3.0f, 0.005f, 1f, 0.00f),
            new WaveComponent(-35f, 1.9f, 0.004f, 1f, 0.31f),
            new WaveComponent(75f, 1.1f, 0.008f, 1f, 0.62f),
            new WaveComponent(130f, 0.7f, 0.005f, 1f, 0.17f),
        };

        private WaveSet set;

        [SetUp]
        public void SetUp()
        {
            set = ScriptableObject.CreateInstance<WaveSet>();
            set.Configure(Lagoon);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(set);
        }

        [Test]
        public void Validate_LagoonSet_MeetsDesignNumbers()
        {
            Assert.AreEqual(string.Empty, set.Validate());
            Assert.LessOrEqual(set.TotalAmplitude, 0.04f);
        }

        [Test]
        public void Validate_TooMuchAmplitude_IsReported()
        {
            var big = new[]
            {
                new WaveComponent(0f, 2f, 0.03f, 1f, 0f), new WaveComponent(50f, 1.5f, 0.03f, 1f, 0f),
                new WaveComponent(90f, 1f, 0.03f, 1f, 0f),
            };
            set.Configure(big);
            StringAssert.Contains("amplitude", set.Validate());
        }

        [Test]
        public void Resolve_EveryPeriod_DividesTheWaterTimeWrapExactly()
        {
            var terms = new WaveTerm[WaveSet.MaxComponents];
            int n = set.Resolve(terms);
            Assert.AreEqual(4, n);
            for (int i = 0; i < n; i++)
            {
                float cycles = terms[i].Freq * WaterTime.WrapSeconds;
                Assert.AreEqual(Mathf.Round(cycles), cycles, 1e-3f, $"term {i}: {cycles} cycles in one wrap");
                Assert.GreaterOrEqual(Mathf.RoundToInt(cycles), 1);
            }
        }

        [Test]
        public void Resolve_Frequency_FollowsDeepWaterDispersionWithinQuantization()
        {
            var terms = new WaveTerm[WaveSet.MaxComponents];
            set.Resolve(terms);
            for (int i = 0; i < set.Count; i++)
            {
                float ideal = Mathf.Sqrt(WaveTerm.Gravity * terms[i].K) / WaveTerm.TwoPi;
                Assert.AreEqual(ideal, terms[i].Freq, 0.5f / WaterTime.WrapSeconds + 1e-6f);
            }
        }

        [Test]
        public void Sample_AtWrap_EqualsTimeZero()
        {
            var s = new WaveSampler(set);
            for (int i = 0; i < 20; i++)
            {
                float x = -9f + i * 0.93f;
                float z = 4f - i * 0.71f;
                s.Sample(x, z, 0f, out WaveSample a);
                s.Sample(x, z, WaterTime.WrapSeconds, out WaveSample b);
                Assert.AreEqual(a.Height, b.Height, 1e-3f, "height jumps at the wrap");
            }
        }

        [Test]
        public void Sample_AnyPoint_HeightWithinTotalAmplitudeAndNormalUnit()
        {
            var s = new WaveSampler(set);
            float max = 0f;
            for (int i = 0; i < 400; i++)
            {
                s.Sample(i * 0.37f - 70f, i * 0.11f, i * 1.3f, out WaveSample w);
                max = Mathf.Max(max, Mathf.Abs(w.Height));
                Assert.AreEqual(1f, w.Normal.magnitude, 1e-4f);
                Assert.Greater(w.Normal.y, 0.9f, "calm lagoon: the surface stays nearly flat");
            }
            Assert.LessOrEqual(max, set.TotalAmplitude + 1e-4f);
            Assert.Greater(max, 0.01f, "the waves are not flat");
        }

        [Test]
        public void Sample_InverseIterations_LandOnTheRequestedWorldPoint()
        {
            var s = new WaveSampler(set);
            for (int i = 0; i < 200; i++)
            {
                float x = -12f + i * 0.123f;
                float z = 9f - i * 0.077f;
                float t = i * 2.9f;
                s.Sample(x, z, t, out WaveSample w);
                // Recover the rest point exactly (many iterations) and compare heights.
                float px = x;
                float pz = z;
                for (int k = 0; k < 40; k++)
                {
                    s.Displacement(px, pz, t, out float dx, out float dz);
                    px = x - dx;
                    pz = z - dz;
                }
                s.SampleRest(px, pz, t, out WaveSample exact);
                Assert.AreEqual(exact.Height, w.Height, 0.0005f, "2 iterations vs converged, m");
            }
        }

        [Test]
        public void Sample_OrbitalVelocity_MatchesTheTimeDerivativeOfTheSurfacePoint()
        {
            var s = new WaveSampler(set);
            const float dt = 0.002f;
            for (int i = 0; i < 50; i++)
            {
                float px = -5f + i * 0.2f;
                float pz = 3f - i * 0.13f;
                float t = 1f + i * 0.05f; // small t: the central difference is not buried in float rounding of the phase
                s.SampleRest(px, pz, t, out WaveSample w);
                s.SampleRest(px, pz, t + dt, out WaveSample w2);
                s.SampleRest(px, pz, t - dt, out WaveSample w0);
                s.Displacement(px, pz, t + dt, out float dx2, out float dz2);
                s.Displacement(px, pz, t - dt, out float dx0, out float dz0);
                Assert.AreEqual((w2.Height - w0.Height) / (2f * dt), w.OrbitalVelocity.y, 2e-4f);
                Assert.AreEqual((dx2 - dx0) / (2f * dt), w.OrbitalVelocity.x, 2e-4f);
                Assert.AreEqual((dz2 - dz0) / (2f * dt), w.OrbitalVelocity.z, 2e-4f);
            }
        }

        [Test]
        public void Sample_SameInputs_AreDeterministic()
        {
            var a = new WaveSampler(set);
            var b = new WaveSampler(set);
            a.Sample(3.3f, -2.2f, 123.4f, out WaveSample wa);
            b.Sample(3.3f, -2.2f, 123.4f, out WaveSample wb);
            Assert.AreEqual(wa.Height, wb.Height);
            Assert.AreEqual(wa.Normal, wb.Normal);
        }
    }
}

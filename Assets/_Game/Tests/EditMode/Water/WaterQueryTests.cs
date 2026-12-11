using MyVrGame.Water;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Water.Tests
{
    // 08-architecture.md "Water": hull and blades read one water (level + waves + current).
    // 04-art-direction.md "Water": shared water time wrapped at 600 s.
    public sealed class WaterQueryTests
    {
        private sealed class FixedWaves : IWaveField
        {
            public void Sample(float x, float z, float t, out WaveSample sample)
            {
                sample.Height = 0.03f;
                sample.Normal = Vector3.up;
                sample.OrbitalVelocity = new Vector3(0.1f, 0.02f, -0.05f);
            }
        }

        private sealed class FixedCurrent : ICurrentField
        {
            public Vector2 VelocityAt(float x, float z)
            {
                return new Vector2(0.5f, 0.2f);
            }
        }

        [Test]
        public void Sample_Flat_ReturnsLevelUpAndStill()
        {
            WaterQuery.Flat(1.5f).Sample(3f, -2f, 10f, out WaterPoint p);
            Assert.AreEqual(1.5f, p.SurfaceY, 1e-6f);
            Assert.AreEqual(Vector3.up, p.Normal);
            Assert.AreEqual(Vector3.zero, p.Velocity);
        }

        [Test]
        public void Sample_WavesLevelAndCurrent_AddsThem()
        {
            var q = new WaterQuery(new FixedWaves(), new ConstantWaterLevel(2f), new FixedCurrent());
            q.Sample(0f, 0f, 0f, out WaterPoint p);
            Assert.AreEqual(2.03f, p.SurfaceY, 1e-5f);
            Assert.AreEqual(0.6f, p.Velocity.x, 1e-5f);
            Assert.AreEqual(0.02f, p.Velocity.y, 1e-5f);
            Assert.AreEqual(0.15f, p.Velocity.z, 1e-5f);
        }

        [Test]
        public void Constructor_NoLevel_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(() => new WaterQuery(new FixedWaves(), null, null));
        }

        [Test]
        public void DepthOf_PointBelowSurface_IsPositive()
        {
            var p = new WaterPoint { SurfaceY = 1f };
            Assert.AreEqual(0.25f, p.DepthOf(0.75f), 1e-6f);
            Assert.AreEqual(-0.5f, p.DepthOf(1.5f), 1e-6f);
        }

        [Test]
        public void Wrap_TimeBeyondPeriod_WrapsInto0To600()
        {
            Assert.AreEqual(5f, WaterTime.Wrap(605d), 1e-4f);
            Assert.AreEqual(595f, WaterTime.Wrap(-5d), 1e-4f);
            Assert.AreEqual(100f, WaterTime.Wrap(3600d * 24d + 100d), 1e-3f);
        }
    }
}

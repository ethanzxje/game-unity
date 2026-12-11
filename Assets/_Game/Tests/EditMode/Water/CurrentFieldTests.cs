using MyVrGame.Water;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Water.Tests
{
    // 07-comfort.md "Currents": speed <= 0.8 m/s, gradient across the flow <= 0.15 (m/s)/m, edge ramp 0 -> full >= 5 m,
    // no speed step on entry. RowingPool lane values from RowingPoolLayout (CurrentLane*): z = 10, core +-3 m,
    // 6 m ramps, 0.6 m/s, entry from the lagoon edge x = -50.
    public sealed class CurrentFieldTests
    {
        private const float LaneZ = 10f;
        private const float Core = 3f;
        private const float Ramp = 6f;
        private const float Speed = 0.6f;
        private const float Half = 50f;

        private static CurrentField Lane()
        {
            return new CurrentField(LaneZ, Core, Ramp, Speed, -Half, Half);
        }

        [Test]
        public void VelocityAt_AnywhereInTheLagoon_StaysWithinTheSpeedLimit()
        {
            CurrentField f = Lane();
            float max = 0f;
            for (float x = -60f; x <= 60f; x += 0.5f)
            {
                for (float z = -60f; z <= 60f; z += 0.5f)
                {
                    Vector2 v = f.VelocityAt(x, z);
                    max = Mathf.Max(max, v.magnitude);
                }
            }
            Assert.LessOrEqual(max, 0.8f);
            Assert.AreEqual(Speed, max, 1e-5f, "the lane reaches its design speed");
        }

        [Test]
        public void VelocityAt_LaneCore_FlowsAlongPlusX()
        {
            Vector2 v = Lane().VelocityAt(0f, LaneZ);
            Assert.AreEqual(Speed, v.x, 1e-5f);
            Assert.AreEqual(0f, v.y, 1e-6f);
        }

        [Test]
        public void VelocityAt_OutsideTheLane_IsStill()
        {
            CurrentField f = Lane();
            Assert.AreEqual(0f, f.VelocityAt(0f, LaneZ + Core + Ramp + 0.01f).magnitude, 1e-6f);
            Assert.AreEqual(0f, f.VelocityAt(0f, -30f).magnitude, 1e-6f);
            Assert.AreEqual(0f, f.VelocityAt(0f, 40f).magnitude, 1e-6f);
        }

        [Test]
        public void VelocityAt_GradientAcrossAndAlong_StaysBelowLimit()
        {
            CurrentField f = Lane();
            const float h = 0.05f;
            float maxAcross = 0f;
            float maxAlong = 0f;
            float maxNorm = 0f;
            for (float x = -55f; x <= 55f; x += 0.25f)
            {
                for (float z = -5f; z <= 25f; z += 0.25f)
                {
                    float gz = (f.VelocityAt(x, z + h).x - f.VelocityAt(x, z - h).x) / (2f * h);
                    float gx = (f.VelocityAt(x + h, z).x - f.VelocityAt(x - h, z).x) / (2f * h);
                    maxAcross = Mathf.Max(maxAcross, Mathf.Abs(gz));
                    maxAlong = Mathf.Max(maxAlong, Mathf.Abs(gx));
                    maxNorm = Mathf.Max(maxNorm, Mathf.Sqrt(gx * gx + gz * gz));
                }
            }
            Assert.LessOrEqual(maxAcross, 0.15f, "across the flow");
            Assert.LessOrEqual(maxAlong, 0.15f, "along the flow");
            Assert.LessOrEqual(maxNorm, 0.15f, "gradient magnitude");
        }

        [Test]
        public void VelocityAt_Ramps_AreAtLeastFiveMetersWide()
        {
            Assert.GreaterOrEqual(Ramp, 5f);
            CurrentField f = Lane();
            // across: 0 at the outer edge, full at the core edge, 6 m apart
            Assert.AreEqual(0f, f.VelocityAt(0f, LaneZ + Core + Ramp).x, 1e-6f);
            Assert.AreEqual(Speed, f.VelocityAt(0f, LaneZ + Core).x, 1e-6f);
            // along: entry from the lagoon edge
            Assert.AreEqual(0f, f.VelocityAt(-Half, LaneZ).x, 1e-6f);
            Assert.AreEqual(Speed, f.VelocityAt(-Half + Ramp, LaneZ).x, 1e-6f);
        }

        [Test]
        public void VelocityAt_AlongTheLaneEntry_HasNoStep()
        {
            CurrentField f = Lane();
            float prev = f.VelocityAt(-Half - 1f, LaneZ).x;
            float maxStep = 0f;
            for (float x = -Half - 1f + 0.01f; x <= -Half + 10f; x += 0.01f)
            {
                float v = f.VelocityAt(x, LaneZ).x;
                maxStep = Mathf.Max(maxStep, Mathf.Abs(v - prev));
                prev = v;
            }
            Assert.LessOrEqual(maxStep, 0.15f * 0.01f + 1e-5f, "speed change per 1 cm of travel");
        }

        [Test]
        public void VelocityAt_IsConstantInTime_AndPure()
        {
            CurrentField f = Lane();
            Assert.AreEqual(f.VelocityAt(3.3f, 11.1f), f.VelocityAt(3.3f, 11.1f));
        }
    }
}

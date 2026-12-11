using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Environment.Tests
{
    // vr-environment "Time of day": the preset blender returns the endpoints exactly, never NaN, colors in linear space.
    public sealed class EnvironmentStateTests
    {
        private static EnvironmentState A() => new EnvironmentState
        {
            SunElevation = 6f, SunAzimuth = 350f, SunLightColor = new Color(1f, 0.5f, 0.25f, 1f), SunIntensity = 0.7f,
            SkyTop = Color.black, SkyHorizon = new Color(0.9f, 0.8f, 0.7f, 1f), FogStart = 8f, FogEnd = 60f, Stars = 0f,
            CloudCoverage = 0.6f,
        };

        private static EnvironmentState B() => new EnvironmentState
        {
            SunElevation = 38f, SunAzimuth = 10f, SunLightColor = new Color(0.5f, 1f, 0.75f, 1f), SunIntensity = 1.25f,
            SkyTop = Color.white, SkyHorizon = new Color(0.2f, 0.3f, 0.4f, 1f), FogStart = 40f, FogEnd = 250f, Stars = 1f,
            CloudCoverage = 0.4f,
        };

        [Test]
        public void Lerp_AtZero_ReturnsTheFirstPresetExactly()
        {
            EnvironmentState s = EnvironmentState.Lerp(A(), B(), 0f);
            Assert.AreEqual(A(), s);
        }

        [Test]
        public void Lerp_AtOne_ReturnsTheSecondPresetExactly()
        {
            EnvironmentState s = EnvironmentState.Lerp(A(), B(), 1f);
            Assert.AreEqual(B(), s);
        }

        [Test]
        public void Lerp_OutOfRangeOrNaN_IsClampedToAnEndpoint()
        {
            Assert.AreEqual(A(), EnvironmentState.Lerp(A(), B(), -2f));
            Assert.AreEqual(B(), EnvironmentState.Lerp(A(), B(), 7f));
            Assert.AreEqual(A(), EnvironmentState.Lerp(A(), B(), float.NaN));
        }

        [Test]
        public void Lerp_Azimuth_TakesTheShorterArcAcrossNorth()
        {
            EnvironmentState s = EnvironmentState.Lerp(A(), B(), 0.5f);
            float az = Mathf.DeltaAngle(0f, s.SunAzimuth);
            Assert.AreEqual(0f, az, 1e-3f);
        }

        [Test]
        public void Lerp_Colors_BlendInLinearSpace()
        {
            EnvironmentState s = EnvironmentState.Lerp(A(), B(), 0.5f);
            // Black ↔ white: the linear midpoint is 0.5 linear = ~0.735 sRGB (a gamma-space lerp would give 0.5).
            Assert.AreEqual(Mathf.LinearToGammaSpace(0.5f), s.SkyTop.r, 1e-3f);
        }

        [Test]
        public void Lerp_Midpoint_HasNoNaN_AndScalarsAreHalfway()
        {
            EnvironmentState s = EnvironmentState.Lerp(A(), B(), 0.5f);
            Assert.AreEqual(22f, s.SunElevation, 1e-4f);
            Assert.AreEqual(0.975f, s.SunIntensity, 1e-4f);
            Assert.AreEqual(155f, s.FogEnd, 1e-3f);
            Assert.AreEqual(0.5f, s.Stars, 1e-4f);
            Assert.IsFalse(float.IsNaN(s.SunLightColor.r) || float.IsNaN(s.SkyHorizon.g) || float.IsNaN(s.SunAzimuth));
        }

        [Test]
        public void FogColor_IsTheHorizonColor()
        {
            // 04-art-direction.md "Mist": fog color matches the sky's horizon color per preset.
            EnvironmentState s = A();
            Assert.AreEqual(s.SkyHorizon, s.FogColor);
        }
    }
}

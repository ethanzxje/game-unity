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
        public void Lerp_CloudPhoto_SwitchesAtTheMiddle_NotBlended()
        {
            // One shader variant per cloud kind (SkyGradient _CLOUDS_PHOTO): a blend cannot mix them.
            var a = new EnvironmentState { CloudPhoto = 0f, CloudExposure = 1f };
            var b = new EnvironmentState { CloudPhoto = 1f, CloudExposure = 0.5f };
            Assert.AreEqual(0f, EnvironmentState.Lerp(a, b, 0.49f).CloudPhoto);
            Assert.AreEqual(1f, EnvironmentState.Lerp(a, b, 0.5f).CloudPhoto);
            Assert.AreEqual(0.75f, EnvironmentState.Lerp(a, b, 0.5f).CloudExposure, 1e-5f);
        }

        [Test]
        public void Lerp_WhatBelongsToOneHdri_SwitchesAtTheMiddle_WithIt()
        {
            // RowingGame looks (user request 2026-12-12): drift speed, the clearing over the HDRI's painted sun and the
            // star dome / moon meshes belong to one cloud sky; a blended drift speed would spin the layer.
            var a = new EnvironmentState { CloudSpeed = 0.03f, StarDome = 0f, MoonDisc = 0f };
            var b = new EnvironmentState
            {
                CloudSpeed = 0.35f, CloudHideDir = new Vector3(0f, 0.831f, -0.556f), CloudHideRadius = 5f,
                CloudHideFill = new Vector3(0f, 0.01f, 0.035f), StarDome = 1f, MoonDisc = 1f,
            };
            EnvironmentState before = EnvironmentState.Lerp(a, b, 0.49f);
            EnvironmentState after = EnvironmentState.Lerp(a, b, 0.5f);
            Assert.AreEqual(0.03f, before.CloudSpeed);
            Assert.AreEqual(Vector3.zero, before.CloudHideDir);
            Assert.IsFalse(before.ShowsStarDome || before.ShowsMoonDisc);
            Assert.AreEqual(0.35f, after.CloudSpeed);
            Assert.AreEqual(b.CloudHideDir, after.CloudHideDir);
            Assert.AreEqual(5f, after.CloudHideRadius);
            Assert.AreEqual(b.CloudHideFill, after.CloudHideFill);
            Assert.IsTrue(after.ShowsStarDome && after.ShowsMoonDisc);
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

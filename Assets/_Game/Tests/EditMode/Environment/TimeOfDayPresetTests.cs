using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.Environment.Tests
{
    // 04-art-direction.md "Mood per time of day" (Dawn / Morning / Afternoon / Dusk → night) and "Lighting"; the built
    // preset assets in Data/Environment (TimeOfDayBuilder).
    public sealed class TimeOfDayPresetTests
    {
        private static TimeOfDayPreset Load(string name)
        {
            var p = AssetDatabase.LoadAssetAtPath<TimeOfDayPreset>("Assets/_Game/Data/Environment/TOD_" + name + ".asset");
            Assert.IsNotNull(p, name + " preset missing (run the scene builder)");
            return p;
        }

        [TestCase("Dawn", 60f)]
        [TestCase("Morning", 250f)]
        [TestCase("Afternoon", 400f)]
        [TestCase("Night", 150f)]
        public void FogEnd_MatchesTheArtBible(string name, float fogEnd)
        {
            EnvironmentState s = Load(name).Values;
            Assert.AreEqual(fogEnd, s.FogEnd, 0.01f);
            Assert.Less(s.FogStart, s.FogEnd);
            Assert.GreaterOrEqual(s.FogStart, 0f);
        }

        [Test]
        public void SunElevation_FollowsTheMoods_LowAtDawnAndAfternoon_MidInTheMorning()
        {
            float dawn = Load("Dawn").Values.SunElevation;
            float morning = Load("Morning").Values.SunElevation;
            float afternoon = Load("Afternoon").Values.SunElevation;
            Assert.That(dawn, Is.InRange(0f, 12f), "dawn: low sun");
            Assert.That(afternoon, Is.InRange(8f, 25f), "afternoon: low warm sun, long shadows");
            Assert.That(morning, Is.InRange(25f, 55f), "morning: mid sun");
        }

        [TestCase("Dawn")]
        [TestCase("Morning")]
        [TestCase("Afternoon")]
        [TestCase("Night")]
        public void Lighting_StaysInTheLdrRange_AndTheSunIsAboveTheHorizon(string name)
        {
            // 09-performance.md: HDR off on Quest, no tonemapper → light ≤ 1.3 so lit colors do not clip flat.
            EnvironmentState s = Load(name).Values;
            Assert.That(s.SunIntensity, Is.InRange(0.05f, 1.3f));
            Assert.Greater(s.SunElevation, 0f, "a light below the horizon would light the scene from below");
            Assert.That(s.CloudCoverage, Is.InRange(0f, 1f));
        }

        [Test]
        public void Stars_OnlyAtNight()
        {
            Assert.Greater(Load("Night").Values.Stars, 0f);
            Assert.AreEqual(0f, Load("Dawn").Values.Stars);
            Assert.AreEqual(0f, Load("Morning").Values.Stars);
            Assert.AreEqual(0f, Load("Afternoon").Values.Stars);
        }

        [Test]
        public void Night_IsDarkerThanEveryDayPreset()
        {
            float night = Load("Night").Values.SkyTop.grayscale;
            foreach (string name in new[] { "Dawn", "Morning", "Afternoon" })
            {
                Assert.Less(night, Load(name).Values.SkyTop.grayscale, name);
                Assert.Less(Load("Night").Values.SunIntensity, Load(name).Values.SunIntensity, name);
            }
        }

        [TestCase("Dawn")]
        [TestCase("Morning")]
        [TestCase("Afternoon")]
        [TestCase("Night")]
        public void Reflection_IsBakedPerPreset_AsASmallCubemap(string name)
        {
            // Bug fixed by the sky port: without a baked reflection the water reflected Unity's default blue sky.
            Cubemap c = Load(name).Reflection;
            Assert.IsNotNull(c, "reflection not baked (run the scene builder)");
            Assert.LessOrEqual(c.width, 128);
            StringAssert.Contains(name, AssetDatabase.GetAssetPath(c));
        }

        // User request 2026-12-12: RowingPool takes RowingGame's sunset sky (WeatherBuilder.Region01 values).
        [Test]
        public void Sunset_IsRowingGameCalmDusk_WithThePhotoClouds()
        {
            EnvironmentState s = Load("Sunset").Values;
            Assert.AreEqual(1f, s.CloudPhoto, "the HDRI cloud layer, not the relit mask");
            Assert.AreEqual(14f, s.SunElevation, 0.01f);
            Assert.AreEqual((Color)new Color32(0x7E, 0x8D, 0xB8, 0xFF), s.SkyTop);
            Assert.AreEqual((Color)new Color32(0xF4, 0xC9, 0xA6, 0xFF), s.SkyHorizon);
            Assert.AreEqual(0.8f, s.CloudOpacity, 1e-4f);
            Assert.AreEqual(0.9f, s.CloudExposure, 1e-4f);
            Assert.AreEqual(0.7f, s.CloudSaturation, 1e-4f);
            Assert.AreEqual(60f, s.FogStart, 0.01f);
            Assert.AreEqual(320f, s.FogEnd, 0.01f);
            Assert.AreEqual(0f, s.SunDisk, "the HDRI paints the sun: no second disk");
            // The HDRI's sun (-Z of the cube) sits under the scene sun: yaw = azimuth - 180 (RowingGame).
            Assert.AreEqual(Mathf.Repeat(s.SunAzimuth - 180f, 360f), s.CloudYaw, 0.01f);
            Assert.That(s.SunIntensity, Is.InRange(0.05f, 1.3f));
            Assert.IsNotNull(Load("Sunset").Reflection, "reflection not baked (run the scene builder)");
        }
    }
}

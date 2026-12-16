using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyVrGame.Environment.Tests
{
    // User request 2026-12-12: the sky, fog and light of EVERY RowingGame scene (day and night) are taken over as they
    // are. Numbers = RowingGame WeatherBuilder.Region02 … Region07 (region 1 = the Sunset preset, TimeOfDayPresetTests).
    public sealed class RowingGameLooksTests
    {
        private const string SkyDir = "Assets/_Game/Art/Textures/Sky/";

        private static TimeOfDayPreset Load(string name)
        {
            var p = AssetDatabase.LoadAssetAtPath<TimeOfDayPreset>("Assets/_Game/Data/Environment/TOD_" + name + ".asset");
            Assert.IsNotNull(p, name + " preset missing (run the scene builder)");
            return p;
        }

        private static Color Hex(string hex)
        {
            Assert.IsTrue(ColorUtility.TryParseHtmlString("#" + hex, out Color c), hex);
            return c;
        }

        // name, top, horizon, below, sun color, intensity, elevation, azimuth, fog start, fog end, HDRI
        [TestCase("Rain", "6E7A8C", "B4BEC6", "566170", "DCE4EC", 0.75f, 30f, 40f, 40f, 260f, "Sky_NoonOvercast.exr")]
        [TestCase("Fog", "A7B3C0", "C9D1D8", "A7B3C0", "E6EBF0", 0.7f, 35f, 330f, 8f, 55f, "Sky_NoonOvercast.exr")]
        [TestCase("Wind", "4F6587", "C6D0D8", "3E4D63", "F2F0E6", 1f, 25f, 120f, 70f, 380f, "Sky_NoonCloudy.exr")]
        [TestCase("Storm", "2B3338", "4E6466", "232B2F", "A9C2C4", 0.45f, 40f, 200f, 30f, 220f, "Sky_NoonOvercast.exr")]
        [TestCase("ClearNight", "0E1730", "2A3A5E", "0B1226", "B8C8E8", 0.55f, 32f, 150f, 80f, 420f, "Sky_Night.exr")]
        [TestCase("StarryNight", "070C1E", "1C2748", "060A18", "9FB0D8", 0.4f, 50f, 220f, 150f, 700f, "Sky_NightGalaxy.exr")]
        public void Look_HasRowingGamesSkyFogAndLight(string name, string top, string horizon, string below, string sun,
            float intensity, float elevation, float azimuth, float fogStart, float fogEnd, string hdri)
        {
            TimeOfDayPreset p = Load(name);
            EnvironmentState s = p.Values;
            Assert.AreEqual(Hex(top), s.SkyTop, "sky top");
            Assert.AreEqual(Hex(horizon), s.SkyHorizon, "sky horizon");
            Assert.AreEqual(Hex(below), s.SkyBelowHorizon, "below the horizon");
            Assert.AreEqual(Hex(sun), s.SunLightColor, "light color");
            Assert.AreEqual(Hex(sun), s.SunGlowColor, "glow = the light's color");
            Assert.AreEqual(intensity, s.SunIntensity, 1e-4f);
            Assert.AreEqual(elevation, s.SunElevation, 1e-3f);
            Assert.AreEqual(azimuth, s.SunAzimuth, 1e-3f);
            Assert.AreEqual(fogStart, s.FogStart, 1e-3f);
            Assert.AreEqual(fogEnd, s.FogEnd, 1e-3f);
            Assert.AreEqual(s.SkyHorizon, s.FogColor, "fog = sea horizon = sky horizon (RowingGame MatchHorizon)");
            Assert.IsTrue(s.UsesPhotoClouds, "the HDRI cloud layer");
            Assert.AreEqual(0f, s.SunDisk, "no drawn disk");
            Assert.AreEqual(0f, s.Stars, "no procedural stars: the HDRI and the star dome carry them");
            Assert.AreEqual(24f, s.SunGlowSize, 1e-3f, "RowingGame's glow exponent");
            // 09-performance.md: HDR off on Quest → light ≤ 1.3; a light below the horizon would light from below.
            Assert.That(s.SunIntensity, Is.InRange(0.05f, 1.3f));
            Assert.Greater(s.SunElevation, 0f);
            Assert.IsNotNull(p.CloudSky, "cloud HDRI not set (run the scene builder)");
            Assert.AreEqual(SkyDir + hdri, AssetDatabase.GetAssetPath(p.CloudSky));
            Assert.IsNotNull(p.Reflection, "reflection not baked (run the scene builder)");
            Assert.LessOrEqual(p.Reflection.width, 128);
        }

        // name, tint, strength, exposure, saturation, contrast, fade, drift
        [TestCase("Rain", "D6E2F0", 0.9f, 1.8f, 0.25f, 2.2f, 0.08f, 0.12f)]
        [TestCase("Fog", "F2F6FA", 0.45f, 2f, 0.2f, 1.4f, 0.2f, 0.05f)]
        [TestCase("Wind", "EEF4FF", 0.9f, 0.95f, 0.85f, 1f, 0.08f, 0.35f)]
        [TestCase("Storm", "8AA6A8", 0.92f, 1.6f, 0.2f, 2.4f, 0.06f, 0.25f)]
        [TestCase("ClearNight", "A8BCE8", 0.9f, 6.5f, 0.5f, 1.2f, 0.05f, 0.06f)]
        [TestCase("StarryNight", "8C9EE0", 0.7f, 3f, 0.35f, 1f, 0.05f, 0.03f)]
        public void Look_HasRowingGamesCloudLayer(string name, string tint, float strength, float exposure,
            float saturation, float contrast, float fade, float drift)
        {
            EnvironmentState s = Load(name).Values;
            Assert.AreEqual(Hex(tint), s.CloudLit, "tint");
            Assert.AreEqual(strength, s.CloudOpacity, 1e-4f);
            Assert.AreEqual(exposure, s.CloudExposure, 1e-4f);
            Assert.AreEqual(saturation, s.CloudSaturation, 1e-4f);
            Assert.AreEqual(contrast, s.CloudContrast, 1e-4f);
            Assert.AreEqual(fade, s.CloudFade, 1e-4f);
            Assert.AreEqual(drift, s.CloudSpeed, 1e-4f);
            Assert.LessOrEqual(s.CloudSpeed, 0.35f, "the sky must never read as the world turning");
        }

        [TestCase("Rain")]
        [TestCase("Fog")]
        [TestCase("Wind")]
        [TestCase("Storm")]
        [TestCase("ClearNight")]
        public void CloudLayer_ItsPaintedSunSide_SitsUnderTheLooksSun(string name)
        {
            // The HDRIs paint their sun / moon at -Z of the cube: yaw = azimuth - 180 (RowingGame YawUnderSun).
            EnvironmentState s = Load(name).Values;
            Assert.AreEqual(0f, Mathf.DeltaAngle(s.SunAzimuth - 180f, s.CloudYaw), 0.01f);
        }

        [Test]
        public void StarryNight_GalaxyIsNotYawed_AsInRowingGame()
        {
            Assert.AreEqual(0f, Load("StarryNight").Values.CloudYaw, 1e-4f);
        }

        [Test]
        public void Ambient_IsRowingGamesTrilight()
        {
            EnvironmentState fog = Load("Fog").Values;
            Assert.AreEqual(Hex("AEB8C4"), fog.AmbientSky);
            Assert.AreEqual(Hex("B5BEC6"), fog.AmbientEquator);
            Assert.AreEqual(Hex("5E6A76"), fog.AmbientGround);
            EnvironmentState night = Load("StarryNight").Values;
            Assert.AreEqual(Hex("2C3A62"), night.AmbientSky);
            Assert.AreEqual(Hex("222D4C"), night.AmbientEquator);
            Assert.AreEqual(Hex("0A1022"), night.AmbientGround);
        }

        [Test]
        public void NightProps_StarDomeInBothNights_MoonOnlyInTheClearNight()
        {
            Assert.IsTrue(Load("ClearNight").Values.ShowsStarDome);
            Assert.IsTrue(Load("ClearNight").Values.ShowsMoonDisc);
            Assert.IsTrue(Load("StarryNight").Values.ShowsStarDome);
            Assert.IsFalse(Load("StarryNight").Values.ShowsMoonDisc);
            foreach (string day in new[] { "Sunset", "Rain", "Fog", "Wind", "Storm", "Dawn", "Morning", "Afternoon", "Night" })
            {
                Assert.IsFalse(Load(day).Values.ShowsStarDome || Load(day).Values.ShowsMoonDisc, day);
            }
        }

        [Test]
        public void PaintedSunOrMoon_IsHidden_OnlyWhereTheLookHasItsOwn()
        {
            // Wind: the HDRI's high noon sun (65°) vs the look's sun at 25°. Clear night: the HDRI's moon (56°) vs the disc.
            EnvironmentState wind = Load("Wind").Values;
            Assert.AreEqual(7f, wind.CloudHideRadius, 1e-4f);
            Assert.AreEqual(0f, Vector3.Distance(new Vector3(0f, 0.909f, -0.418f), wind.CloudHideDir), 1e-4f);
            Assert.AreEqual(0f, Vector3.Distance(new Vector3(0.117f, 0.148f, 0.246f), wind.CloudHideFill), 1e-4f);
            EnvironmentState night = Load("ClearNight").Values;
            Assert.AreEqual(5f, night.CloudHideRadius, 1e-4f);
            Assert.AreEqual(0f, Vector3.Distance(new Vector3(0f, 0.831f, -0.556f), night.CloudHideDir), 1e-4f);
            Assert.AreEqual(0f, Vector3.Distance(new Vector3(0f, 0.01f, 0.035f), night.CloudHideFill), 1e-4f);
            foreach (string name in new[] { "Sunset", "Rain", "Fog", "Storm", "StarryNight" })
            {
                Assert.AreEqual(Vector3.zero, Load(name).Values.CloudHideDir, name);
            }
        }

        [TestCase("Sky_NoonOvercast.exr")]
        [TestCase("Sky_NoonCloudy.exr")]
        [TestCase("Sky_Night.exr")]
        [TestCase("Sky_NightGalaxy.exr")]
        public void CloudHdri_IsWithinTheQuestBudget(string file)
        {
            var ti = AssetImporter.GetAtPath(SkyDir + file) as TextureImporter;
            Assert.IsNotNull(ti, file + " missing");
            Assert.AreEqual(TextureImporterShape.TextureCube, ti.textureShape);
            Assert.IsFalse(ti.mipmapEnabled);
            TextureImporterPlatformSettings android = ti.GetPlatformTextureSettings("Android");
            Assert.IsTrue(android.overridden);
            Assert.LessOrEqual(android.maxTextureSize, 1024);
            // ASTC 4x4 since the world look pass (2026-12-15, SkyBuilder.PhotoCloudCube): 6x6 on RGBM showed blocks in the
            // clouds; 6 MB per cube, one cloud cube loaded per scene.
            Assert.AreEqual(TextureImporterFormat.ASTC_4x4, android.format);
        }

        [Test]
        public void HoleCosines_FullInsideTheRadius_SoftTo1Point6Times_AndOffIsUnreachable()
        {
            Vector2 on = SunMath.HoleCosines(true, 5f);
            Assert.AreEqual(Mathf.Cos(5f * Mathf.Deg2Rad), on.x, 1e-6f);
            Assert.AreEqual(Mathf.Cos(8f * Mathf.Deg2Rad), on.y, 1e-6f);
            Assert.Greater(on.x, on.y, "inner cosine above the outer one");
            Vector2 off = SunMath.HoleCosines(false, 5f);
            Assert.GreaterOrEqual(off.y, 2f, "no direction has a cosine ≥ 2: the clearing never shows");
            Assert.Greater(off.x, off.y);
            Assert.AreEqual(Mathf.Cos(89f * Mathf.Deg2Rad), SunMath.HoleCosines(true, 80f).y, 1e-6f, "outer edge capped at 89°");
        }

        [Test]
        public void NightSky_FitsInsideTheFarPlane_AndTheMoonSitsWhereTheLightComesFrom()
        {
            const float farClip = 600f; // RigBuilder.FarClip
            Assert.Less(NightSky.DomeRadius * NightSky.Scale, farClip - 20f);
            Assert.Less(NightSky.MoonDistance * NightSky.Scale, farClip - 20f);
            EnvironmentState s = Load("ClearNight").Values;
            Vector3 moon = NightSky.MoonLocalPosition(s.SunElevation, s.SunAzimuth);
            Assert.AreEqual(NightSky.MoonDistance, moon.magnitude, 1e-2f);
            Assert.AreEqual(0f, Vector3.Angle(moon, SunMath.TowardSun(s.SunElevation, s.SunAzimuth)), 1e-2f);
            Assert.AreEqual(s.SunElevation, Mathf.Asin(moon.normalized.y) * Mathf.Rad2Deg, 1e-2f);
        }

        [Test]
        public void NightSky_Apply_ShowsAndHidesTheProps_AndPlacesTheMoon()
        {
            var root = new GameObject("NightSkyTest");
            try
            {
                var dome = new GameObject("StarDome");
                var moon = new GameObject("Moon");
                dome.transform.SetParent(root.transform, false);
                moon.transform.SetParent(root.transform, false);
                NightSky night = root.AddComponent<NightSky>();
                night.Configure(dome, moon.transform);

                EnvironmentState clear = Load("ClearNight").Values;
                night.Apply(clear);
                Assert.IsTrue(night.StarDomeShown && night.MoonShown);
                Assert.IsTrue(night.enabled);
                Vector3 toward = SunMath.TowardSun(clear.SunElevation, clear.SunAzimuth);
                Assert.AreEqual(0f, Vector3.Distance(toward * NightSky.MoonDistance, moon.transform.localPosition), 1e-2f);
                Assert.AreEqual(0f, Vector3.Angle(-toward, moon.transform.localRotation * Vector3.forward), 1e-2f, "front toward the viewer");

                night.Apply(Load("StarryNight").Values);
                Assert.IsTrue(night.StarDomeShown);
                Assert.IsFalse(night.MoonShown);

                night.Apply(Load("Sunset").Values);
                Assert.IsFalse(night.StarDomeShown || night.MoonShown);
                Assert.IsFalse(night.enabled, "nothing to follow: no per-camera work");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void SkyPropShader_Compiles_AndHasTheXrAllowlistedName()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/M_SkyProp.mat");
            Assert.IsNotNull(m, "M_SkyProp missing (run the scene builder)");
            Assert.AreEqual("MyVrGame/SkyProp", m.shader.name);
            Assert.IsTrue(m.shader.isSupported);
            Assert.IsNotNull(m.GetTexture("_BaseMap"), "palette atlas");
        }
    }
}

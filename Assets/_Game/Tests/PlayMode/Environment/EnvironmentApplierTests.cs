using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MyVrGame.Environment.Tests
{
    // EnvironmentApplier in the engine loop: writes the sun, fog and sky of the preset in the active scene, never
    // touches the sky template asset (runtime copy), and a live blend allocates nothing (09-performance.md: 0 B GC per
    // frame; vr-environment "Time of day").
    public sealed class EnvironmentApplierTests
    {
        private GameObject go;
        private Material template;
        private TimeOfDayPreset day;
        private TimeOfDayPreset night;

        private static TimeOfDayPreset Preset(float elevation, float azimuth, Color horizon, float fogEnd, float stars)
        {
            var p = ScriptableObject.CreateInstance<TimeOfDayPreset>();
            p.SetValues(new EnvironmentState
            {
                SunElevation = elevation, SunAzimuth = azimuth, SunLightColor = Color.white, SunIntensity = 1f,
                ShadowStrength = 0.8f, SkyTop = Color.blue, SkyHorizon = horizon, SkyBelowHorizon = Color.gray,
                HorizonSharpness = 2f, SunGlowColor = Color.white, SunGlow = 0.5f, SunGlowSize = 24f, SunDiskColor = Color.white,
                SunDisk = 1f, SunDiskSize = 1f, CloudLit = Color.white, CloudShade = Color.gray, CloudCoverage = 0.5f,
                CloudOpacity = 0.8f, CloudFade = 0.1f, Stars = stars, FogStart = 10f, FogEnd = fogEnd,
                AmbientSky = Color.white, AmbientEquator = Color.white, AmbientGround = Color.black,
            });
            return p;
        }

        [SetUp]
        public void SetUp()
        {
            Shader shader = Shader.Find(EnvironmentWriter.SkyShaderName);
            Assert.IsNotNull(shader);
            template = new Material(shader);
            template.SetColor(EnvironmentWriter.HorizonColor, Color.magenta);
            day = Preset(38f, 120f, new Color(0.8f, 0.85f, 0.9f, 1f), 250f, 0f);
            night = Preset(32f, 200f, new Color(0.1f, 0.12f, 0.2f, 1f), 150f, 1f);
            go = new GameObject("Sun");
            go.SetActive(false);
            Light light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            go.AddComponent<EnvironmentApplier>().Configure(day, light, template);
        }

        [TearDown]
        public void TearDown()
        {
            if (go != null)
            {
                Object.DestroyImmediate(go);
            }
            Object.DestroyImmediate(template);
            Object.DestroyImmediate(day);
            Object.DestroyImmediate(night);
        }

        [UnityTest]
        public IEnumerator Enable_InTheActiveScene_WritesFogSunAndSky_ButNotTheTemplate()
        {
            go.SetActive(true);
            yield return null;
            var applier = go.GetComponent<EnvironmentApplier>();
            Assert.AreEqual(250f, RenderSettings.fogEndDistance, 1e-3f);
            Assert.AreEqual(day.Values.SkyHorizon, RenderSettings.fogColor, "fog = horizon color");
            Assert.AreNotSame(template, RenderSettings.skybox, "Play mode draws a runtime copy");
            Assert.AreSame(applier.Sky, RenderSettings.skybox);
            Assert.AreEqual(Color.magenta, template.GetColor(EnvironmentWriter.HorizonColor), "template untouched");
            Vector3 forward = go.transform.forward;
            Assert.AreEqual(-1f, Vector3.Dot(forward, SunMath.TowardSun(38f, 120f)), 1e-3f);
        }

        [UnityTest]
        public IEnumerator SetBlend_HalfwayToNight_TurnsTheStarsOn_AndAllocatesNothing()
        {
            go.SetActive(true);
            yield return null;
            var applier = go.GetComponent<EnvironmentApplier>();
            applier.SetBlend(day, night, 0f);
            applier.ApplyNow();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 1; i <= 200; i++)
            {
                applier.SetBlend(day, night, i / 400f);
                applier.ApplyNow();
            }
            long after = GC.GetAllocatedBytesForCurrentThread();
            Assert.AreEqual(0, after - before, "bytes for 200 blended applies");
            Assert.AreEqual(200f, RenderSettings.fogEndDistance, 0.01f);
            Assert.IsTrue(applier.Sky.IsKeywordEnabled(EnvironmentWriter.StarsKeyword));
            Assert.AreEqual(0.5f, applier.Sky.GetFloat(EnvironmentWriter.StarBrightness), 1e-4f);
        }

        [UnityTest]
        public IEnumerator Configure_AfterAwake_StillDrawsARuntimeCopy()
        {
            // Review 2026-12-12: a copy made only in Awake missed this order, and Play mode then wrote the template asset.
            var late = new GameObject("LateSun");
            try
            {
                Light light = late.AddComponent<Light>();
                light.type = LightType.Directional;
                var applier = late.AddComponent<EnvironmentApplier>();
                applier.Configure(day, light, template);
                yield return null;
                Assert.AreNotSame(template, RenderSettings.skybox);
                Assert.AreEqual(Color.magenta, template.GetColor(EnvironmentWriter.HorizonColor), "template untouched");
            }
            finally
            {
                Object.DestroyImmediate(late);
            }
        }

        [UnityTest]
        public IEnumerator AdditiveCoast_InterpolatesTheBakedLightAtBothLandings()
        {
            var previous = SceneManager.GetActiveScene();
            yield return SceneManager.LoadSceneAsync("Sea1", LoadSceneMode.Additive);
            var sea = SceneManager.GetSceneByName("Sea1");
            SceneManager.SetActiveScene(sea);
            float until = Time.realtimeSinceStartup + 5f;
            while ((LightmapSettings.lightProbes == null || LightmapSettings.lightProbes.cellCountSelf == 0) &&
                Time.realtimeSinceStartup < until) yield return null;
            int probes = LightmapSettings.lightProbes != null ? LightmapSettings.lightProbes.countSelf : 0;
            int cells = LightmapSettings.lightProbes != null ? LightmapSettings.lightProbes.cellCountSelf : 0;
            LightProbes.GetInterpolatedProbe(new Vector3(-38f, .9f, -38f), null, out var home);
            LightProbes.GetInterpolatedProbe(new Vector3(36f, .9f, 36f), null, out var arrival);
            SceneManager.SetActiveScene(previous);
            yield return SceneManager.UnloadSceneAsync(sea);
            Assert.Greater(probes, 0, "no loaded probe data");
            Assert.Greater(cells, 0, $"no interpolation cells for {probes} probes after activation");
            Assert.Greater(home[1, 0], 0f);
            Assert.Greater(arrival[1, 0], 0f);
            Assert.AreNotEqual(home, arrival, "both landings returned the same ambient fallback");
        }

        [UnityTest]
        public IEnumerator InactiveScene_LeavesTheLightingSettings_UntilItBecomesActive()
        {
            // GameFlow loads a content scene additively, then activates it: RenderSettings belong to the active scene.
            Scene previous = SceneManager.GetActiveScene();
            Scene content = SceneManager.CreateScene("EnvironmentApplierTests_Content");
            RenderSettings.fogEndDistance = 1234f;
            SceneManager.MoveGameObjectToScene(go, content);
            go.SetActive(true);
            yield return null;
            yield return null;
            Assert.AreEqual(1234f, RenderSettings.fogEndDistance, 1e-3f, "the inactive scene must not write the active scene's fog");
            SceneManager.SetActiveScene(content);
            yield return null;
            Assert.AreEqual(250f, RenderSettings.fogEndDistance, 1e-3f, "written once the scene is active");
            SceneManager.SetActiveScene(previous);
            Object.DestroyImmediate(go);
            go = null;
            yield return SceneManager.UnloadSceneAsync(content);
        }
    }
}

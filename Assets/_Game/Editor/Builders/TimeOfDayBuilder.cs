using System.Text;
using MyVrGame.Environment;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Time-of-day presets (04-art-direction.md "Mood per time of day") and their installation in a content scene.
    /// Four presets, one per chapter: Dawn (tutorial), Morning (ch. 1), Afternoon (ch. 2), Night (ch. 3, dusk into
    /// night; the dusk half is a blend from Afternoon). Values are realistic in behaviour (sun elevation drives light
    /// color and intensity, horizon paler than the zenith, belt of Venus at a low sun, relit clouds, stars and moon
    /// at night) and stay inside the art bible's palette (peach / lavender / jade, amber reserved for lanterns).
    /// Fog end per preset = the art bible's numbers. HDR is off on Quest: light intensities stay ≤ 1.3.
    /// Idempotent: the assets are rewritten on every run.
    /// </summary>
    public static class TimeOfDayBuilder
    {
        public const string PresetsDir = SceneBuilder.CodeRoot + "/Data/Environment";
        public const string Dawn = "Dawn";
        public const string Morning = "Morning";
        public const string Afternoon = "Afternoon";
        public const string Night = "Night";
        public static readonly string[] PresetNames = { Dawn, Morning, Afternoon, Night };

        public static string PresetPath(string name) => PresetsDir + "/TOD_" + name + ".asset";

        /// <summary>Load a preset asset (null when not built).</summary>
        public static TimeOfDayPreset Load(string name) => AssetDatabase.LoadAssetAtPath<TimeOfDayPreset>(PresetPath(name));

        /// <summary>The values of one preset (the source of truth for the assets).</summary>
        public static EnvironmentState Values(string name)
        {
            switch (name)
            {
                case Dawn: return DawnValues();
                case Morning: return MorningValues();
                case Afternoon: return AfternoonValues();
                case Night: return NightValues();
                default: throw new System.ArgumentException("unknown preset " + name);
            }
        }

        /// <summary>Create or update the four preset assets (values only; reflections: <see cref="BakeReflections"/>).</summary>
        public static void BuildPresets(StringBuilder log)
        {
            BuilderUtil.EnsureFolder(PresetsDir);
            foreach (string name in PresetNames)
            {
                TimeOfDayPreset p = Load(name);
                if (p == null)
                {
                    p = ScriptableObject.CreateInstance<TimeOfDayPreset>();
                    AssetDatabase.CreateAsset(p, PresetPath(name));
                }
                p.SetValues(Values(name));
                EditorUtility.SetDirty(p);
            }
            AssetDatabase.SaveAssets();
            log.AppendLine($"time of day: {PresetNames.Length} presets in {PresetsDir}");
        }

        /// <summary>
        /// Put the sky, sun and lighting of <paramref name="presetName"/> into the open (active) scene: M_Sky, an
        /// <see cref="EnvironmentApplier"/> on the sun, fog / ambient / reflection in the scene's lighting settings.
        /// Call <see cref="BakeReflections"/> first (once per BuildAll) so the preset has its reflection.
        /// </summary>
        public static EnvironmentApplier Install(Light sun, string presetName, StringBuilder log)
        {
            TimeOfDayPreset preset = Load(presetName);
            if (preset == null)
            {
                throw new System.InvalidOperationException("preset " + presetName + " missing: run BuildPresets first.");
            }
            Material sky = SkyBuilder.BuildMaterial();
            EnvironmentApplier applier = sun.GetComponent<EnvironmentApplier>();
            if (applier == null)
            {
                applier = sun.gameObject.AddComponent<EnvironmentApplier>();
            }
            applier.Configure(preset, sun, sky);
            Write(preset, sky, sun);
            EditorUtility.SetDirty(sky);
            log.AppendLine($"time of day: scene preset {presetName} (sun {preset.Values.SunElevation:F0}° / az {preset.Values.SunAzimuth:F0}°, fog {preset.Values.FogStart:F0}-{preset.Values.FogEnd:F0} m)");
            return applier;
        }

        /// <summary>
        /// Bake the sky-only reflection of every preset into <see cref="SkyBuilder.ReflectionPath"/> and store it in
        /// the preset. Uses the open scene for the temporary probe and restores <paramref name="restorePreset"/>.
        /// </summary>
        public static void BakeReflections(Scene scene, Light sun, string restorePreset, StringBuilder log)
        {
            Material sky = SkyBuilder.BuildMaterial();
            foreach (string name in PresetNames)
            {
                TimeOfDayPreset p = Load(name);
                Write(p, sky, sun);
                Cubemap cube = SkyBuilder.BakeSkyReflection(scene, SkyBuilder.ReflectionPath(name));
                p.SetReflection(cube);
                EditorUtility.SetDirty(p);
            }
            AssetDatabase.SaveAssets();
            SkyBuilder.RemoveLegacyReflection(log);
            Write(Load(restorePreset), sky, sun);
            log.AppendLine($"time of day: sky reflections baked ({SkyBuilder.ReflectionSize}², sky only) for {string.Join(", ", PresetNames)}");
        }

        /// <summary>Editor preview / capture seam: show <paramref name="presetName"/> in the open scene (not saved).</summary>
        public static string Preview(string presetName)
        {
            var applier = Object.FindFirstObjectByType<EnvironmentApplier>();
            TimeOfDayPreset p = Load(presetName);
            if (applier == null || p == null)
            {
                return "error: no EnvironmentApplier in the open scene or no preset " + presetName;
            }
            applier.SetPreset(p);
            return applier.ApplyNow() ? "ok" : "error: the applier's scene is not the active scene";
        }

        private static void Write(TimeOfDayPreset p, Material sky, Light sun)
        {
            EnvironmentWriter.WriteSky(sky, p.Values);
            EnvironmentWriter.WriteSun(sun, p.Values);
            EnvironmentWriter.WriteRenderSettings(p.Values, sky, sun, p.Reflection);
        }

        private static Color Hex(string hex)
        {
            if (!ColorUtility.TryParseHtmlString("#" + hex, out Color c))
            {
                throw new System.ArgumentException("bad hex " + hex);
            }
            return c;
        }

        // Tutorial cove: low cold-soft sun in the east, thick mist, pale lavender → peach, strong belt of Venus.
        // Art review 2026-12-12: cloud shade closer to the lavender sky (less contrast), sun a little dimmer.
        private static EnvironmentState DawnValues() => new EnvironmentState
        {
            SunElevation = 6f, SunAzimuth = 90f, SunLightColor = Hex("FFDCCB"), SunIntensity = 0.6f, ShadowStrength = 0.45f,
            SkyTop = Hex("B4ABD8"), SkyHorizon = Hex("F3CDB6"), SkyBelowHorizon = Hex("8C89A8"), HorizonSharpness = 2f,
            SunGlowColor = Hex("FFD6B8"), SunGlow = 0.55f, SunGlowSize = 10f, SunHalo = 0.5f,
            SunDiskColor = Hex("FFE2C8"), SunDisk = 0.85f, SunDiskSize = 1.2f,
            AntiSunColor = Hex("DDB4C6"), AntiSun = 0.45f,
            CloudLit = Hex("F8DACB"), CloudShade = Hex("BBB0CC"), CloudCoverage = 0.55f, CloudOpacity = 0.65f, CloudFade = 0.16f, CloudSilver = 0.6f, CloudYaw = 60f,
            Stars = 0f, FogStart = 8f, FogEnd = 60f,
            AmbientSky = Hex("B3AACB"), AmbientEquator = Hex("E8C8B8"), AmbientGround = Hex("3F5E63"),
        };

        // Chapter 1: mid neutral sun, PALE blue sky with a thin haze band at the horizon, a few white clouds.
        // Art review 2026-12-12: paler top, cyan-white horizon, wider haze (lower sharpness), softer warmer glow.
        private static EnvironmentState MorningValues() => new EnvironmentState
        {
            SunElevation = 38f, SunAzimuth = 120f, SunLightColor = Hex("FFF3E2"), SunIntensity = 1.2f, ShadowStrength = 0.85f,
            SkyTop = Hex("9CBDE0"), SkyHorizon = Hex("E2EAEC"), SkyBelowHorizon = Hex("7A8E9C"), HorizonSharpness = 1.7f,
            SunGlowColor = Hex("FFEFD6"), SunGlow = 0.25f, SunGlowSize = 40f, SunHalo = 0.35f,
            SunDiskColor = Hex("FFF8EC"), SunDisk = 0.92f, SunDiskSize = 1f,
            AntiSunColor = Hex("E2EAEC"), AntiSun = 0f,
            CloudLit = Hex("F8F8F6"), CloudShade = Hex("B3BCC9"), CloudCoverage = 0.42f, CloudOpacity = 0.72f, CloudFade = 0.2f, CloudSilver = 0.35f, CloudYaw = 150f,
            Stars = 0f, FogStart = 30f, FogEnd = 250f,
            AmbientSky = Hex("AEC6E0"), AmbientEquator = Hex("D9E0E2"), AmbientGround = Hex("2F6B66"),
        };

        // Chapter 2 (and RowingPool): low warm golden sun in the west, peach sky, long shadows. Sky gradient = the
        // ported RowingGame "calm dusk" values (decision log 2026-12-12). Art review 2026-12-12 (regressed vs the port):
        // gold-lit clouds with warm lavender-grey shade, stronger silver lining, warmer saturated sun, softer halo ring,
        // wider horizon blend.
        private static EnvironmentState AfternoonValues() => new EnvironmentState
        {
            SunElevation = 20f, SunAzimuth = 270f, SunLightColor = Hex("FFE0B2"), SunIntensity = 1.25f, ShadowStrength = 0.85f,
            SkyTop = Hex("7E8DB8"), SkyHorizon = Hex("F4C9A6"), SkyBelowHorizon = Hex("5C6B8C"), HorizonSharpness = 2.2f,
            SunGlowColor = Hex("FFDCA8"), SunGlow = 0.7f, SunGlowSize = 20f, SunHalo = 0.45f,
            SunDiskColor = Hex("FFEACB"), SunDisk = 0.95f, SunDiskSize = 1.1f,
            AntiSunColor = Hex("E3B9C2"), AntiSun = 0.12f,
            CloudLit = Hex("FFD9A6"), CloudShade = Hex("A38C9C"), CloudCoverage = 0.7f, CloudOpacity = 0.85f, CloudFade = 0.14f, CloudSilver = 1.1f, CloudYaw = 0f,
            Stars = 0f, FogStart = 50f, FogEnd = 400f,
            AmbientSky = Hex("B9A9D3"), AmbientEquator = Hex("F6C9A8"), AmbientGround = Hex("1F5C5E"),
        };

        // Chapter 3: night after dusk. The directional light is the moon (cool, dim); deep blue sky with a faint lavender
        // horizon, stars, moonlit clouds. Lanterns (amber) carry the scene. Art review 2026-12-12: moon disk not pure white
        // and softer, more ambient (no pure black props), slightly brighter stars (upper sky only: horizon fade in shader).
        private static EnvironmentState NightValues() => new EnvironmentState
        {
            SunElevation = 32f, SunAzimuth = 200f, SunLightColor = Hex("B8C8E8"), SunIntensity = 0.3f, ShadowStrength = 0.55f,
            SkyTop = Hex("0E1530"), SkyHorizon = Hex("3A3B62"), SkyBelowHorizon = Hex("141A2C"), HorizonSharpness = 2f,
            SunGlowColor = Hex("9FB0D8"), SunGlow = 0.22f, SunGlowSize = 48f, SunHalo = 0.3f,
            SunDiskColor = Hex("DCE3EE"), SunDisk = 0.88f, SunDiskSize = 1.5f,
            AntiSunColor = Hex("3A3B62"), AntiSun = 0f,
            CloudLit = Hex("4A5578"), CloudShade = Hex("1E233A"), CloudCoverage = 0.4f, CloudOpacity = 0.6f, CloudFade = 0.12f, CloudSilver = 0.3f, CloudYaw = 240f,
            Stars = 1.3f, FogStart = 20f, FogEnd = 150f,
            AmbientSky = Hex("3A4570"), AmbientEquator = Hex("3A4268"), AmbientGround = Hex("18262E"),
        };
    }
}

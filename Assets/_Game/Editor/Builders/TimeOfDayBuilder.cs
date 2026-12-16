using System.Text;
using MyVrGame.Environment;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Time-of-day presets (04-art-direction.md "Mood per time of day") and their installation in a content scene.
    /// Four chapter presets: Dawn (tutorial), Morning (ch. 1), Afternoon (ch. 2), Night (ch. 3, dusk into
    /// night; the dusk half is a blend from Afternoon). Values are realistic in behaviour (sun elevation drives light
    /// color and intensity, horizon paler than the zenith, belt of Venus at a low sun, relit clouds, stars and moon
    /// at night) and stay inside the art bible's palette (peach / lavender / jade, amber reserved for lanterns).
    /// Plus RowingGame's seven region looks taken over as they are (user request 2026-12-12: sky, fog and light of
    /// every scene, day and night): Sunset (region 1, calm dusk; RowingPool and Sea1), Rain (2), Fog (3), Wind (4),
    /// Storm (5), ClearNight (6: stars + moon) and StarryNight (7). Each uses one Stylized Skyboxes HDRI as its cloud
    /// layer (<see cref="CloudSkyPath"/>); the night looks show RowingGame's star dome and moon disc.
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
        /// <summary>RowingGame's sunset ("calm dusk", region 1) with its HDRI cloud layer (user request 2026-12-12).</summary>
        public const string Sunset = "Sunset";
        /// <summary>Sea1 before lighthouse 1 is lit: the Sunset sky, colder and mistier (user 2026-12-15).</summary>
        public const string SunsetCool = "SunsetCool";
        /// <summary>RowingGame regions 2-7 (WeatherBuilder.Region02 … Region07), values unchanged.</summary>
        public const string Rain = "Rain";
        public const string Fog = "Fog";
        public const string Wind = "Wind";
        public const string Storm = "Storm";
        public const string ClearNight = "ClearNight";
        public const string StarryNight = "StarryNight";
        public static readonly string[] PresetNames =
        {
            Dawn, Morning, Afternoon, Night, Sunset, SunsetCool, Rain, Fog, Wind, Storm, ClearNight, StarryNight,
        };

        /// <summary>The HDRI of a preset's photo cloud layer, or null (the relit-mask presets).</summary>
        public static string CloudSkyPath(string name)
        {
            switch (name)
            {
                case Sunset:
                case SunsetCool: return SkyBuilder.CloudSourcePath;
                case Rain:
                case Fog:
                case Storm: return SkyBuilder.OvercastSkyPath;
                case Wind: return SkyBuilder.CloudySkyPath;
                case ClearNight: return SkyBuilder.NightSkyPath;
                case StarryNight: return SkyBuilder.GalaxySkyPath;
                default: return null;
            }
        }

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
                case Sunset: return SunsetValues();
                case SunsetCool: return SunsetCoolValues();
                case Rain: return RainValues();
                case Fog: return FogValues();
                case Wind: return WindValues();
                case Storm: return StormValues();
                case ClearNight: return ClearNightValues();
                case StarryNight: return StarryNightValues();
                default: throw new System.ArgumentException("unknown preset " + name);
            }
        }

        /// <summary>Create or update every preset asset: values and the HDRI of its cloud layer (reflections: <see cref="BakeReflections"/>).</summary>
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
                string cloudSky = CloudSkyPath(name);
                p.SetCloudSky(cloudSky != null ? SkyBuilder.PhotoCloudCube(cloudSky) : null);
                EditorUtility.SetDirty(p);
            }
            AssetDatabase.SaveAssets();
            log.AppendLine($"time of day: {PresetNames.Length} presets in {PresetsDir}");
        }

        /// <summary>
        /// Put the sky, sun and lighting of <paramref name="presetName"/> into the open (active) scene: M_Sky, an
        /// <see cref="EnvironmentApplier"/> on the sun, fog / ambient / reflection in the scene's lighting settings.
        /// Call <see cref="BakeReflections"/> first (once per BuildAll) so the preset has its reflection.
        /// The night sky props (star dome, moon disc) are added when the preset shows them, or when
        /// <paramref name="nightSky"/> asks for them (a scene that previews / switches to a night look).
        /// </summary>
        public static EnvironmentApplier Install(Light sun, string presetName, StringBuilder log, bool nightSky = false)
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
            NightSky night = null;
            if (nightSky || preset.Values.ShowsStarDome || preset.Values.ShowsMoonDisc)
            {
                night = SkyBuilder.BuildNightSky(sun.gameObject.scene);
                night.Apply(preset.Values);
            }
            applier.SetNightSky(night);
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
            // Back to the material's default cloud HDRI (the loop left the last photo preset's), then the scene's look.
            sky = SkyBuilder.BuildMaterial();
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
            EnvironmentWriter.WriteSky(sky, p.Values, p.CloudSky);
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
            CloudSpeed = SkyBuilder.CloudSpeed,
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
            CloudSpeed = SkyBuilder.CloudSpeed,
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
            CloudSpeed = SkyBuilder.CloudSpeed,
            Stars = 0f, FogStart = 50f, FogEnd = 400f,
            AmbientSky = Hex("B9A9D3"), AmbientEquator = Hex("F6C9A8"), AmbientGround = Hex("1F5C5E"),
        };

        // RowingPool: RowingGame's region 1 "calm dusk" (WeatherBuilder.Region01 + its palette) taken over as it is
        // (user request 2026-12-12: "take the sunset sky from the rowing game"): gradient, glow + halo, sun light,
        // trilight, fog 60-320 m, and the "Sunset" HDRI itself as the cloud layer (tint FFF4F0, strength 0.8,
        // exposure 0.9, saturation 0.7, contrast 1, fade 0.08), its painted sun yawed under the scene sun. Kept from
        // this game: the sun in the west (azimuth 270, capture view V4 faces it), glow exponent 24 (RowingGame's
        // default), no drawn disk (the HDRI paints the sun), no belt of Venus, shadow strength.
        private static EnvironmentState SunsetValues() => new EnvironmentState
        {
            SunElevation = 14f, SunAzimuth = 270f, SunLightColor = Hex("FFE2B8"), SunIntensity = 1f, ShadowStrength = 0.85f,
            SkyTop = Hex("7E8DB8"), SkyHorizon = Hex("F4C9A6"), SkyBelowHorizon = Hex("5C6B8C"), HorizonSharpness = 2.5f,
            SunGlowColor = Hex("FFE2B8"), SunGlow = 0.6f, SunGlowSize = 24f, SunHalo = 0.8f,
            SunDiskColor = Hex("FFEACB"), SunDisk = 0f, SunDiskSize = 1.1f,
            AntiSunColor = Hex("E3B9C2"), AntiSun = 0f,
            CloudLit = Hex("FFF4F0"), CloudShade = Hex("A38C9C"), CloudCoverage = 1f, CloudOpacity = 0.8f, CloudFade = 0.08f, CloudSilver = 0f,
            CloudYaw = SkyBuilder.PhotoCloudYawUnderSun(270f),
            CloudPhoto = 1f, CloudExposure = 0.9f, CloudSaturation = 0.7f, CloudContrast = 1f, CloudSpeed = SkyBuilder.CloudSpeed,
            Stars = 0f, FogStart = 60f, FogEnd = 320f,
            AmbientSky = Hex("8C94BF"), AmbientEquator = Hex("B89E99"), AmbientGround = Hex("384761"),
        };

        // Sea1 before the light (04-art-direction.md, user 2026-12-15: "sunset, a bit colder"; 01-concept.md: cold before
        // a light is lit, warm after — the warm half is LampRoomLighting). Same sun, HDRI and cloud yaw as Sunset, so the
        // mirror puzzle and the glint path stay where they are; the horizon (= fog colour) takes 25 % of mist violet
        // #807CA8, the clouds and ambient lose their peach, fog closes in to 50-300 m so the far rocks and lighthouses
        // sit in mist (03-content.md §2: deep sea blue #032141, mist violet #807CA8).
        private static EnvironmentState SunsetCoolValues()
        {
            EnvironmentState s = SunsetValues();
            s.SunLightColor = Hex("FFE4C6");
            s.SunIntensity = 0.95f;
            s.SkyTop = Hex("7486B4");
            s.SkyHorizon = Hex("D7B6A7");
            s.SkyBelowHorizon = Hex("4E5A80");
            s.SunGlow = 0.55f;
            s.SunHalo = 0.7f;
            s.CloudLit = Hex("F0E6EC");
            s.CloudExposure = 0.88f;
            s.CloudSaturation = 0.6f;
            s.FogStart = 50f;
            s.FogEnd = 300f;
            s.AmbientSky = Hex("7F8BBF");
            s.AmbientEquator = Hex("A0909E");
            s.AmbientGround = Hex("2E3B58");
            return s;
        }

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
            CloudSpeed = SkyBuilder.CloudSpeed,
            Stars = 1.3f, FogStart = 20f, FogEnd = 150f,
            AmbientSky = Hex("3A4570"), AmbientEquator = Hex("3A4268"), AmbientGround = Hex("18262E"),
        };

        // ---- RowingGame's region looks (WeatherBuilder.Region02 … Region07), taken over as they are ----------------
        // Common to all (WeatherBuilder.Make + the sky material's defaults): linear fog in the horizon color, glow
        // exponent 24, the glow in the light's color, no drawn disk (the HDRI or the moon mesh shows it), no belt of
        // Venus, the HDRI cloud layer with its painted sun side yawed under the look's sun, realtime shadow strength 1.
        // Sun azimuths are RowingGame's (its routes run toward +Z).
        private static EnvironmentState RowingLook(
            string top, string horizon, string below, float sharpness,
            string sun, float intensity, float elevation, float azimuth, float glow, float halo,
            string ambientSky, string ambientEquator, string ambientGround, float fogStart, float fogEnd,
            string cloudTint, float cloudStrength, float cloudExposure, float cloudSaturation, float cloudContrast,
            float cloudFade, float cloudSpeed)
        {
            float az = Mathf.Repeat(azimuth, 360f);
            return new EnvironmentState
            {
                SunElevation = elevation, SunAzimuth = az, SunLightColor = Hex(sun), SunIntensity = intensity, ShadowStrength = 1f,
                SkyTop = Hex(top), SkyHorizon = Hex(horizon), SkyBelowHorizon = Hex(below), HorizonSharpness = sharpness,
                SunGlowColor = Hex(sun), SunGlow = glow, SunGlowSize = 24f, SunHalo = halo,
                SunDiskColor = Hex(sun), SunDisk = 0f, SunDiskSize = 1.1f,
                AntiSunColor = Hex(horizon), AntiSun = 0f,
                CloudLit = Hex(cloudTint), CloudShade = Hex(cloudTint), CloudCoverage = 1f, CloudOpacity = cloudStrength,
                CloudFade = cloudFade, CloudSilver = 0f, CloudYaw = SkyBuilder.PhotoCloudYawUnderSun(az),
                CloudPhoto = 1f, CloudExposure = cloudExposure, CloudSaturation = cloudSaturation, CloudContrast = cloudContrast,
                CloudSpeed = cloudSpeed,
                Stars = 0f, FogStart = fogStart, FogEnd = fogEnd,
                AmbientSky = Hex(ambientSky), AmbientEquator = Hex(ambientEquator), AmbientGround = Hex(ambientGround),
            };
        }

        // Region 2 - light rain: cool gray-blue, low gray cloud (the overcast HDRI, desaturated, cool).
        private static EnvironmentState RainValues() => RowingLook(
            "6E7A8C", "B4BEC6", "566170", 2.5f,
            "DCE4EC", 0.75f, 30f, 40f, 0.15f, 0f,
            "8A97A8", "8E979E", "3A4450", 40f, 260f,
            "D6E2F0", 0.9f, 1.8f, 0.25f, 2.2f, 0.08f, 0.12f);

        // Region 3 - fog: pale blue-gray, low contrast, near dense fog (8-55 m); only a pale hint of the overcast
        // above the fog, fading in high up.
        private static EnvironmentState FogValues() => RowingLook(
            "A7B3C0", "C9D1D8", "A7B3C0", 1.2f,
            "E6EBF0", 0.7f, 35f, -30f, 0.05f, 0f,
            "AEB8C4", "B5BEC6", "5E6A76", 8f, 55f,
            "F2F6FA", 0.45f, 2f, 0.2f, 1.4f, 0.2f, 0.05f);

        // Region 4 - wind and swell: slate blue, broken cloud moving faster; the HDRI's high noon sun is painted over
        // (the look's sun is at 25 deg). Direction and fill measured on "Noon (Cloudy)" in RowingGame.
        private static EnvironmentState WindValues()
        {
            EnvironmentState s = RowingLook(
                "4F6587", "C6D0D8", "3E4D63", 2.5f,
                "F2F0E6", 1f, 25f, 120f, 0.35f, 0.7f,
                "7F92B0", "A4AEB8", "32404F", 70f, 380f,
                "EEF4FF", 0.9f, 0.95f, 0.85f, 1f, 0.08f, 0.35f);
            s.CloudHideDir = new Vector3(0f, 0.909f, -0.418f);
            s.CloudHideFill = new Vector3(0.117f, 0.148f, 0.246f);
            s.CloudHideRadius = 7f;
            return s;
        }

        // Region 5 - storm passing: deep teal and charcoal, the overcast pushed down to charcoal-teal.
        private static EnvironmentState StormValues() => RowingLook(
            "2B3338", "4E6466", "232B2F", 2.5f,
            "A9C2C4", 0.45f, 40f, 200f, 0.05f, 0f,
            "4C5E62", "46565A", "1E2629", 30f, 220f,
            "8AA6A8", 0.92f, 1.6f, 0.2f, 2.4f, 0.06f, 0.25f);

        // Region 6 - clear night after the storm: night blue, silver moonlight; the night HDRI (clouds + stars) with its
        // painted moon hidden - the look has its own moon disc lower down - plus the star dome.
        private static EnvironmentState ClearNightValues()
        {
            EnvironmentState s = RowingLook(
                "0E1730", "2A3A5E", "0B1226", 2.5f,
                "B8C8E8", 0.55f, 32f, 150f, 0.25f, 0.5f,
                "3A4C78", "2E3B5C", "10182C", 80f, 420f,
                "A8BCE8", 0.9f, 6.5f, 0.5f, 1.2f, 0.05f, 0.06f);
            s.CloudHideDir = new Vector3(0f, 0.831f, -0.556f);
            s.CloudHideFill = new Vector3(0f, 0.01f, 0.035f);
            s.CloudHideRadius = 5f;
            s.StarDome = 1f;
            s.MoonDisc = 1f;
            return s;
        }

        // Region 7 - starry night: the galaxy HDRI, cooled and dimmed, not yawed (RowingGame: yaw 0); star dome, no moon.
        // Fog 150-700 m as in RowingGame: past this game's 600 m far plane, so the far water is not fully fogged.
        private static EnvironmentState StarryNightValues()
        {
            EnvironmentState s = RowingLook(
                "070C1E", "1C2748", "060A18", 2.5f,
                "9FB0D8", 0.4f, 50f, -140f, 0.1f, 0f,
                "2C3A62", "222D4C", "0A1022", 150f, 700f,
                "8C9EE0", 0.7f, 3f, 0.35f, 1f, 0.05f, 0.03f);
            s.CloudYaw = 0f;
            s.StarDome = 1f;
            return s;
        }
    }
}

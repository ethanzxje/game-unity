using UnityEngine;
using UnityEngine.Rendering;

namespace MyVrGame.Environment
{
    /// <summary>
    /// Writes an <see cref="EnvironmentState"/> to the sky material (<c>MyVrGame/SkyGradient</c>), the sun light and
    /// <see cref="RenderSettings"/> (fog, ambient, environment reflection). Used by <see cref="EnvironmentApplier"/> at
    /// runtime and by the builders in the Editor, so both write the same values. Property IDs are cached: 0 B per call.
    /// </summary>
    public static class EnvironmentWriter
    {
        public const string SkyShaderName = "MyVrGame/SkyGradient";
        public const string CloudsKeyword = "_CLOUDS";
        public const string StarsKeyword = "_STARS";
        public const string PhotoCloudsKeyword = "_CLOUDS_PHOTO";

        private static readonly int CoastalGrade = Shader.PropertyToID("_CoastalGrade");
        public static readonly int TopColor = Shader.PropertyToID("_TopColor");
        public static readonly int HorizonColor = Shader.PropertyToID("_HorizonColor");
        public static readonly int BottomColor = Shader.PropertyToID("_BottomColor");
        public static readonly int HorizonSharpness = Shader.PropertyToID("_HorizonSharpness");
        public static readonly int SunColor = Shader.PropertyToID("_SunColor");
        public static readonly int SunDirection = Shader.PropertyToID("_SunDirection");
        public static readonly int SunSize = Shader.PropertyToID("_SunSize");
        public static readonly int SunHalo = Shader.PropertyToID("_SunHalo");
        public static readonly int SunDiskColor = Shader.PropertyToID("_SunDiskColor");
        public static readonly int SunDiskCos = Shader.PropertyToID("_SunDiskCos");
        public static readonly int AntiSunColor = Shader.PropertyToID("_AntiSunColor");
        public static readonly int CloudLit = Shader.PropertyToID("_CloudLit");
        public static readonly int CloudShade = Shader.PropertyToID("_CloudShade");
        public static readonly int CloudCoverage = Shader.PropertyToID("_CloudCoverage");
        public static readonly int CloudOpacity = Shader.PropertyToID("_CloudOpacity");
        public static readonly int CloudFade = Shader.PropertyToID("_CloudFade");
        public static readonly int CloudSilver = Shader.PropertyToID("_CloudSilver");
        public static readonly int StarBrightness = Shader.PropertyToID("_StarBrightness");
        public static readonly int CloudYaw = Shader.PropertyToID("_CloudYaw");
        public static readonly int CloudExposure = Shader.PropertyToID("_CloudExposure");
        public static readonly int CloudSaturation = Shader.PropertyToID("_CloudSaturation");
        public static readonly int CloudContrast = Shader.PropertyToID("_CloudContrast");
        public static readonly int CloudSpeed = Shader.PropertyToID("_CloudSpeed");
        public static readonly int CloudCube = Shader.PropertyToID("_CloudCube");
        public static readonly int CloudHole = Shader.PropertyToID("_CloudHole");
        public static readonly int CloudHoleOuter = Shader.PropertyToID("_CloudHoleOuter");
        public static readonly int CloudHoleColor = Shader.PropertyToID("_CloudHoleColor");

        /// <summary>Every property id the writer sets (tests check the shader has each one).</summary>
        public static readonly string[] PropertyNames =
        {
            "_TopColor", "_HorizonColor", "_BottomColor", "_HorizonSharpness", "_SunColor", "_SunDirection", "_SunSize",
            "_SunHalo", "_SunDiskColor", "_SunDiskCos", "_AntiSunColor", "_CloudLit", "_CloudShade", "_CloudCoverage",
            "_CloudOpacity", "_CloudFade", "_CloudSilver", "_StarBrightness", "_CloudYaw", "_CloudExposure",
            "_CloudSaturation", "_CloudContrast", "_CloudSpeed", "_CloudCube", "_CloudHole", "_CloudHoleOuter",
            "_CloudHoleColor",
        };

        /// <summary>
        /// Sky material values for <paramref name="s"/>; the stars keyword follows <c>Stars &gt; 0</c>.
        /// <paramref name="cloudSky"/> = the preset's HDRI for the photo cloud layer (null: the material keeps its own).
        /// </summary>
        public static void WriteSky(Material sky, in EnvironmentState s, Cubemap cloudSky = null)
        {
            sky.SetColor(TopColor, s.SkyTop);
            sky.SetColor(HorizonColor, s.SkyHorizon);
            sky.SetColor(BottomColor, s.SkyBelowHorizon);
            sky.SetFloat(HorizonSharpness, s.HorizonSharpness);
            Color glow = s.SunGlowColor;
            glow.a = s.SunGlow;
            sky.SetColor(SunColor, glow);
            Vector3 d = SunMath.TowardSun(s.SunElevation, s.SunAzimuth);
            sky.SetVector(SunDirection, new Vector4(d.x, d.y, d.z, 0f));
            sky.SetFloat(SunSize, s.SunGlowSize);
            sky.SetFloat(SunHalo, s.SunHalo);
            Color disk = s.SunDiskColor;
            disk.a = s.SunDisk;
            sky.SetColor(SunDiskColor, disk);
            Vector2 cos = SunMath.DiskCosines(s.SunDiskSize);
            sky.SetVector(SunDiskCos, new Vector4(cos.x, cos.y, 0f, 0f));
            Color anti = s.AntiSunColor;
            anti.a = s.AntiSun;
            sky.SetColor(AntiSunColor, anti);
            sky.SetColor(CloudLit, s.CloudLit);
            sky.SetColor(CloudShade, s.CloudShade);
            sky.SetFloat(CloudCoverage, s.CloudCoverage);
            sky.SetFloat(CloudOpacity, s.CloudOpacity);
            sky.SetFloat(CloudFade, s.CloudFade);
            sky.SetFloat(CloudSilver, s.CloudSilver);
            sky.SetFloat(CloudYaw, s.CloudYaw);
            sky.SetFloat(CloudExposure, s.CloudExposure);
            sky.SetFloat(CloudSaturation, s.CloudSaturation);
            sky.SetFloat(CloudContrast, s.CloudContrast);
            sky.SetFloat(CloudSpeed, s.CloudSpeed);
            // Clearing over the HDRI's painted sun / moon (RowingGame WeatherLook.ApplyClouds): full inside the radius,
            // soft out to 1.6 x radius; cosines >= 2 switch it off in the shader.
            bool hide = s.CloudHideDir.sqrMagnitude > 1e-6f;
            Vector3 holeDir = hide ? s.CloudHideDir.normalized : Vector3.up;
            Vector2 holeCos = SunMath.HoleCosines(hide, s.CloudHideRadius);
            sky.SetVector(CloudHole, new Vector4(holeDir.x, holeDir.y, holeDir.z, holeCos.x));
            sky.SetFloat(CloudHoleOuter, holeCos.y);
            // A vector, not a color: the fill is linear HDRI data and must not be gamma-converted.
            sky.SetVector(CloudHoleColor, new Vector4(s.CloudHideFill.x, s.CloudHideFill.y, s.CloudHideFill.z, 0f));
            if (cloudSky != null && s.UsesPhotoClouds)
            {
                sky.SetTexture(CloudCube, cloudSky);
            }
            sky.SetFloat(StarBrightness, s.Stars);
            if (sky.shader != keywordShader)
            {
                keywordShader = sky.shader;
                starsKeyword = new LocalKeyword(keywordShader, StarsKeyword);
                photoKeyword = new LocalKeyword(keywordShader, PhotoCloudsKeyword);
            }
            bool starsOn = s.Stars > 0f;
            if (sky.IsKeywordEnabled(starsKeyword) != starsOn)
            {
                sky.SetKeyword(starsKeyword, starsOn);
            }
            bool photoOn = s.UsesPhotoClouds;
            if (sky.IsKeywordEnabled(photoKeyword) != photoOn)
            {
                sky.SetKeyword(photoKeyword, photoOn);
            }
        }

        private static Shader keywordShader;
        private static LocalKeyword starsKeyword;
        private static LocalKeyword photoKeyword;

        /// <summary>Sun light: rotation, color, intensity, shadow strength.</summary>
        public static void WriteSun(Light sun, in EnvironmentState s)
        {
            sun.transform.rotation = SunMath.LightRotation(s.SunElevation, s.SunAzimuth);
            sun.color = s.SunLightColor;
            sun.intensity = s.SunIntensity;
            sun.shadowStrength = s.ShadowStrength;
        }

        /// <summary>
        /// Lighting settings of the ACTIVE scene: skybox, sun source, linear fog in the horizon color, trilight ambient,
        /// custom environment reflection (when <paramref name="reflection"/> is set).
        /// </summary>
        public static void WriteRenderSettings(in EnvironmentState s, Material sky, Light sun, Cubemap reflection)
        {
            Shader.SetGlobalFloat(CoastalGrade, s.CoastalGrade);
            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = s.FogColor;
            RenderSettings.fogStartDistance = s.FogStart;
            RenderSettings.fogEndDistance = s.FogEnd;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = s.AmbientSky;
            RenderSettings.ambientEquatorColor = s.AmbientEquator;
            RenderSettings.ambientGroundColor = s.AmbientGround;
            RenderSettings.reflectionIntensity = 1f;
            if (reflection != null)
            {
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
                RenderSettings.customReflectionTexture = reflection;
            }
            else
            {
                // Not baked yet: the skybox, never the previous scene's cubemap.
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
                RenderSettings.customReflectionTexture = null;
            }
        }
    }
}

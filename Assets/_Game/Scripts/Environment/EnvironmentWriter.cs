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

        /// <summary>Every property id the writer sets (tests check the shader has each one).</summary>
        public static readonly string[] PropertyNames =
        {
            "_TopColor", "_HorizonColor", "_BottomColor", "_HorizonSharpness", "_SunColor", "_SunDirection", "_SunSize",
            "_SunHalo", "_SunDiskColor", "_SunDiskCos", "_AntiSunColor", "_CloudLit", "_CloudShade", "_CloudCoverage",
            "_CloudOpacity", "_CloudFade", "_CloudSilver", "_StarBrightness", "_CloudYaw",
        };

        /// <summary>Sky material values for <paramref name="s"/>; the stars keyword follows <c>Stars &gt; 0</c>.</summary>
        public static void WriteSky(Material sky, in EnvironmentState s)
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
            sky.SetFloat(StarBrightness, s.Stars);
            if (sky.shader != starsShader)
            {
                starsShader = sky.shader;
                starsKeyword = new LocalKeyword(starsShader, StarsKeyword);
            }
            bool starsOn = s.Stars > 0f;
            if (sky.IsKeywordEnabled(starsKeyword) != starsOn)
            {
                sky.SetKeyword(starsKeyword, starsOn);
            }
        }

        private static Shader starsShader;
        private static LocalKeyword starsKeyword;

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

using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Sky of a content scene, ported from RowingGame (its region 1 "calm dusk": <c>WeatherBuilder.Region01</c> +
    /// <c>WeatherLook.ApplySky</c>): the <c>MyVrGame/SkyGradient</c> skybox (peach horizon → gray-violet top, sun glow
    /// + halo under the scene sun) with the Stylized Skyboxes "Sunset" cloud layer, and linear fog in the horizon color
    /// so the far water melts into the sky (04-art-direction.md "Mist": fog color = the sky's horizon color).
    /// Idempotent: the material values and the cubemap import are rewritten on every run.
    /// </summary>
    public static class SkyBuilder
    {
        public const string SkyShader = "MyVrGame/SkyGradient";
        public const string SkyMaterialPath = RowingPoolBuilder.MaterialsDir + "/M_Sky.mat";
        /// <summary>Cloud layer: <c>Sunset.exr</c> of the free Stylized Skyboxes pack (Staggart Creations, Asset Store EULA).</summary>
        public const string CloudCubePath = SceneBuilder.CodeRoot + "/Art/Textures/Sky/Sky_Sunset.exr";
        /// <summary>Quest budget for the cloud cubemap: ≤ 1024² per face, ASTC 6×6 on Android, no mips.</summary>
        public const int CloudFaceSize = 1024;

        // RowingGame region 1 values (sRGB hex).
        public static readonly Color Top = Hex("7E8DB8");
        public static readonly Color Horizon = Hex("F4C9A6");
        public static readonly Color Bottom = Hex("5C6B8C");
        public const float HorizonSharpness = 2.5f;
        public static readonly Color SunGlowColor = Hex("FFE2B8");
        public const float SunGlow = 0.6f;
        public const float SunHalo = 0.8f;
        public static readonly Color CloudTint = Hex("FFF4F0");
        public const float CloudStrength = 0.8f;
        public const float CloudExposure = 0.9f;
        public const float CloudSaturation = 0.7f;
        public const float CloudContrast = 1f;
        /// <summary>Clouds fade into the gradient by sin(elevation) 0.08 (≈ 4.6°), so the drawn horizon stays the fog color.</summary>
        public const float CloudFade = 0.08f;
        /// <summary>Cloud drift, deg/s: barely moving so the pack's sun glow stays under the scene sun.</summary>
        public const float CloudSpeed = 0.03f;
        public const float FogStart = 60f;
        public const float FogEnd = 320f;
        /// <summary>Face size of the baked sky reflection cubemap (RowingGame: 128).</summary>
        public const int ReflectionSize = 128;
        /// <summary>Baked sky reflections, one per scene (not the scene's own lighting-data folder).</summary>
        public const string ReflectionDir = SceneBuilder.CodeRoot + "/Art/Textures/Sky";

        /// <summary>Build M_Sky for <paramref name="sun"/> and apply skybox + fog to the active (content) scene.</summary>
        public static Material Build(Light sun, StringBuilder log)
        {
            Material sky = BuildMaterial(sun);
            RenderSettings.skybox = sky;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Horizon;
            RenderSettings.fogStartDistance = FogStart;
            RenderSettings.fogEndDistance = FogEnd;
            log.AppendLine($"sky: {SkyMaterialPath} (clouds {CloudCubePath}), fog linear {FogStart}-{FogEnd} m");
            return sky;
        }

        /// <summary>
        /// Sky reflection of the water: without lighting data the scene's environment reflection (<c>unity_SpecCube0</c>,
        /// read by the water's <c>GlossyEnvironmentReflection</c>) is Unity's default blue sky, not M_Sky. A temporary
        /// sky-only probe (culling mask 0, 128², LDR) bakes M_Sky into a cubemap in <see cref="ReflectionDir"/>, which becomes the
        /// scene's custom environment reflection; the probe is then removed. (A probe left in the scene is not used: the
        /// URP asset has the reflection probe atlas on, which only feeds shaders with probe blending; the water has none.)
        /// Call after the scene was saved once (it needs a name), then save it again.
        /// </summary>
        public static Cubemap BuildReflection(UnityEngine.SceneManagement.Scene scene, StringBuilder log)
        {
            var go = new GameObject("SkyReflectionBake", typeof(ReflectionProbe));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = new Vector3(0f, 2f, 0f);
            var rp = go.GetComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Baked;
            rp.resolution = ReflectionSize;
            rp.hdr = false;
            rp.clearFlags = ReflectionProbeClearFlags.Skybox;
            rp.cullingMask = 0;
            rp.nearClipPlane = 0.5f;
            rp.farClipPlane = 1000f;
            BuilderUtil.EnsureFolder(ReflectionDir);
            string path = ReflectionDir + "/SkyReflection_" + scene.name + ".png";
            // The cloud drift runs on _Time: freeze it for the bake, or the cubemap depends on how long the Editor has
            // been open (asset churn, and a sky that does not match the drawn one at t = 0).
            Material sky = RenderSettings.skybox;
            float speed = sky != null ? sky.GetFloat("_CloudSpeed") : 0f;
            bool baked;
            try
            {
                if (sky != null)
                {
                    sky.SetFloat("_CloudSpeed", 0f);
                }
                baked = Lightmapping.BakeReflectionProbe(rp, path);
            }
            finally
            {
                if (sky != null)
                {
                    sky.SetFloat("_CloudSpeed", speed);
                    EditorUtility.SetDirty(sky);
                }
                Object.DestroyImmediate(go);
            }
            if (!baked)
            {
                throw new System.InvalidOperationException("sky reflection bake failed: " + path);
            }
            var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(path);
            if (cube == null)
            {
                throw new System.InvalidOperationException(path + " did not import as a cubemap.");
            }
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = cube;
            RenderSettings.reflectionIntensity = 1f;
            AssetDatabase.SaveAssets();
            log.AppendLine($"sky reflection: {path} ({ReflectionSize}², sky only, scene environment reflection)");
            return cube;
        }

        public static Material BuildMaterial(Light sun)
        {
            Shader shader = Shader.Find(SkyShader);
            if (shader == null)
            {
                throw new System.InvalidOperationException(SkyShader + " not found.");
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SkyMaterialPath);
            if (mat == null)
            {
                BuilderUtil.EnsureFolder(RowingPoolBuilder.MaterialsDir);
                mat = new Material(shader) { name = "M_Sky" };
                AssetDatabase.CreateAsset(mat, SkyMaterialPath);
            }
            mat.shader = shader;
            mat.SetColor("_TopColor", Top);
            mat.SetColor("_HorizonColor", Horizon);
            mat.SetColor("_BottomColor", Bottom);
            mat.SetFloat("_HorizonSharpness", HorizonSharpness);
            Color glow = SunGlowColor;
            glow.a = SunGlow;
            mat.SetColor("_SunColor", glow);
            mat.SetFloat("_SunHalo", SunHalo);
            Vector3 towardSun = -sun.transform.forward;
            mat.SetVector("_SunDirection", new Vector4(towardSun.x, towardSun.y, towardSun.z, 0f));

            mat.SetTexture("_CloudCube", CloudCube());
            mat.SetFloat("_Clouds", 1f);
            mat.EnableKeyword("_CLOUDS");
            mat.SetColor("_CloudTint", CloudTint);
            mat.SetFloat("_CloudStrength", CloudStrength);
            mat.SetFloat("_CloudExposure", CloudExposure);
            mat.SetFloat("_CloudSaturation", CloudSaturation);
            mat.SetFloat("_CloudContrast", CloudContrast);
            mat.SetFloat("_CloudFade", CloudFade);
            mat.SetFloat("_CloudYaw", CloudYawUnderSun(sun.transform.eulerAngles.y));
            mat.SetFloat("_CloudSpeed", CloudSpeed);
            // The Sunset pack sun is wanted (it sits under the scene sun): no painted-over hole (cosines ≥ 2 = off).
            mat.SetVector("_CloudHole", new Vector4(0f, 1f, 0f, 3f));
            mat.SetFloat("_CloudHoleOuter", 2f);
            mat.SetVector("_CloudHoleColor", Vector4.zero);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Yaw of the cloud cubemap that puts the pack's painted sun (−Z after import, measured in RowingGame) under a
        /// directional light with world yaw <paramref name="sunLightYaw"/> (the light points away from the sun, so the
        /// sun is at azimuth yaw − 180° and the pack needs (yaw − 180°) − 180° ≡ yaw).
        /// </summary>
        public static float CloudYawUnderSun(float sunLightYaw) => Mathf.Repeat(sunLightYaw, 360f);

        /// <summary>Load the cloud cubemap, first setting its import for Quest (cube, no mips, clamp, ≤ 1024² per face,
        /// ASTC 6×6 on Android: stored RGBM, decoded in the shader). Reimports only when a setting differs.</summary>
        public static Cubemap CloudCube()
        {
            var ti = AssetImporter.GetAtPath(CloudCubePath) as TextureImporter;
            if (ti == null)
            {
                throw new System.InvalidOperationException(CloudCubePath + " not found.");
            }
            bool dirty = false;
            if (ti.textureShape != TextureImporterShape.TextureCube) { ti.textureShape = TextureImporterShape.TextureCube; dirty = true; }
            if (ti.mipmapEnabled) { ti.mipmapEnabled = false; dirty = true; }
            if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (ti.maxTextureSize != CloudFaceSize) { ti.maxTextureSize = CloudFaceSize; dirty = true; }
            dirty |= Override(ti, "Android", TextureImporterFormat.ASTC_6x6);
            dirty |= Override(ti, "Standalone", TextureImporterFormat.Automatic);
            if (dirty)
            {
                ti.SaveAndReimport();
            }
            var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(CloudCubePath);
            if (cube == null)
            {
                throw new System.InvalidOperationException(CloudCubePath + " did not import as a cubemap.");
            }
            return cube;
        }

        private static bool Override(TextureImporter ti, string platform, TextureImporterFormat format)
        {
            TextureImporterPlatformSettings ps = ti.GetPlatformTextureSettings(platform);
            if (ps.overridden && ps.maxTextureSize == CloudFaceSize && ps.format == format)
            {
                return false;
            }
            ps.overridden = true;
            ps.maxTextureSize = CloudFaceSize;
            ps.format = format;
            ti.SetPlatformTextureSettings(ps);
            return true;
        }

        private static Color Hex(string hex)
        {
            if (!ColorUtility.TryParseHtmlString("#" + hex, out Color c))
            {
                throw new System.ArgumentException("bad hex " + hex);
            }
            return c;
        }
    }
}

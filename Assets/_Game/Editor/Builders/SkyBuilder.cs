using System.Text;
using MyVrGame.Environment;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// The sky material and its sky-only reflection bake. The sky (<c>MyVrGame/SkyGradient</c>) started as a port of
    /// RowingGame's region 1 "calm dusk"; since the time-of-day pass its look comes from a <see cref="TimeOfDayPreset"/>
    /// (values: <see cref="TimeOfDayBuilder"/>), and the cloud layer is a relit cloud mask
    /// (<see cref="CloudMaskPath"/>, made from the Stylized Skyboxes "Sunset" HDRI by <c>tools/art/cloud_mask.py</c>).
    /// This builder sets what does not change per preset: shader, cloud textures and their Quest import; and it
    /// builds the night sky props (star dome, moon disc) of RowingGame's night looks.
    /// Idempotent.
    /// </summary>
    public static class SkyBuilder
    {
        public const string SkyShader = EnvironmentWriter.SkyShaderName;
        public const string SkyMaterialPath = RowingPoolBuilder.MaterialsDir + "/M_Sky.mat";
        public const string SkyTexturesDir = SceneBuilder.CodeRoot + "/Art/Textures/Sky";
        /// <summary>Source of the cloud mask and the photo cloud layer (<c>_CloudCube</c>, presets with
        /// <c>CloudPhoto</c>: RowingGame's sunset look): <c>Sunset.exr</c> of the free Stylized Skyboxes pack
        /// (Staggart Creations, Asset Store EULA).</summary>
        public const string CloudSourcePath = SkyTexturesDir + "/Sky_Sunset.exr";
        /// <summary>The other Stylized Skyboxes HDRIs RowingGame's looks use as their cloud layer (regions 2-7, copied
        /// from that project 2026-12-12): overcast (rain, fog, storm), broken cloud (wind), night, starry night.</summary>
        public const string OvercastSkyPath = SkyTexturesDir + "/Sky_NoonOvercast.exr";
        public const string CloudySkyPath = SkyTexturesDir + "/Sky_NoonCloudy.exr";
        public const string NightSkyPath = SkyTexturesDir + "/Sky_Night.exr";
        public const string GalaxySkyPath = SkyTexturesDir + "/Sky_NightGalaxy.exr";
        /// <summary>RowingGame's night sky props (regions 6-7): star dome and moon disc meshes, its palette atlas and
        /// the unlit, unfogged prop shader.</summary>
        public const string SkyModelsDir = SceneBuilder.CodeRoot + "/Art/Models/Sky";
        public const string StarDomeModelPath = SkyModelsDir + "/StarDome.fbx";
        public const string MoonModelPath = SkyModelsDir + "/Moon.fbx";
        public const string PalettePath = SkyTexturesDir + "/Sky_Palette.png";
        public const string SkyPropShader = "MyVrGame/SkyProp";
        public const string SkyPropMaterialPath = RowingPoolBuilder.MaterialsDir + "/M_SkyProp.mat";
        public const string NightSkyName = "NightSky";
        /// <summary>Brightness of the night sky props (RowingGame: 1.3).</summary>
        public const float SkyPropIntensity = 1.3f;
        /// <summary>Cloud mask (R density, G shading), lat-long PNG imported as a cubemap.</summary>
        public const string CloudMaskPath = SkyTexturesDir + "/Sky_CloudMask.png";
        /// <summary>Quest budget for the cloud mask: ≤ 1024² per face, ASTC 6×6 on Android, no mips (always magnified).</summary>
        public const int CloudFaceSize = 1024;
        /// <summary>Cloud drift, deg/s: barely moving.</summary>
        public const float CloudSpeed = 0.03f;
        /// <summary>Face size of the baked sky reflection cubemaps (RowingGame: 128).</summary>
        public const int ReflectionSize = 128;
        /// <summary>The sky-only reflection before the time-of-day pass (one per scene); removed by the builder.</summary>
        public const string LegacyReflectionPath = SkyTexturesDir + "/SkyReflection_RowingPool.png";

        /// <summary>Path of the baked sky-only reflection of one preset (sky only: the same in every scene).</summary>
        public static string ReflectionPath(string presetName) => SkyTexturesDir + "/SkyReflection_" + presetName + ".png";

        /// <summary>Create or update M_Sky: shader, cloud mask, drift. Preset values are written by <see cref="EnvironmentWriter"/>.</summary>
        public static Material BuildMaterial()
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
            mat.SetTexture("_CloudMask", CloudMask());
            mat.SetTexture("_CloudCube", PhotoCloudCube());
            mat.SetFloat("_Clouds", 1f);
            mat.EnableKeyword(EnvironmentWriter.CloudsKeyword);
            mat.SetFloat("_CloudSpeed", CloudSpeed); // the default; each preset writes its own (EnvironmentWriter)
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Bake the current skybox (<see cref="RenderSettings.skybox"/>) into a sky-only cubemap at
        /// <paramref name="path"/>: a temporary probe (culling mask 0, 128², LDR) that is removed again. The cloud drift
        /// is frozen for the bake so the result does not depend on how long the Editor has been open. The scene's own
        /// environment reflection is not changed here (EnvironmentWriter sets it from the preset).
        /// </summary>
        public static Cubemap BakeSkyReflection(UnityEngine.SceneManagement.Scene scene, string path)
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
            BuilderUtil.EnsureFolder(SkyTexturesDir);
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
            return cube;
        }

        /// <summary>Remove the pre-time-of-day per-scene reflection if it is still there.</summary>
        public static void RemoveLegacyReflection(StringBuilder log)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(LegacyReflectionPath) != null && AssetDatabase.DeleteAsset(LegacyReflectionPath))
            {
                log.AppendLine("sky: removed " + LegacyReflectionPath + " (replaced by one reflection per preset)");
            }
        }

        /// <summary>Load the cloud mask, first setting its import for Quest (cube from lat-long, linear data, no mips,
        /// clamp, ≤ 1024² per face, ASTC 6×6 on Android). Reimports only when a setting differs.</summary>
        public static Cubemap CloudMask() => CloudMask(CloudMaskPath);

        /// <summary>Same import as <see cref="CloudMask()"/> for another lat-long cloud mask (e.g. the Sea1 layers).</summary>
        public static Cubemap CloudMask(string maskPath)
        {
            var ti = AssetImporter.GetAtPath(maskPath) as TextureImporter;
            if (ti == null)
            {
                throw new System.InvalidOperationException(maskPath + " not found.");
            }
            bool dirty = false;
            if (ti.textureShape != TextureImporterShape.TextureCube) { ti.textureShape = TextureImporterShape.TextureCube; dirty = true; }
            if (ti.sRGBTexture) { ti.sRGBTexture = false; dirty = true; }
            if (ti.mipmapEnabled) { ti.mipmapEnabled = false; dirty = true; }
            if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (ti.alphaSource != TextureImporterAlphaSource.None) { ti.alphaSource = TextureImporterAlphaSource.None; dirty = true; }
            if (ti.maxTextureSize != CloudFaceSize) { ti.maxTextureSize = CloudFaceSize; dirty = true; }
            dirty |= Override(ti, "Android", TextureImporterFormat.ASTC_6x6);
            dirty |= Override(ti, "Standalone", TextureImporterFormat.Automatic);
            if (dirty)
            {
                ti.SaveAndReimport();
            }
            var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(maskPath);
            if (cube == null)
            {
                throw new System.InvalidOperationException(maskPath + " did not import as a cubemap.");
            }
            return cube;
        }

        /// <summary>
        /// Yaw of the photo cloud cube that puts the HDRI's painted sun (−Z after import, measured in RowingGame) under
        /// a sun at compass <paramref name="sunAzimuth"/> (RowingGame <c>WeatherBuilder.YawUnderSun</c>: azimuth − 180°).
        /// </summary>
        public static float PhotoCloudYawUnderSun(float sunAzimuth) => Mathf.Repeat(sunAzimuth - 180f, 360f);

        /// <summary>Load the HDRI as a cubemap for the photo cloud layer, first setting its import for Quest (cube, no
        /// mips, clamp, ≤ 1024² per face, ASTC 4×4 on Android: stored RGBM, decoded in the shader; 6×6 showed blocks in
        /// the clouds, world look pass 2026-12-15). 1024² already matches the 4096-wide HDRIs' texel density.
        /// Reimports only when a setting differs.</summary>
        public static Cubemap PhotoCloudCube(string path = CloudSourcePath)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
            {
                throw new System.InvalidOperationException(path + " not found.");
            }
            bool dirty = false;
            if (ti.textureShape != TextureImporterShape.TextureCube) { ti.textureShape = TextureImporterShape.TextureCube; dirty = true; }
            if (ti.mipmapEnabled) { ti.mipmapEnabled = false; dirty = true; }
            if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (ti.maxTextureSize != CloudFaceSize) { ti.maxTextureSize = CloudFaceSize; dirty = true; }
            dirty |= Override(ti, "Android", TextureImporterFormat.ASTC_4x4);
            dirty |= Override(ti, "Standalone", TextureImporterFormat.Automatic);
            if (dirty)
            {
                ti.SaveAndReimport();
            }
            var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(path);
            if (cube == null)
            {
                throw new System.InvalidOperationException(path + " did not import as a cubemap.");
            }
            return cube;
        }

        /// <summary>
        /// (Re)create the <c>NightSky</c> root of <paramref name="scene"/>: RowingGame's star dome and moon disc
        /// (unlit <c>MyVrGame/SkyProp</c>, no fog, no shadows), both hidden until a preset shows them
        /// (<see cref="NightSky.Apply"/>), scaled to sit inside this game's far plane.
        /// </summary>
        public static NightSky BuildNightSky(UnityEngine.SceneManagement.Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == NightSkyName)
                {
                    Object.DestroyImmediate(root);
                }
            }
            Material mat = BuildSkyPropMaterial();
            var go = new GameObject(NightSkyName);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.localScale = Vector3.one * NightSky.Scale;
            NightSky night = go.AddComponent<NightSky>();
            Transform dome = SkyProp(go.transform, "StarDome", StarDomeModelPath, mat);
            Transform moon = SkyProp(go.transform, "Moon", MoonModelPath, mat);
            night.Configure(dome.gameObject, moon);
            return night;
        }

        /// <summary>Create or update M_SkyProp: the palette atlas times <see cref="SkyPropIntensity"/>, unlit.</summary>
        public static Material BuildSkyPropMaterial()
        {
            Shader shader = Shader.Find(SkyPropShader);
            if (shader == null)
            {
                throw new System.InvalidOperationException(SkyPropShader + " not found.");
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SkyPropMaterialPath);
            if (mat == null)
            {
                BuilderUtil.EnsureFolder(RowingPoolBuilder.MaterialsDir);
                mat = new Material(shader) { name = "M_SkyProp" };
                AssetDatabase.CreateAsset(mat, SkyPropMaterialPath);
            }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", Palette());
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Intensity", SkyPropIntensity);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>RowingGame's palette atlas (16 px cells must stay exact: point filter, no mips, clamp, ASTC 4×4
        /// ≤ 256 on Android, as in RowingGame's import rules). Reimports only when a setting differs.</summary>
        public static Texture2D Palette()
        {
            var ti = AssetImporter.GetAtPath(PalettePath) as TextureImporter;
            if (ti == null)
            {
                throw new System.InvalidOperationException(PalettePath + " not found.");
            }
            bool dirty = false;
            if (!ti.sRGBTexture) { ti.sRGBTexture = true; dirty = true; }
            if (ti.filterMode != FilterMode.Point) { ti.filterMode = FilterMode.Point; dirty = true; }
            if (ti.mipmapEnabled) { ti.mipmapEnabled = false; dirty = true; }
            if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (ti.npotScale != TextureImporterNPOTScale.None) { ti.npotScale = TextureImporterNPOTScale.None; dirty = true; }
            TextureImporterPlatformSettings ps = ti.GetPlatformTextureSettings("Android");
            if (!ps.overridden || ps.maxTextureSize != 256 || ps.format != TextureImporterFormat.ASTC_4x4)
            {
                ps.overridden = true;
                ps.maxTextureSize = 256;
                ps.format = TextureImporterFormat.ASTC_4x4;
                ti.SetPlatformTextureSettings(ps);
                dirty = true;
            }
            if (dirty)
            {
                ti.SaveAndReimport();
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(PalettePath);
            if (tex == null)
            {
                throw new System.InvalidOperationException(PalettePath + " did not import as a texture.");
            }
            return tex;
        }

        // One sky prop: the model's mesh on a new child (the model's own materials, cameras and lights are not
        // imported), hidden, no shadows, no probes.
        private static Transform SkyProp(Transform parent, string name, string modelPath, Material mat)
        {
            var mi = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (mi == null)
            {
                throw new System.InvalidOperationException(modelPath + " not found.");
            }
            bool dirty = false;
            if (mi.materialImportMode != ModelImporterMaterialImportMode.None) { mi.materialImportMode = ModelImporterMaterialImportMode.None; dirty = true; }
            if (mi.importCameras) { mi.importCameras = false; dirty = true; }
            if (mi.importLights) { mi.importLights = false; dirty = true; }
            if (mi.isReadable) { mi.isReadable = false; dirty = true; }
            if (mi.globalScale != 1f) { mi.globalScale = 1f; dirty = true; }
            if (dirty)
            {
                mi.SaveAndReimport();
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            MeshFilter source = model != null ? model.GetComponentInChildren<MeshFilter>() : null;
            if (source == null || source.sharedMesh == null)
            {
                throw new System.InvalidOperationException(modelPath + " has no mesh.");
            }
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            go.SetActive(false);
            return go.transform;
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
    }
}

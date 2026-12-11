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
    /// This builder sets what does not change per preset: shader, cloud texture and its Quest import, cloud drift.
    /// Idempotent.
    /// </summary>
    public static class SkyBuilder
    {
        public const string SkyShader = EnvironmentWriter.SkyShaderName;
        public const string SkyMaterialPath = RowingPoolBuilder.MaterialsDir + "/M_Sky.mat";
        public const string SkyTexturesDir = SceneBuilder.CodeRoot + "/Art/Textures/Sky";
        /// <summary>Source of the cloud mask: <c>Sunset.exr</c> of the free Stylized Skyboxes pack (Staggart Creations, Asset Store EULA). Not used by any material.</summary>
        public const string CloudSourcePath = SkyTexturesDir + "/Sky_Sunset.exr";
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
            mat.SetFloat("_Clouds", 1f);
            mat.EnableKeyword(EnvironmentWriter.CloudsKeyword);
            mat.SetFloat("_CloudSpeed", CloudSpeed);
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
        public static Cubemap CloudMask()
        {
            var ti = AssetImporter.GetAtPath(CloudMaskPath) as TextureImporter;
            if (ti == null)
            {
                throw new System.InvalidOperationException(CloudMaskPath + " not found (tools/art/cloud_mask.py).");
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
            var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(CloudMaskPath);
            if (cube == null)
            {
                throw new System.InvalidOperationException(CloudMaskPath + " did not import as a cubemap.");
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
    }
}

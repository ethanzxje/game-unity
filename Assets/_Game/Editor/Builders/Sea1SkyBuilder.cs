using System;
using System.IO;
using System.Threading.Tasks;
using MyVrGame.Environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Sea1 Showcase sky: replaces the Sea1 sky's cloud mask (derived from an Asset Store HDRI) with project-owned
    /// painted layers from <see cref="Sea1CloudLayers"/> (low cumulus belt, mid fleece, high cirrus), shaded toward the
    /// scene sun. The gallery samples this same mask in its rotated frame. Follow this with <c>Sea1LightingBuilder.Bake()</c>,
    /// <c>Sea1ShelvesBuilder.RefreshShowcaseWater()</c> and <c>LampRoomFinishBuilder.Refresh(true)</c> separately.
    /// </summary>
    public static class Sea1SkyBuilder
    {
        public const string MaskPath = SkyBuilder.SkyTexturesDir + "/Sky_Sea1CloudLayers.png";
        public static string SkyMaterialPath => ReferenceCoastBuilder.MaterialRoot + "/M_" + ReferenceCoastBuilder.SeaPreset + "Sky.mat";
        public const int Width = 2048, Height = 1024;

        public static string Apply()
        {
            BuilderUtil.RefuseDirtyScenes();
            Scene scene = SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(Sea1Builder.ScenePath, OpenSceneMode.Single);
            var sky = AssetDatabase.LoadAssetAtPath<Material>(SkyMaterialPath);
            if (sky == null) throw new InvalidOperationException("Missing " + SkyMaterialPath + " (run ReferenceCoastBuilder first).");
            if (RenderSettings.skybox != sky) throw new InvalidOperationException("Sea1 does not use " + SkyMaterialPath);
            // EncodeDensity puts clear sky just under the Sea1 threshold (1 - coverage): a different coverage needs a new encoding.
            if (Mathf.Abs(sky.GetFloat("_CloudCoverage") - Sea1CloudLayers.DesignCoverage) > 1e-3f)
                throw new InvalidOperationException($"Sea1 sky coverage {sky.GetFloat("_CloudCoverage")} != {Sea1CloudLayers.DesignCoverage}.");
            Light sunLight = RenderSettings.sun;
            if (sunLight == null) throw new InvalidOperationException("Sea1 has no sun.");

            // The shader turns world directions into mask space by the cloud yaw (SkyGradient vert): do the same to the sun.
            float a = sky.GetFloat("_CloudYaw") * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
            Vector3 w = -sunLight.transform.forward;
            Vector3 sun = new Vector3(c * w.x - s * w.z, w.y, s * w.x + c * w.z).normalized;

            var px = new Color32[Width * Height];
            Parallel.For(0, Height / 2 + 1, y =>
            {
                for (int x = 0; x < Width; x++)
                {
                    Vector3 d = Sea1CloudLayers.LatLongDirection(x, y, Width, Height);
                    float dens = Sea1CloudLayers.Density(d);
                    float shade = dens > 0.01f ? Sea1CloudLayers.Shade(d, sun) : 0.5f;
                    // PNG rows run bottom-up in Texture2D: lat-long row y (top = 0) goes to row Height-1-y.
                    px[(Height - 1 - y) * Width + x] = new Color32((byte)(Sea1CloudLayers.EncodeDensity(dens) * 255f + .5f), (byte)(shade * 255f + .5f), 0, 255);
                }
            });
            for (int y = Height / 2 + 1; y < Height; y++)
            for (int x = 0; x < Width; x++)
                px[(Height - 1 - y) * Width + x] = new Color32(0, 128, 0, 255);

            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false, true);
            tex.SetPixels32(px);
            string full = Path.Combine(Directory.GetCurrentDirectory(), MaskPath);
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            bool changed = !File.Exists(full) || !File.ReadAllBytes(full).AsSpan().SequenceEqual(png);
            if (changed)
            {
                File.WriteAllBytes(full, png);
                AssetDatabase.ImportAsset(MaskPath, ImportAssetOptions.ForceSynchronousImport);
            }
            Cubemap mask = SkyBuilder.CloudMask(MaskPath);
            sky.SetTexture("_CloudMask", mask);
            EditorUtility.SetDirty(sky);
            AssetDatabase.SaveAssets();
            Cubemap reflection = SkyBuilder.BakeSkyReflection(scene, SkyBuilder.ReflectionPath(ReferenceCoastBuilder.SeaPreset));
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Sea1.");
            return $"Sea1 sky: cloud layers {Width}x{Height} ({(changed ? "rewritten" : "unchanged")}), sun in mask space {sun:F3}, " +
                   $"reflection {(reflection != null ? reflection.name : "none")}.";
        }
    }
}

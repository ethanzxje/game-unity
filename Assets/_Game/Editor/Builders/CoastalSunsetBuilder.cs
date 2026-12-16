using System;
using System.Text;
using MyVrGame.Environment;
using MyVrGame.Water;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>The crossing and tower see the same sunset in their respective coordinate frames.</summary>
    public static class CoastalSunsetBuilder
    {
        public const string SeaPreset = "Sea1CoastalSunset";
        public const string GalleryPreset = "LampGallerySunset";
        public const float GalleryAzimuth = 270f;
        public const float LighthouseYaw = Sea1Builder.StartYaw + 180f;
        public const float SeaAzimuth = GalleryAzimuth + LighthouseYaw - 360f;
        public const float Elevation = 12.5f;
        public const string Materials = WaterSurfaceBuilder.MaterialsDir + "/CoastalSunset";
        public const string WaterMaterial = Materials + "/M_Sea1PelagicSunset.mat";
        public const string HomeCube = WaterSurfaceBuilder.TexturesDir + "/T_Sea1SunsetHome.png";
        public const string KeeperCube = WaterSurfaceBuilder.TexturesDir + "/T_Sea1SunsetKeeper.png";

        public static EnvironmentState Values(bool gallery)
        {
            var s = TimeOfDayBuilder.Values(TimeOfDayBuilder.SunsetCool);
            s.SunElevation = Elevation;
            s.SunAzimuth = gallery ? GalleryAzimuth : SeaAzimuth;
            s.SunLightColor = new Color32(255, 199, 147, 255);
            s.SunIntensity = gallery ? .86f : .97f;
            s.ShadowStrength = .78f;
            s.SkyTop = new Color32(91, 118, 170, 255);
            s.SkyHorizon = new Color32(179, 141, 136, 255);
            s.SkyBelowHorizon = new Color32(69, 82, 114, 255);
            s.HorizonSharpness = 2.38f;
            s.SunGlowColor = new Color32(255, 161, 96, 255);
            s.SunGlow = .46f;
            s.SunGlowSize = 16f;
            s.SunHalo = .45f;
            s.SunDiskColor = new Color32(255, 229, 173, 255);
            s.SunDisk = 1.15f;
            s.SunDiskSize = 1.16f;
            s.AntiSunColor = new Color32(213, 158, 169, 255);
            s.AntiSun = .30f;
            // Relit mask has no pre-painted disk; orient its shape in the same world frame in both scenes.
            s.CloudPhoto = 0f;
            s.CloudLit = new Color32(218, 161, 137, 255);
            s.CloudShade = new Color32(86, 89, 129, 255);
            s.CloudCoverage = .39f;
            s.CloudOpacity = .68f;
            s.CloudFade = .082f;
            s.CloudSilver = .34f;
            s.CloudYaw = gallery ? 103f : 238f;
            s.Stars = 0f;
            s.StarDome = 0f;
            s.MoonDisc = 0f;
            s.AmbientSky = gallery ? new Color32(128, 143, 178, 255) : new Color32(142, 159, 196, 255);
            s.AmbientEquator = gallery ? new Color32(108, 105, 132, 255) : new Color32(120, 123, 160, 255);
            s.AmbientGround = gallery ? new Color32(61, 53, 65, 255) : new Color32(54, 65, 92, 255);
            s.FogStart = gallery ? 75f : 58f;
            s.FogEnd = gallery ? 390f : 330f;
            return s;
        }

        public static string RefreshSea()
        {
            BuilderUtil.RefuseDirtyScenes();
            Scene scene = SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(Sea1Builder.ScenePath, OpenSceneMode.Single);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name != "World") continue;
                var log = new StringBuilder();
                ApplySea(scene, root.transform, log);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save sunset Sea1.");
                AssetDatabase.SaveAssets();
                return log.ToString();
            }
            throw new InvalidOperationException("Missing Sea1 World.");
        }

        public static void ApplySea(Scene scene, Transform world, StringBuilder log)
        {
            Light sun = CoastalNightBuilder.NamedSun(scene);
            CoastalNightBuilder.InstallLocalSky(scene, sun, SeaPreset, Materials, Values(false), log);
            var markers = world.Find("MoonlitMooringMarkers");
            if (markers != null) UnityEngine.Object.DestroyImmediate(markers.gameObject);

            // Restore the authored sandstone/slate materials without changing archived night materials.
            foreach (Renderer r in world.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    string name = m.name;
                    if (name != "M_Sea1WetStoneMoon" && name != "M_Sea1CoveSandMoon") continue;
                    mats[i] = Load<Material>(WaterSurfaceBuilder.MaterialsDir + "/" + name.Substring(0, name.Length - 4) + ".mat");
                    changed = true;
                }
                if (!changed) continue;
                r.sharedMaterials = mats;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }

            var birds = world.GetComponentInChildren<Sea1Wildlife>(true);
            if (birds != null)
                BuilderUtil.SetRef(birds, "gullMaterial", Load<Material>(Sea1WildlifeBuilder.MaterialPath));

            if (AssetDatabase.LoadAssetAtPath<Cubemap>(HomeCube) == null ||
                AssetDatabase.LoadAssetAtPath<Cubemap>(KeeperCube) == null)
                Sea1ShelvesBuilder.BakeLocalHarbours(scene, world, HomeCube, KeeperCube, log);
            var stock = Load<Material>(Sea1ShelvesBuilder.MaterialPath);
            var water = AssetDatabase.LoadAssetAtPath<Material>(WaterMaterial);
            if (water == null)
            {
                water = new Material(stock) { name = "M_Sea1PelagicSunset" };
                AssetDatabase.CreateAsset(water, WaterMaterial);
            }
            else water.CopyPropertiesFromMaterial(stock);
            water.SetFloat("_CoastalMoon", 0f);
            water.SetTexture("_HomeEnv", Load<Cubemap>(HomeCube));
            water.SetTexture("_KeeperEnv", Load<Cubemap>(KeeperCube));
            Sea1Builder.InScene<WaterSurfaceApplier>(scene).GetComponentInChildren<MeshRenderer>().sharedMaterial = water;
            EditorUtility.SetDirty(water);
            log.AppendLine("Sea1 sunset: separately baked harbour/sky reflections, daytime material response, no night-only dock lamps; water geometry, swell and bed retained.");
        }

        public static void ApplyGallerySky(Scene scene, Transform present, StringBuilder log)
        {
            Light sun = present.Find("Sun").GetComponent<Light>();
            CoastalNightBuilder.InstallLocalSky(scene, sun, GalleryPreset, Materials, Values(true), log);
            CoastalNightBuilder.ClearArchivedGalleryBake(scene, present, sun);
        }

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var item = AssetDatabase.LoadAssetAtPath<T>(path);
            if (item == null) throw new InvalidOperationException("Missing sunset input: " + path);
            return item;
        }
    }
}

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
    /// <summary>The crossing and tower see the same dawn sunlight in their respective coordinate frames.</summary>
    public static class CoastalDawnBuilder
    {
        public const string SeaPreset = "Sea1GoldenDawn";
        public const string GalleryPreset = "LampGalleryDawn";
        public const float GalleryAzimuth = 270f;
        public const float LighthouseYaw = Sea1Builder.StartYaw + 180f;
        public const float SeaAzimuth = GalleryAzimuth + LighthouseYaw - 360f;
        public const float Elevation = 12.5f;
        public const string Materials = WaterSurfaceBuilder.MaterialsDir + "/CoastalDawn";
        public const string WaterMaterial = Materials + "/M_Sea1PelagicDawn.mat";
        public const string HomeCube = WaterSurfaceBuilder.TexturesDir + "/T_Sea1DawnHome.png";
        public const string KeeperCube = WaterSurfaceBuilder.TexturesDir + "/T_Sea1DawnKeeper.png";

        public static EnvironmentState Values(bool gallery)
        {
            var s = TimeOfDayBuilder.Values(TimeOfDayBuilder.Morning);
            s.SunElevation = Elevation;
            s.SunAzimuth = gallery ? GalleryAzimuth : SeaAzimuth;
            s.SunLightColor = new Color32(255, 225, 161, 255);
            s.SunIntensity = gallery ? .91f : .98f;
            s.ShadowStrength = .78f;
            s.SkyTop = new Color32(123, 173, 213, 255);
            s.SkyHorizon = new Color32(208, 198, 171, 255);
            s.SkyBelowHorizon = new Color32(93, 124, 153, 255);
            s.HorizonSharpness = 2.72f;
            s.SunGlowColor = new Color32(255, 212, 119, 255);
            s.SunGlow = .49f;
            s.SunGlowSize = 22f;
            s.SunHalo = .54f;
            s.SunDiskColor = new Color32(255, 244, 189, 255);
            s.SunDisk = 1.15f;
            s.SunDiskSize = 1.16f;
            s.AntiSunColor = new Color32(210, 205, 185, 255);
            s.AntiSun = .15f;
            // Relit mask has no pre-painted disk; orient its shape in the same world frame in both scenes.
            s.CloudPhoto = 0f;
            s.CloudLit = new Color32(229, 216, 192, 255);
            s.CloudShade = new Color32(127, 151, 179, 255);
            s.CloudCoverage = .31f;
            s.CloudOpacity = .63f;
            s.CloudFade = .072f;
            s.CloudSilver = .34f;
            s.CloudYaw = gallery ? 103f : 238f;
            s.Stars = 0f;
            s.StarDome = 0f;
            s.MoonDisc = 0f;
            s.AmbientSky = gallery ? new Color32(135, 159, 188, 255) : new Color32(144, 168, 199, 255);
            s.AmbientEquator = gallery ? new Color32(121, 131, 150, 255) : new Color32(127, 139, 163, 255);
            s.AmbientGround = gallery ? new Color32(61, 53, 65, 255) : new Color32(57, 74, 96, 255);
            s.FogStart = gallery ? 76f : 60f;
            s.FogEnd = gallery ? 415f : 355f;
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
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save dawn Sea1.");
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
                water = new Material(stock) { name = "M_Sea1PelagicDawn" };
                AssetDatabase.CreateAsset(water, WaterMaterial);
            }
            else water.CopyPropertiesFromMaterial(stock);
            water.SetFloat("_CoastalMoon", 0f);
            water.SetTexture("_HomeEnv", Load<Cubemap>(HomeCube));
            water.SetTexture("_KeeperEnv", Load<Cubemap>(KeeperCube));
            Sea1Builder.InScene<WaterSurfaceApplier>(scene).GetComponentInChildren<MeshRenderer>().sharedMaterial = water;
            EditorUtility.SetDirty(water);
            log.AppendLine("Sea1 golden dawn: separately baked harbour/sky reflections, daytime material response, no night-only dock lamps; water geometry, swell and bed retained.");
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
            if (item == null) throw new InvalidOperationException("Missing dawn input: " + path);
            return item;
        }
    }
}

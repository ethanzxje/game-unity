using System.Text;
using MyVrGame.Boat;
using MyVrGame.Environment;
using MyVrGame.Water;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Builders
{
    public static class Sea1ShorelineBuilder
    {
        public const string ProfilePath = WaterSurfaceBuilder.DataDir + "/Sea1DirectionalSwells.asset";
        public const string SandMeshPath = SceneBuilder.CodeRoot + "/Art/Models/Sea1Props/Sea1CoveSand.asset";
        public const string SandMaterialPath = WaterSurfaceBuilder.MaterialsDir + "/M_Sea1CoveSand.mat";
        public const string SandShader = "MyVrGame/Sea1Sand";
        public const string CoastalDay = "Sea1CoastalDay";
        public static Vector3 SandCentre => Sea1Builder.HomeJettyRoot - Sea1Builder.RouteDir * .84f + Sea1Builder.RouteLeft * 5.05f;

        public static void Apply(Scene scene, Transform world, StringBuilder log)
        {
            var profile = BuilderUtil.LoadOrCreate<Sea1SwellProfile>(ProfilePath);
            profile.Configure(new[]
            {
                new WaveComponent(68f, 16.2f, .133f, 0f, .185f),
                new WaveComponent(104f, 11.35f, .103f, 0f, .571f),
                new WaveComponent(30f, 8.10f, .069f, 0f, .393f),
                new WaveComponent(148f, 6.75f, .053f, 0f, .731f),
                new WaveComponent(-24f, 4.62f, .045f, 0f, .050f),
                new WaveComponent(205f, 3.58f, .031f, 0f, .845f),
            });
            EditorUtility.SetDirty(profile);

            var water = Sea1Builder.InScene<WaterSource>(scene);
            var boat = Sea1Builder.InScene<BoatBody>(scene);
            var driver = water.GetComponent<Sea1SwellDriver>();
            if (driver == null)
            {
                driver = water.gameObject.AddComponent<Sea1SwellDriver>();
            }
            driver.Configure(profile, boat.transform);
            EditorUtility.SetDirty(driver);
            BuilderUtil.SetRef(water, "sea1Swells", driver);
            Sea1Builder.InScene<WaterSurfaceApplier>(scene).ConfigureSea1SwellMesh(driver);

            InstallCoastalLight(scene, log);
            Sand(world);
            log.AppendLine("Sea1 only: 6 crossed 3.58–16.2 m swell terms; protected 3.6 m hull/blade radius; sunny sand pocket, no collider.");
        }

        private static void InstallCoastalLight(Scene scene, StringBuilder log)
        {
            Light sun = Sea1Builder.InScene<Light>(scene);
            TimeOfDayPreset morning = TimeOfDayBuilder.Load(TimeOfDayBuilder.Morning);
            Material template = AssetDatabase.LoadAssetAtPath<Material>(SkyBuilder.SkyMaterialPath);
            if (morning == null || template == null)
            {
                throw new System.InvalidOperationException("Morning sky sources must be built before Sea1.");
            }

            // A separate asset allows sunlight and reflected sky to match the coast without bleaching
            // the windward stone or changing the shared Morning or RowingPool looks.
            TimeOfDayPreset preset = BuilderUtil.LoadOrCreate<TimeOfDayPreset>(TimeOfDayBuilder.PresetPath(CoastalDay));
            EnvironmentState coast = morning.Values;
            coast.SunElevation = 48f;
            coast.SunIntensity = .96f;
            coast.ShadowStrength = .96f;
            coast.SkyTop = new Color32(101,163,214,255);
            coast.SkyHorizon = new Color32(189,209,221,255);
            coast.SkyBelowHorizon = new Color32(85,121,133,255);
            coast.HorizonSharpness = 2.0f;
            coast.CloudCoverage = .24f;
            coast.CloudOpacity = .54f;
            coast.AmbientSky = new Color32(142,166,188,255);
            coast.AmbientEquator = new Color32(158,174,180,255);
            coast.AmbientGround = new Color32(51,94,97,255);
            coast.FogStart = 47f;
            coast.FogEnd = 280f;
            preset.SetValues(coast);
            preset.SetCloudSky(morning.CloudSky);

            const string path = WaterSurfaceBuilder.MaterialsDir + "/M_Sea1SunnySky.mat";
            Material sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (sky == null)
            {
                sky = new Material(template) { name = "M_Sea1SunnySky" };
                AssetDatabase.CreateAsset(sky,path);
            }
            var applier = sun.GetComponent<EnvironmentApplier>();
            if (applier == null)
            {
                applier = sun.gameObject.AddComponent<EnvironmentApplier>();
            }
            applier.Configure(preset,sun,sky);
            EnvironmentWriter.WriteSky(sky, coast, preset.CloudSky);
            EnvironmentWriter.WriteSun(sun, coast);
            EnvironmentWriter.WriteRenderSettings(coast, sky, sun, preset.Reflection);
            preset.SetReflection(SkyBuilder.BakeSkyReflection(scene, SkyBuilder.ReflectionPath(CoastalDay)));
            EnvironmentWriter.WriteRenderSettings(coast, sky, sun, preset.Reflection);
            EditorUtility.SetDirty(preset);
            EditorUtility.SetDirty(sky);
            log.AppendLine("Sea1 only: CoastalDay darker stone shadows, blue maritime sky and matching static sky reflection.");
        }

        private static void Sand(Transform world)
        {
            Transform old = world.Find("Sea1SandPocket");
            if (old != null)
            {
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            }
            const int across = 42, rows = 20;
            var vertices = new Vector3[(across + 1) * (rows + 1)];
            var triangles = new int[across * rows * 6];
            int i = 0;
            for (int row = 0; row <= rows; row++)
            {
                float v = Mathf.Lerp(-2.0f, 5.6f, row / (float)rows);
                for (int col = 0; col <= across; col++)
                {
                    float u = Mathf.Lerp(-5.2f, 5.2f, col / (float)across);
                    float side = u / 5.2f;
                    float wedge = Mathf.Clamp01(1f - side * side);
                    float ahead = v + .44f * Mathf.Sin(u * 1.03f) - 1.05f * side * side;
                    float relief = .078f * Mathf.Sin(1.36f * u + ahead * .72f) + .039f * Mathf.Sin(ahead * 2.2f - u*.68f);
                    float y = .15f - v * .268f + relief * wedge - .61f * side * side;
                    // Slide the last underwater grid row below sightline; no exposed outside edge.
                    y -= Mathf.SmoothStep(0f, .74f, Mathf.InverseLerp(4.5f, 5.6f, v));
                    vertices[row * (across + 1) + col] = SandCentre + Sea1Builder.RouteLeft * u
                        + Sea1Builder.RouteDir * ahead + Vector3.up * y;
                    if (col == across || row == rows)
                    {
                        continue;
                    }
                    int a = row * (across + 1) + col;
                    int b = a + 1;
                    int c = a + across + 1;
                    int d = c + 1;
                    triangles[i++] = a; triangles[i++] = b; triangles[i++] = c;
                    triangles[i++] = b; triangles[i++] = d; triangles[i++] = c;
                }
            }

            // RouteLeft × RouteDir points upward; these triangles point toward the sky for an opaque sand surface.
            var authored = new Mesh { name = "Sea1CoveSand" };
            authored.vertices = vertices;
            authored.triangles = triangles;
            authored.RecalculateNormals();
            authored.RecalculateBounds();
            Mesh saved = AssetDatabase.LoadAssetAtPath<Mesh>(SandMeshPath);
            if (saved == null)
            {
                saved = authored;
                AssetDatabase.CreateAsset(saved, SandMeshPath);
            }
            else
            {
                EditorUtility.CopySerialized(authored, saved);
                UnityEngine.Object.DestroyImmediate(authored);
                EditorUtility.SetDirty(saved);
            }
            Shader shader = Shader.Find(SandShader);
            if (shader == null)
            {
                throw new System.InvalidOperationException("Sea1 wet sand shader did not import.");
            }
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(SandMaterialPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = "M_Sea1CoveSand" };
                AssetDatabase.CreateAsset(mat,SandMaterialPath);
            }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/_Game/Art/Textures/Sea1Slate/SlateGrain1024.jpg"));
            EditorUtility.SetDirty(mat);
            var patch = new GameObject("Sea1SandPocket");
            patch.transform.SetParent(world,false);
            patch.AddComponent<MeshFilter>().sharedMesh = saved;
            var renderer = patch.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}

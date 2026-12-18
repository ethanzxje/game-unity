using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>Final step after changing the coast, light or sky. Never unwrap a shared collider or a moving part.</summary>
    public static class Sea1LightingBuilder
    {
        private const string Root = SceneBuilder.CodeRoot + "/Art/Lighting/Sea1";

        public static string Bake()
        {
            BuilderUtil.RefuseDirtyScenes();
            var scene = EditorSceneManager.OpenScene(Sea1Builder.ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            var world = roots.Single(g => g.name == "World").transform;
            Sea1Builder.InstallShowcaseViews(roots.Single(g => g.name == "CaptureViews"));
            var log = new StringBuilder();
            var sun = CoastalNightBuilder.NamedSun(scene);
            CoastalNightBuilder.InstallLocalSky(scene, sun, ReferenceCoastBuilder.SeaPreset,
                ReferenceCoastBuilder.MaterialRoot, ReferenceCoastBuilder.Values(false), log, refreshReflection: true);
            sun.lightmapBakeType = LightmapBakeType.Mixed;
            sun.shadows = LightShadows.Hard;
            sun.shadowBias = .035f;
            sun.shadowNormalBias = .22f;

            var settings = LightBakeBuilder.Settings(Root + "/LS_Sea1.lighting");
            settings.lightmapResolution = 14;
            settings.lightmapMaxSize = 2048;
            settings.lightmapPadding = 3;
            settings.ao = true;
            settings.aoMaxDistance = 1.4f;
            settings.aoExponentIndirect = 1.2f;
            settings.aoExponentDirect = 0f;
            Lightmapping.lightingSettings = settings;

            int count = 0;
            foreach (var renderer in world.GetComponentsInChildren<MeshRenderer>())
            {
                if (!renderer.enabled || !FixedCoast(renderer.name)) continue;
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                // CombineMeshes preserves the same cube UV2 on every plank of the procedural pier.
                if (!filter.sharedMesh.HasVertexAttribute(VertexAttribute.TexCoord1) ||
                    AssetDatabase.GetAssetPath(filter.sharedMesh) == ReferenceCoastBuilder.ArtRoot + "/MS_KeeperCatwalk.asset")
                {
                    filter.sharedMesh = Unwrap(filter);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                }
                var go = renderer.gameObject;
                GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(go) |
                    StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic);
                renderer.receiveGI = ReceiveGI.Lightmaps;
                renderer.scaleInLightmap = renderer.bounds.size.magnitude > 24f ? .55f : 1f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(go);
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                count++;
            }

            var group = Probes(world);
            AssetDatabase.SaveAssets();
            var sky = RenderSettings.skybox;
            float speed = sky.GetFloat("_CloudSpeed");
            bool allowAsync = ShaderUtil.allowAsyncCompilation;
            try
            {
                // New lightmap variants must be ready for the probes, including after a geometry import.
                ShaderUtil.allowAsyncCompilation = false;
                sky.SetFloat("_CloudSpeed", 0f);
                if (!Lightmapping.Bake() || LightmapSettings.lightmaps.Length == 0)
                    throw new InvalidOperationException("Sea1 GI bake cancelled or empty.");
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = allowAsync;
                sky.SetFloat("_CloudSpeed", speed);
                EditorUtility.SetDirty(sky);
            }
            foreach (var probe in group.GetComponentsInChildren<ReflectionProbe>())
                if (probe.bakedTexture == null) throw new InvalidOperationException("Missing " + probe.name);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Cannot save baked Sea1.");
            AssetDatabase.SaveAssets();
            foreach (var map in LightmapSettings.lightmaps)
            {
                string mapPath = map.lightmapColor ? AssetDatabase.GetAssetPath(map.lightmapColor) : null;
                var importer = string.IsNullOrEmpty(mapPath) ? null : AssetImporter.GetAtPath(mapPath) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Sea1 lightmap without an importable asset: " + mapPath);
                var android = importer.GetPlatformTextureSettings("Android");
                if (android.overridden && android.format == TextureImporterFormat.ASTC_6x6 &&
                    android.maxTextureSize == 2048 && importer.mipmapEnabled) continue;
                android.overridden = true;
                android.format = TextureImporterFormat.ASTC_6x6;
                android.maxTextureSize = 2048;
                importer.mipmapEnabled = true;
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
            }
            log.AppendLine($"Sea1 GI: {count} static renderers, {LightmapSettings.lightmaps.Length} maps, " +
                           $"{group.probePositions.Length} light probes, 2 reflections.");
            // Bind the imported lightmaps before the next command renders the water cubemaps.
            EditorSceneManager.OpenScene(Sea1Builder.ScenePath, OpenSceneMode.Single);
            return log.ToString();
        }

        private static bool FixedCoast(string name)
        {
            if (name == "Keeper catwalk joining the existing jetty") return true;
            if (!name.EndsWith("_LOD0", StringComparison.Ordinal)) return false;
            // The scene also contains moving bells, small floats, glass, birds and wind-driven leaves.
            return name.StartsWith("Jetty", StringComparison.Ordinal) && !name.Contains("Bell") && !name.Contains("Float")
                || name.StartsWith("HomeJetty", StringComparison.Ordinal)
                || name == "HomeDressing_Wood_LOD0" || name == "HomeDressing_Rope_LOD0"
                || name == "Craft_Cottage_Fittings_LOD0"
                || name.StartsWith("Craft_Landing_", StringComparison.Ordinal)
                || name.StartsWith("Craft_HomePier_", StringComparison.Ordinal)
                || name.StartsWith("Craft_BellPier_", StringComparison.Ordinal)
                || name.StartsWith("Strata_", StringComparison.Ordinal)
                || name.StartsWith("SeaRocks_", StringComparison.Ordinal)
                || name.StartsWith("KeeperQuay", StringComparison.Ordinal)
                || name == "WH_Dock_LOD0" || name == "WH_House_LOD0" || name == "Reef_LOD0"
                || name == "KeeperHomeIsland_LOD0" || name == "Keeper_LayeredRock_LOD0"
                || name == "Ch1RefArch_BasaltHeadland_LOD0" || name == "Ch1RefArch_TidalArch_LOD0"
                || name == "Ch1RefArch_ArchScree_LOD0" || name == "Keeper_CottageAndRails_LOD0"
                || name == "Beacon_Limestone_LOD0" || name == "Beacon_IronAndCap_LOD0"
                || name == "HamletTimber_LOD0" || name == "HamletRoof_LOD0";
        }

        private static Mesh Unwrap(MeshFilter filter)
        {
            var copy = Object.Instantiate(filter.sharedMesh);
            copy.name = filter.name + "_GI";
            if (!Unwrapping.GenerateSecondaryUVSet(copy))
            {
                Object.DestroyImmediate(copy);
                throw new InvalidOperationException("Cannot unwrap " + filter.name);
            }
            string path = Root + "/" + copy.name + ".asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null)
            {
                AssetDatabase.CreateAsset(copy, path);
                return copy;
            }
            EditorUtility.CopySerialized(copy, saved);
            Object.DestroyImmediate(copy);
            EditorUtility.SetDirty(saved);
            return saved;
        }

        private static LightProbeGroup Probes(Transform world)
        {
            const string name = "Sea1 lighting";
            var old = world.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var group = new GameObject(name).AddComponent<LightProbeGroup>();
            group.transform.SetParent(world, false);
            var points = new List<Vector3>();
            // Denser samples at the two landings. Keep the interpolation hull open across the water.
            for (int m = -15; m <= 111; m += m < 3 || m >= 90 ? 3 : 9)
            {
                float halfWidth = m < 3 || m >= 90 ? 4 : 12;
                for (int across = -1; across <= 1; across++)
                {
                    var p = ReferenceCoastBuilder.Route(m, across * halfWidth);
                    points.Add(p + Vector3.up * .28f);
                    points.Add(p + Vector3.up * 1.5f);
                    points.Add(p + Vector3.up * 4f);
                }
            }
            group.probePositions = points.ToArray();
            AddReflection("Home harbour", Sea1ShelvesBuilder.HomeProbe, 44f);
            AddReflection("Keeper harbour", ReferenceCoastBuilder.KeeperProbe, 86f);
            return group;

            void AddReflection(string label, Vector3 point, float width)
            {
                var probe = new GameObject(label).AddComponent<ReflectionProbe>();
                probe.transform.SetParent(group.transform, false);
                probe.transform.position = point;
                probe.mode = ReflectionProbeMode.Baked;
                probe.resolution = 128;
                probe.hdr = true;
                probe.size = new Vector3(width, 24f, width);
                probe.nearClipPlane = .1f;
                probe.farClipPlane = 360f;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Sea1 Showcase model finish: the house, dock and keeper-quay wood use painterly copies of the team's maps
    /// (<c>Art/blender/sea1_model_finish.py</c> calms the regular grain that read as stripes on the S33 deck and the
    /// bollards) on Sea1-only materials with a matte top. The team's originals stay untouched and other scenes keep
    /// them. Run after <c>Sea1Builder</c> and before <c>Sea1LightingBuilder.Bake()</c> (albedo feeds the GI bake).
    /// </summary>
    public static class Sea1ModelFinishBuilder
    {
        public const string TextureRoot = SceneBuilder.CodeRoot + "/Art/Textures/Sea1Finish";
        public const string MaterialRoot = SceneBuilder.CodeRoot + "/Art/Materials/Sea1Finish";
        public const string Prefix = "M_Sea1Finish_";
        /// <summary>Upper bound for the smoothness slider: weathered wood stays matte (04-art-direction.md, models).</summary>
        public const float MaxSmoothness = .45f;

        private const string WoodHouse = Quest3ArtBuilder.MaterialsRoot + "/WoodHouse/";
        private const string LightHouse = Quest3ArtBuilder.MaterialsRoot + "/LightHouse/";
        private const string MarineTimber = SceneBuilder.CodeRoot + "/Art/Materials/ReferenceCoast/MarineTimber/";

        /// <summary>Scene material name → (texture set, close-up). Close-ups (deck, bollards) get ASTC 4x4.</summary>
        public static readonly IReadOnlyDictionary<string, (string Set, bool CloseUp)> Finishes =
            new Dictionary<string, (string, bool)>
            {
                ["WH_Deck"] = ("WH_Deck", true),
                ["WH_Post"] = ("WH_Post", true),
                ["WH_Floor"] = ("WH_Floor", true),
                ["M_Sea1HomeTimber"] = ("WH_Timber", false),
                ["M_Sea1HomeSiding"] = ("WH_Siding", false),
                ["LH_Wood"] = ("LH_Wood", true),
                ["M_GiltMatteDock_LH_Wood"] = ("LH_Wood", true),
            };

        public static string Apply()
        {
            BuilderUtil.RefuseDirtyScenes();
            Scene scene = SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(Sea1Builder.ScenePath, OpenSceneMode.Single);
            BuilderUtil.EnsureFolder(TextureRoot);
            BuilderUtil.EnsureFolder(MaterialRoot);
            string project = Directory.GetParent(Application.dataPath).FullName;

            var finished = new Dictionary<string, Material>();
            int swapped = 0, renderers = 0;
            foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (renderer.gameObject.scene != scene) continue;
                Material[] materials = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material m = materials[i];
                    if (m == null) continue;
                    string source = m.name.StartsWith(Prefix, StringComparison.Ordinal) ? m.name.Substring(Prefix.Length) : m.name;
                    if (!Finishes.TryGetValue(source, out var finish)) continue;
                    if (!finished.TryGetValue(source, out Material target))
                    {
                        target = Finish(project, source, finish.Set, finish.CloseUp, m);
                        finished[source] = target;
                    }
                    if (materials[i] != target) { materials[i] = target; changed = true; swapped++; }
                }
                if (changed)
                {
                    renderer.sharedMaterials = materials;
                    if (PrefabUtility.IsPartOfPrefabInstance(renderer)) PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    renderers++;
                }
            }
            InstallJoinery(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Sea1.");
            return $"Sea1 model finish: {finished.Count} materials, {swapped} slots on {renderers} renderers swapped " +
                   $"(textures in {TextureRoot}).";
        }

        // Keep both the playable prefabs and the Intro untouched. Each Blender group is in its host's local metres.
        private static void InstallJoinery(Scene scene)
        {
            Transform Root(string name) => scene.GetRootGameObjects().Single(g => g.name == name).transform;
            var world = Root("World");
            var rig = Root("BoatRig");
            Quest3ArtBuilder.ConfigureTextures(Quest3ArtBuilder.ModelsRoot + "/RowBoatEdit1/Textures");
            Quest3ArtBuilder.ConfigureTextures(Quest3ArtBuilder.ModelsRoot + "/Hands/Textures");
            Quest3ArtBuilder.ConfigureTextures(Sea1OriginalHullBuilder.MaterialRoot);
            var tower = world.Find("ReferenceCoast/Ivory lighthouse and keeper cottage");
            if (!tower) throw new InvalidOperationException("Missing the keeper tower in Sea1.");
            var beacon = ReferenceCoastBuilder.ImportModel("Ch1RefKeeperTower")
                .GetComponentsInChildren<MeshFilter>(true).ToDictionary(f => f.name, f => f.sharedMesh);
            // A previously baked tower holds unwrapped copies. Restore the new source before re-unwrapping.
            foreach (var f in tower.GetComponentsInChildren<MeshFilter>(true)) f.sharedMesh = beacon[f.name];
            tower.GetComponent<LODGroup>().RecalculateBounds();

            var meshes = ReferenceCoastBuilder.ImportModel("Sea1Joinery", lightmapUVs: true, readable: false)
                .GetComponentsInChildren<MeshFilter>(true).ToDictionary(f => f.name, f => f.sharedMesh);
            var timber = MarineWoodFinishBuilder.Joinery();
            var hardware = AssetDatabase.LoadAssetAtPath<Material>(ReferenceCoastBuilder.MaterialRoot + "/M_RefCoastMarineIron.mat");
            if (!hardware) throw new InvalidOperationException("Missing Sea1 marine iron.");
            // Keep the slatted lobster pots and open crates legible at the dock approach.
            foreach (string pier in new[] { "Jetty", "HomeJetty" })
            {
                var dressing = world.Find(pier + "/Dressing").GetComponent<LODGroup>();
                var tiers = dressing.GetLODs();
                tiers[0].screenRelativeTransitionHeight = .11f;
                dressing.SetLODs(tiers);
                PrefabUtility.RecordPrefabInstancePropertyModifications(dressing);
            }
            var boat = rig.Find("Boat/Visual/RowBoatEdit1_Quest3");
            RemoveImportedLods(boat);
            RemoveImportedLods(world.Find("HomeHouse/WoodHouse_Quest3"));
            Fit(world.Find("HomeHouse"), "Landing", .24f);
            Fit(world.Find("ReferenceCoast/Keeper headland"), "Cottage", .083f);
            Fit(world.Find("HomeJetty"), "HomePier", .17f);
            Fit(world.Find("Jetty"), "BellPier", .17f);
            Fit(boat, "Hull", .16f);
            Fit(rig.Find("Oar_Left/PlayerOarArt"), "Oar", .22f);
            Fit(rig.Find("Oar_Right/PlayerOarArt"), "Oar", .22f);

            void Fit(Transform host, string site, float transition)
            {
                const string root = "Sea1 joinery";
                if (!host) throw new InvalidOperationException("Missing host for " + site);
                var previous = host.Find(root);
                if (previous && (previous.GetComponentInChildren<Collider>(true) || previous.GetComponentInChildren<MonoBehaviour>(true)))
                    throw new InvalidOperationException("Joinery must contain art only at " + site);
                var joint = ReferenceCoastBuilder.Replace(host, root);
                // The stock boat has a Z-up source root. The new FBX bakes Unity axes.
                if (site == "Hull") joint.localRotation = Quest3ArtBuilder.SocketToUnity;
                var prefix = "Craft_" + site + "_";
                foreach (var pair in meshes)
                {
                    if (!pair.Key.StartsWith(prefix, StringComparison.Ordinal)) continue;
                    var part = new GameObject(pair.Key);
                    part.transform.SetParent(joint, false);
                    part.layer = host.gameObject.layer;
                    part.AddComponent<MeshFilter>().sharedMesh = pair.Value;
                    var r = part.AddComponent<MeshRenderer>();
                    r.sharedMaterial = pair.Key.Contains("_Timber_") ? timber : hardware;
                    r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                }
                if (site != "Oar")
                {
                    Quest3ArtBuilder.AddLods(joint.gameObject, joint, new[] { transition, .024f });
                    return;
                }

                // The near oar keeps its actual ash and leather meshes and the existing oarlock pivot.
                var ash = host.Find(PlayerRowingVisualBuilder.AshName).GetComponent<MeshRenderer>();
                var collar = host.Find(PlayerRowingVisualBuilder.LeatherName).GetComponent<MeshRenderer>();
                var grip = joint.Find(prefix + "Fittings_LOD0").GetComponent<MeshRenderer>();
                var distant = joint.Find(prefix + "Ash_LOD1").GetComponent<MeshRenderer>();
                grip.gameObject.layer = distant.gameObject.layer = ash.gameObject.layer;
                distant.sharedMaterial = ash.sharedMaterial;
                if (!host.TryGetComponent(out LODGroup group)) group = host.gameObject.AddComponent<LODGroup>();
                group.SetLODs(new[] { new LOD(transition, new Renderer[] { ash, collar, grip }),
                    new LOD(.008f, new Renderer[] { distant }) });
                group.RecalculateBounds();
            }
        }


        // An outer FBX group is redundant only when the authored child groups cover every renderer.
        internal static void RemoveImportedLods(Transform model)
        {
            if (!model.TryGetComponent(out LODGroup imported)) return;
            var nested = model.GetComponentsInChildren<LODGroup>(true)
                .Where(g => g != imported).SelectMany(g => g.GetLODs()).SelectMany(t => t.renderers).ToHashSet();
            if (imported.GetLODs().Any(t => t.renderers.Any(r => !nested.Contains(r))))
                throw new InvalidOperationException("Unique renderer in the imported LOD group on " + model.name);
            Object.DestroyImmediate(imported);
        }

        private static Material Finish(string project, string source, string set, bool closeUp, Material inScene)
        {
            // Build from the authored original, not from an earlier finish, so reruns converge.
            Material original = inScene.name.StartsWith(Prefix, StringComparison.Ordinal) ? Original(source) : inScene;
            if (original == null) throw new InvalidOperationException("Missing original material " + source);
            Texture2D albedo = Import(project, set + "_Albedo.png", closeUp, false);
            Texture2D normal = File.Exists(Path.Combine(project, "Art/textures/Sea1Finish", set + "_Normal.png"))
                ? Import(project, set + "_Normal.png", closeUp, true) : null;

            // A nearly flat smoothness mask does not need 4x4 even on close-ups.
            Texture2D mask = File.Exists(Path.Combine(project, "Art/textures/Sea1Finish", set + "_MetallicSmoothness.png"))
                ? Import(project, set + "_MetallicSmoothness.png", false, false, linear: true) : null;

            var authored = new Material(original) { name = Prefix + source };
            if (mask != null && authored.HasProperty("_MetallicGlossMap")) authored.SetTexture("_MetallicGlossMap", mask);
            Texture oldBase = original.GetTexture("_BaseMap");
            authored.SetTexture("_BaseMap", albedo);
            if (normal != null) authored.SetTexture("_BumpMap", normal);
            // SceneFinish uses the albedo as a sky-bounce emission map: keep it in step with the calmer albedo.
            if (authored.HasProperty("_EmissionMap") && authored.GetTexture("_EmissionMap") == oldBase && oldBase != null)
                authored.SetTexture("_EmissionMap", albedo);
            authored.SetFloat("_Smoothness", Mathf.Min(original.GetFloat("_Smoothness"), MaxSmoothness));

            string path = MaterialRoot + "/" + Prefix + source + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(authored, path);
                return authored;
            }
            EditorUtility.CopySerialized(authored, existing);
            Object.DestroyImmediate(authored);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static Material Original(string source)
        {
            foreach (string dir in new[] { WoodHouse, LightHouse, MarineTimber, SceneBuilder.CodeRoot + "/Art/Materials/" })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(dir + source + ".mat");
                if (m != null) return m;
            }
            return null; // fail loudly in Finish() rather than pick a same-named material elsewhere
        }

        private static Texture2D Import(string project, string file, bool closeUp, bool isNormal, bool linear = false)
        {
            string target = TextureRoot + "/" + file;
            bool copied = Quest3ArtBuilder.CopyIfChanged(project, "Art/textures/Sea1Finish/" + file, target);
            var importer = (TextureImporter)AssetImporter.GetAtPath(target);
            if (importer == null) throw new InvalidOperationException("Could not import " + target);
            TextureImporterFormat format = closeUp ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6;
            TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
            TextureImporterType type = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            bool ready = !copied && importer.textureType == type && importer.mipmapEnabled && importer.maxTextureSize == 1024 &&
                         importer.filterMode == FilterMode.Trilinear && importer.anisoLevel == 4 &&
                         importer.wrapMode == TextureWrapMode.Repeat && android.overridden && android.format == format &&
                         android.maxTextureSize == 1024 && importer.sRGBTexture == !(isNormal || linear) &&
                         importer.alphaSource == (linear ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None);
            if (!ready)
            {
                importer.textureType = type;
                importer.sRGBTexture = !(isNormal || linear);
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 4;
                importer.maxTextureSize = 1024;
                // The metallic-smoothness mask keeps smoothness in alpha; albedo and normals carry none.
                importer.alphaSource = linear ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
                importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                {
                    name = "Android", overridden = true, maxTextureSize = 1024, format = format,
                });
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(target);
        }
    }
}

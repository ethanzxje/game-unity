using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using MyVrGame.Water;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Sea1 Showcase stone pass: one shared Sea1Slate stone family for every rock (the arch and headland get a warm
    /// tint of the same material), with ambient occlusion baked into vertex colour R from the actual neighbouring
    /// rock. Writes AO copies of the meshes (UV2 kept, so lightmaps stay valid). Run Sea1LightingBuilder.Bake() and
    /// Sea1ShelvesBuilder.RefreshShowcaseWater() afterwards.
    /// </summary>
    public static class Sea1RockBuilder
    {
        public const string Shelves = "Fractured shelves";
        public const string DetailPath = SceneBuilder.CodeRoot + "/Art/Textures/Sea1Slate/SlateDetail.jpg";
        public const string AoKeyword = "_SLATE_VERTEX_AO";
        public const string MeshRoot = SceneBuilder.CodeRoot + "/Art/Lighting/Sea1/StoneAO";
        public const string WetStonePath = WaterSurfaceBuilder.MaterialsDir + "/M_Sea1WetStone.mat";
        public const string WarmStonePath = WaterSurfaceBuilder.MaterialsDir + "/M_Sea1WarmStone.mat";
        public const float AoDistance = 1.6f;
        /// <summary>Tint of the shared stone for the arch and basalt headland: slightly darker and barely warm, so the
        /// big landforms silhouette against the sky and haze (art review 2026-12-16: the cream tint read as snow).</summary>
        public static readonly Color WarmTint = new Color(.84f, .83f, .82f, 1f);

        /// <summary>The second, tan rock style this pass folds into the shared stone family.</summary>
        public const string BedRockMaterial = "M_RefCoastBedRock";
        /// <summary>The only renderer on the bed-rock material that is not stone.</summary>
        public const string BuoyName = "ReferenceBuoy";
        private const string AoSuffix = "_AO";

        public static string Apply()
        {
            BuilderUtil.RefuseDirtyScenes();
            Scene scene = SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(Sea1Builder.ScenePath, OpenSceneMode.Single);
            Transform world = scene.GetRootGameObjects().Single(g => g.name == "World").transform;
            var log = new StringBuilder();

            var wet = AssetDatabase.LoadAssetAtPath<Material>(WetStonePath);
            if (wet == null) throw new InvalidOperationException("Missing " + WetStonePath);
            var warmExisting = AssetDatabase.LoadAssetAtPath<Material>(WarmStonePath);

            // Collect and check everything before any asset or scene is changed.
            Transform previous = world.Find(Shelves);
            var rocks = new List<MeshRenderer>();
            var retint = new List<MeshRenderer>();
            foreach (MeshRenderer r in world.GetComponentsInChildren<MeshRenderer>())
            {
                if (previous != null && r.transform.IsChildOf(previous)) continue;
                if (!r.enabled || r.sharedMaterial == null || r.sharedMaterials.Length != 1) continue;
                bool slate = r.sharedMaterial == wet || (warmExisting != null && r.sharedMaterial == warmExisting);
                bool bedRock = IsBedRock(r);
                if (!slate && !bedRock) continue;
                Mesh mesh = r.GetComponent<MeshFilter>().sharedMesh;
                // Editor code reads mesh data even when the import is not CPU-readable; only presence matters here.
                if (mesh == null) throw new InvalidOperationException(r.name + ": rock mesh missing.");
                if (mesh.normals.Length != mesh.vertexCount)
                    throw new InvalidOperationException(r.name + ": rock mesh has no normals.");
                if (bedRock) retint.Add(r);
                rocks.Add(r);
            }
            if (rocks.Count == 0) throw new InvalidOperationException("Sea1 has no stone renderers.");

            Quest3ArtBuilder.ConfigureTextures(Quest3ArtBuilder.ModelsRoot + "/SeaRocks/Textures");
            var detail = DetailNormal();
            AddShelves(world, rocks, retint);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);

            int vertices = 0;
            Scene preview = EditorSceneManager.NewPreviewScene();
            try
            {
                PhysicsScene physics = preview.GetPhysicsScene();
                // Occluders: every visible rock at its highest detail (LOD0, or a rock without LODs). Simplified tiers are
                // baked against the same LOD0 occluders, so their shading matches across a LOD switch.
                foreach (MeshRenderer r in rocks)
                {
                    if (BuilderUtil.IsLodCopy(r.name))
                        continue;
                    var go = new GameObject("occluder " + r.name);
                    SceneManager.MoveGameObjectToScene(go, preview);
                    go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                    go.transform.localScale = r.transform.lossyScale;
                    go.AddComponent<MeshCollider>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                }
                Physics.SyncTransforms();
                // The preview scene must own its physics: a ray down onto the largest rock has to hit.
                MeshRenderer largest = rocks.OrderByDescending(r => r.bounds.size.x * r.bounds.size.z).First();
                Vector3 top = largest.bounds.center + Vector3.up * (largest.bounds.extents.y + 5f);
                if (!physics.Raycast(top, Vector3.down, out _, largest.bounds.size.y + 10f))
                    throw new InvalidOperationException("Stone occlusion scene has no collider under " + largest.name);

                // Bake all colours in memory first; only then write assets and touch the scene.
                var baked = new List<(MeshRenderer renderer, Mesh mesh, string path)>();
                foreach (MeshRenderer r in rocks)
                {
                    Mesh source = r.GetComponent<MeshFilter>().sharedMesh;
                    Mesh copy = Bake(source, r.transform, physics, out int count);
                    copy.name = OriginalName(source.name) + AoSuffix;
                    // One AO mesh per renderer: the same mesh at another place has other neighbours.
                    baked.Add((r, copy, MeshRoot + "/" + Safe(r.name) + "_" + StableKey(HierarchyPath(r.transform)) + AoSuffix + ".asset"));
                    vertices += count;
                }

                wet.SetTexture("_DetailNormal", detail);
                wet.EnableKeyword(AoKeyword);
                EditorUtility.SetDirty(wet);
                Material warm = WarmStone(wet);
                foreach (MeshRenderer r in retint)
                {
                    r.sharedMaterial = warm;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                }
                BuilderUtil.EnsureFolder(MeshRoot);
                foreach (var (r, copy, path) in baked)
                {
                    var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (saved == null) AssetDatabase.CreateAsset(copy, path);
                    else
                    {
                        EditorUtility.CopySerialized(copy, saved);
                        Object.DestroyImmediate(copy);
                    }
                    var filter = r.GetComponent<MeshFilter>();
                    filter.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }

            int removed = BuilderUtil.SaveAndPruneMeshes(scene, MeshRoot, AoSuffix);
            log.AppendLine($"Sea1 stone: {rocks.Count} rock renderers, {vertices} vertices with baked AO, " +
                $"{retint.Count} retinted warm, {removed} stale AO meshes removed.");
            return log.ToString();
        }

        /// <summary>True for a renderer on the tan bed-rock style that this pass moves to the warm stone.</summary>
        public static bool IsBedRock(Renderer r) =>
            r.sharedMaterial != null && r.sharedMaterial.name == BedRockMaterial && r.name != BuoyName;

        /// <summary>Mesh name without any AO suffix, so reruns (which bake from the AO copy: same geometry and
        /// UVs, only colours differ) never grow X_AO_AO.</summary>
        public static string OriginalName(string name)
        {
            while (name.EndsWith(AoSuffix, StringComparison.Ordinal)) name = name.Substring(0, name.Length - AoSuffix.Length);
            return name;
        }

        private static string HierarchyPath(Transform t)
        {
            var sb = new StringBuilder(t.name);
            for (Transform p = t.parent; p != null; p = p.parent) sb.Insert(0, p.name + "/");
            return sb.ToString();
        }

        /// <summary>FNV-1a of the hierarchy path, hex: stable across sessions (string.GetHashCode is not).</summary>
        public static string StableKey(string text)
        {
            uint h = 2166136261;
            foreach (char c in text) { h ^= c; h *= 16777619; }
            return h.ToString("x8");
        }

        private static Mesh Bake(Mesh source, Transform t, PhysicsScene physics, out int count)
        {
            Mesh copy = Object.Instantiate(source);
            Vector3[] v = source.vertices;
            Vector3[] n = source.normals;
            var colors = new Color32[v.Length];
            Matrix4x4 m = t.localToWorldMatrix;
            // Normals transform with the inverse transpose (non-uniform scale on placed rocks).
            Matrix4x4 normalMatrix = m.inverse.transpose;
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 p = m.MultiplyPoint3x4(v[i]);
                Vector3 normal = normalMatrix.MultiplyVector(n[i]).normalized;
                float open = RockAmbientOcclusion.Openness(p, normal, AoDistance, RockAmbientOcclusion.DefaultSamples,
                    (o, d, max) => physics.Raycast(o, d, out _, max));
                byte b = RockAmbientOcclusion.Encode(open);
                colors[i] = new Color32(b, b, b, 255);
            }
            copy.colors32 = colors;
            count = v.Length;
            return copy;
        }

        private static Texture2D DetailNormal()
        {
            Quest3ArtBuilder.CopyIfChanged(System.IO.Directory.GetParent(Application.dataPath).FullName,
                "Art/textures/polyhaven/rock_face_03/rock_face_03_nor_gl.jpg", DetailPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(DetailPath);
            var android = importer.GetPlatformTextureSettings("Android");
            if (importer.textureType != TextureImporterType.NormalMap || !importer.mipmapEnabled ||
                importer.sRGBTexture || importer.wrapMode != TextureWrapMode.Repeat || importer.filterMode != FilterMode.Trilinear ||
                importer.maxTextureSize != 2048 || !android.overridden || android.maxTextureSize != 2048 ||
                android.format != TextureImporterFormat.ASTC_4x4)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.sRGBTexture = false;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.maxTextureSize = android.maxTextureSize = 2048;
                android.overridden = true;
                android.format = TextureImporterFormat.ASTC_4x4;
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(DetailPath);
        }

        // Match the source FBX transforms, including the stretched keeper headland. The original route and
        // collision hulls stay on their own roots. These renderers never become physics objects in the player.
        private static void AddShelves(Transform world, List<MeshRenderer> rocks, List<MeshRenderer> retint)
        {
            var asset = ReferenceCoastBuilder.ImportModel("Sea1Strata", lightmapUVs: true);
            var meshes = asset.GetComponentsInChildren<MeshFilter>(true).ToDictionary(f => f.name, f => f.sharedMesh);
            var anchors = rocks.Where(r => r.name.EndsWith("_LOD0", StringComparison.Ordinal)).ToArray();
            var root = new GameObject(Shelves).transform;
            root.SetParent(world, false);
            foreach (MeshRenderer anchor in anchors)
            {
                string prefix = "Strata_" + anchor.name.Substring(0, anchor.name.Length - 1);
                if (!meshes.ContainsKey(prefix + "0")) continue;
                var group = new GameObject(prefix.Substring(0, prefix.Length - 4)).AddComponent<LODGroup>();
                group.transform.SetParent(root, false);
                // Blender baked the source node's own rotation. Reapplying it would invert the arch.
                Transform model = anchor.transform.parent;
                group.transform.SetPositionAndRotation(model.position, model.rotation);
                group.transform.localScale = model.lossyScale;
                var levels = new LOD[4];
                for (int i = 0; i < levels.Length; i++)
                {
                    string key = prefix + i;
                    var child = new GameObject(key);
                    child.transform.SetParent(group.transform, false);
                    child.AddComponent<MeshFilter>().sharedMesh = meshes[key];
                    var renderer = child.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = anchor.sharedMaterial;
                    if (i == 0 && (!anchor.bounds.Intersects(renderer.bounds) ||
                        renderer.bounds.max.y < anchor.bounds.max.y * .45f))
                        throw new InvalidOperationException("Check FBX space for " + key);
                    if (i > 0) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (IsBedRock(anchor)) retint.Add(renderer);
                    rocks.Add(renderer);
                    levels[i] = new LOD(i == 0 ? .26f : i == 1 ? .14f : i == 2 ? .065f : .009f, new Renderer[] { renderer });
                }
                group.SetLODs(levels);
                group.RecalculateBounds();
            }
            if (root.childCount * 4 != meshes.Count)
                throw new InvalidOperationException("Each Sea1 shelf needs a matching LOD0 rock and four render tiers.");
        }

        private static Material WarmStone(Material wet)
        {
            var warm = AssetDatabase.LoadAssetAtPath<Material>(WarmStonePath);
            if (warm == null)
            {
                warm = new Material(wet) { name = "M_Sea1WarmStone" };
                AssetDatabase.CreateAsset(warm, WarmStonePath);
            }
            else
            {
                warm.CopyPropertiesFromMaterial(wet);
                warm.shader = wet.shader;
            }
            warm.EnableKeyword(AoKeyword);
            warm.SetColor("_BaseColor", WarmTint);
            EditorUtility.SetDirty(warm);
            return warm;
        }

        private static string Safe(string name)
        {
            var sb = new StringBuilder(name.Length);
            foreach (char c in name) sb.Append(char.IsLetterOrDigit(c) || c == '_' ? c : '_');
            return sb.ToString();
        }
    }
}

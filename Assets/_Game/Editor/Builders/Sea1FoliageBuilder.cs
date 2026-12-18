using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using MyVrGame.Environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Sea1 Showcase vegetation, step 1: vertex wind on the Sea1 trees. Bakes each tree vertex's sway weight
    /// (<see cref="FoliageWind.SwayWeight"/> of its height above the ground below it) into vertex alpha of mesh copies
    /// and enables <c>_COAST_WIND</c> on the leaf and bark materials. Meshes that are never baked keep alpha 255 and
    /// stay still, so other scenes that share the materials do not move. Rerun after any tree or coast change.
    /// </summary>
    public static class Sea1FoliageBuilder
    {
        public const string WindKeyword = "_COAST_WIND";
        public const string MeshRoot = SceneBuilder.CodeRoot + "/Art/Lighting/Sea1/FoliageWind";
        public const string LeavesMaterial = "M_RefCoastLeaves";
        public const string BarkMaterial = "M_RefCoastBark";
        /// <summary>Sea1-only copies that carry the wind keyword, so other scenes keep the still originals.</summary>
        public const string WindLeavesPath = WaterSurfaceBuilder.MaterialsDir + "/ReferenceCoast/M_Sea1WindLeaves.mat";
        public const string WindBarkPath = WaterSurfaceBuilder.MaterialsDir + "/ReferenceCoast/M_Sea1WindBark.mat";
        private const string Suffix = "_Wind";
        private const float ProbeHeight = 80f;

        public const string Grove = "Wind-pruned pines";
        public const string SprayPath = SceneBuilder.CodeRoot + "/Art/Textures/Vegetation/PineSprays.png";
        /// <summary>Multiplier on the needle sprays: about 12 % darker and less saturated so crowns stay a quiet mass
        /// below the tower and roof accents, with a faint cool cast (art review, grove4).</summary>
        public static readonly Color NeedleCast = new Color(.80f, .79f, .82f, 1f);
        private const int Sites = 3;
        private const int RenderersPerSite = 2 * 2 + 1; // bark and canopy at two tiers, plus the shadow proxy

        private static void Plant(Transform world, Material bark, Material leaves)
        {
            var fbx = ReferenceCoastBuilder.ImportModel("Sea1Pines");
            var source = fbx.GetComponentsInChildren<MeshFilter>(true).ToDictionary(f => f.name, f => f.sharedMesh);
            var home = world.Find(Grove);
            if (home == null)
            {
                home = new GameObject(Grove).transform;
                home.SetParent(world, false);
            }
            home.SetPositionAndRotation(Sea1Builder.HomeJettyRoot, Quaternion.Euler(0, Sea1Builder.StartYaw + 180f, 0));
            Install(home, "HomeBark", "HomeConifers", .48f);
            Install(world.Find("ReferenceCoast/Conifer headland and open arch"), "Ch1RefArch_Bark", "Ch1RefArch_ShoreConifers", .56f);
            Install(world.Find("ReferenceCoast/Keeper headland"), "Keeper_Bark", "Keeper_Scrub", .55f);

            void Install(Transform land, string wood, string canopy, float transition)
            {
                if (!land) throw new InvalidOperationException("No shore for " + canopy);
                var old = land.Find("Coastal canopy LOD");
                if (old && old.GetComponentInChildren<Collider>(true))
                    throw new InvalidOperationException("The canopy must be visual only.");
                var near = new List<Renderer>();
                var far = new List<Renderer>();
                for (int tier = 0; tier < 2; tier++)
                foreach (string stem in new[] { wood, canopy })
                {
                    string key = stem + "_LOD" + tier;
                    var child = new GameObject(key);
                    child.transform.SetParent(land, false);
                    if (!source.TryGetValue(key, out Mesh part))
                        throw new InvalidOperationException($"Sea1Pines.fbx has no mesh '{key}'; rerun Art/blender/sea1_coastal_pines.py.");
                    child.AddComponent<MeshFilter>().sharedMesh = part;
                    var renderer = child.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = stem == wood ? bark : leaves;
                    renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                    (tier == 0 ? near : far).Add(renderer);
                }
                ReferenceCoastBuilder.SplitCanopyLod(land, near, far, transition);
                if (old) Object.DestroyImmediate(old.gameObject);
            }
        }

        private static void UseSprayAtlas(Material material)
        {
            BuilderUtil.EnsureFolder(SceneBuilder.CodeRoot + "/Art/Textures/Vegetation");
            bool copied = Quest3ArtBuilder.CopyIfChanged(System.IO.Directory.GetParent(Application.dataPath).FullName,
                "Art/textures/Sea1Slate/PineSprays.png", SprayPath);
            var atlas = Sea1GroundCoverBuilder.ImportAtlas(SprayPath, 1024, copied);
            material.SetTexture("_BaseMap", atlas);
            material.SetTextureScale("_BaseMap", Vector2.one);
            material.SetTextureOffset("_BaseMap", Vector2.zero);
            material.DisableKeyword("_COAST_FOLIAGE");
            material.EnableKeyword("_COAST_PINE");
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetFloat("_Cutoff", .5f);
            material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            material.SetFloat("_Coverage", 1f);
            // Cool the painted sprays from acid green toward the palette's teal-green shade (art review, grove).
            material.SetColor("_BaseColor", NeedleCast);
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            EditorUtility.SetDirty(material);
        }

        public static string Apply()
        {
            BuilderUtil.RefuseDirtyScenes();
            Scene scene = SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(Sea1Builder.ScenePath, OpenSceneMode.Single);
            Transform world = scene.GetRootGameObjects().Single(g => g.name == "World").transform;

            var leaves = AssetDatabase.LoadAssetAtPath<Material>(ReferenceCoastBuilder.MaterialRoot + "/" + LeavesMaterial + ".mat");
            var bark = AssetDatabase.LoadAssetAtPath<Material>(ReferenceCoastBuilder.MaterialRoot + "/" + BarkMaterial + ".mat");
            if (!leaves || !bark) throw new InvalidOperationException("Missing coast materials.");
            Plant(world, bark, leaves);
            var trees = new List<MeshRenderer>();
            var ground = new List<MeshRenderer>();
            foreach (MeshRenderer r in world.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || r.sharedMaterial == null) continue;
                Mesh mesh = r.GetComponent<MeshFilter>() != null ? r.GetComponent<MeshFilter>().sharedMesh : null;
                if (mesh == null) continue;
                if (r.sharedMaterial == leaves || r.sharedMaterial == bark)
                {
                    trees.Add(r);
                }
                else if (!BuilderUtil.IsLodCopy(r.name) && r.sharedMaterial.shader.name != "MyVrGame/Sea1Pelagic" &&
                    r.sharedMaterial.shader.name != Sea1GroundCoverBuilder.ShaderName)
                {
                    ground.Add(r);
                }
            }
            if (trees.Count != Sites * RenderersPerSite) throw new InvalidOperationException("Expected two bark and leaf tiers plus a shadow proxy at each of three sites.");

            int vertices = 0;
            var baked = new List<(MeshRenderer renderer, Mesh mesh, string path)>();
            Scene preview = EditorSceneManager.NewPreviewScene();
            try
            {
                foreach (MeshRenderer r in ground)
                {
                    var go = new GameObject("ground " + r.name);
                    SceneManager.MoveGameObjectToScene(go, preview);
                    go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                    go.transform.localScale = r.transform.lossyScale;
                    go.AddComponent<MeshCollider>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                }
                Physics.SyncTransforms();
                PhysicsScene physics = preview.GetPhysicsScene();
                bool backfaces = Physics.queriesHitBackfaces;
                Physics.queriesHitBackfaces = true; // one-sided ground seen from below must still count as ground
                try
                {
                    // One copy per (source mesh, placement): renderers that share both share the baked mesh.
                    var byKey = new Dictionary<string, string>();
                    foreach (MeshRenderer r in trees)
                    {
                        Mesh source = r.GetComponent<MeshFilter>().sharedMesh;
                        string key = OriginalMeshName(source.name) + "|" + r.transform.localToWorldMatrix;
                        if (byKey.TryGetValue(key, out string shared))
                        {
                            baked.Add((r, null, shared));
                            continue;
                        }
                        Mesh copy = Bake(source, r.transform, physics, out int count);
                        copy.name = OriginalMeshName(source.name) + Suffix;
                        string path = MeshRoot + "/" + Safe(r.name) + "_" + Sea1RockBuilder.StableKey(Path(r.transform)) + Suffix + ".asset";
                        byKey[key] = path;
                        baked.Add((r, copy, path));
                        vertices += count;
                    }
                }
                finally
                {
                    Physics.queriesHitBackfaces = backfaces;
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }

            BuilderUtil.EnsureFolder(MeshRoot);
            var windLeaves = WindCopy(leaves, WindLeavesPath);
            UseSprayAtlas(windLeaves);
            var windBark = WindCopy(bark, WindBarkPath);
            foreach (var (r, copy, path) in baked)
            {
                if (copy != null)
                {
                    var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (saved == null) AssetDatabase.CreateAsset(copy, path);
                    else
                    {
                        EditorUtility.CopySerialized(copy, saved);
                        Object.DestroyImmediate(copy);
                    }
                }
                bool isBark = r.sharedMaterial == bark;
                r.sharedMaterial = isBark ? windBark : windLeaves;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                var filter = r.GetComponent<MeshFilter>();
                filter.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
            }
            foreach (Material m in new[] { leaves, bark })
            {
                // The shared originals stay still everywhere else (LampRoom, archived scenes).
                m.DisableKeyword(WindKeyword);
                EditorUtility.SetDirty(m);
            }
            int removed = BuilderUtil.SaveAndPruneMeshes(scene, MeshRoot, Suffix);
            return $"Sea1 foliage wind: {trees.Count} tree renderers, {vertices} vertices weighted, " +
                   $"{ground.Count} ground meshes, {removed} stale meshes removed.";
        }

        private static Mesh Bake(Mesh source, Transform t, PhysicsScene physics, out int count)
        {
            Mesh copy = Object.Instantiate(source);
            Vector3[] v = source.vertices;
            Color32[] colors = source.colors32;
            if (colors.Length != v.Length)
            {
                colors = new Color32[v.Length];
                for (int i = 0; i < colors.Length; i++) colors[i] = new Color32(255, 255, 255, 255);
            }
            Matrix4x4 m = t.localToWorldMatrix;
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 p = m.MultiplyPoint3x4(v[i]);
                // Ground below the vertex; over open water the sea surface (y = 0) is the floor.
                // Start just above the vertex so an arch, overhang or roof above the tree is never taken as its ground.
                float floor = physics.Raycast(new Vector3(p.x, p.y + 0.05f, p.z), Vector3.down, out RaycastHit hit,
                    ProbeHeight) ? hit.point.y : Mathf.Min(0f, p.y);
                colors[i].a = FoliageWind.EncodeAlpha(FoliageWind.SwayWeight(p.y - floor));
            }
            copy.colors32 = colors;
            count = v.Length;
            return copy;
        }

        private static Material WindCopy(Material original, string path)
        {
            var copy = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (copy == null)
            {
                copy = new Material(original);
                AssetDatabase.CreateAsset(copy, path);
            }
            else
            {
                copy.shader = original.shader;
                copy.CopyPropertiesFromMaterial(original);
            }
            copy.shaderKeywords = original.shaderKeywords;
            copy.EnableKeyword(WindKeyword);
            EditorUtility.SetDirty(copy);
            return copy;
        }

        /// <summary>Source mesh name without the bake suffix, so reruns never grow X_Wind_Wind.</summary>
        public static string OriginalMeshName(string name)
        {
            while (name.EndsWith(Suffix, StringComparison.Ordinal)) name = name.Substring(0, name.Length - Suffix.Length);
            return name;
        }

        private static string Path(Transform t)
        {
            var sb = new StringBuilder(t.name);
            for (Transform p = t.parent; p != null; p = p.parent) sb.Insert(0, p.name + "/");
            return sb.ToString();
        }

        private static string Safe(string name)
        {
            var sb = new StringBuilder(name.Length);
            foreach (char c in name) sb.Append(char.IsLetterOrDigit(c) || c == '_' ? c : '_');
            return sb.ToString();
        }
    }
}

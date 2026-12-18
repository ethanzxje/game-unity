using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MyVrGame.Environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MyVrGame.EditorTools.Builders
{
    /// <summary>
    /// Instance the grass fans. Bake scrub, flowers and moss seats into LOD-culled chunks.
    /// </summary>
    public static class Sea1GroundCoverBuilder
    {
        public const string RootName = "GroundCover";
        public const string AtlasPath = SceneBuilder.CodeRoot + "/Art/Textures/Vegetation/T_Sea1Tuft.png";
        public const string MaterialPath = WaterSurfaceBuilder.MaterialsDir + "/M_Sea1Tuft.mat";
        /// <summary>Material tint: darker and cooler so moss, scrub and blades sit in the stone's mineral shadows and
        /// the cadmium flower heads stay the accent (art review, grove8).</summary>
        public static readonly Color CoverCast = new Color(.78f, .80f, .84f, 1f);
        public const string MeshRoot = SceneBuilder.CodeRoot + "/Art/Lighting/Sea1/GroundCover";
        public const string ShaderName = "MyVrGame/Sea1Tuft";
        public const float ChunkSize = 8f;
        /// <summary>Chunks vanish below this screen height (about 30 m for an 8 m chunk on Quest 3,
        /// <see cref="GroundCoverScatter.CullDistance"/>).</summary>
        public const float CullScreenHeight = 0.12f;
        public const float TuftHeight = .216f;
        public const float TuftWidth = .395f;
        private const float SampleStep = GroundCoverScatter.CellSize * .4f;
        /// <summary>Planting zones along the player's path (04-art-direction.md "Planting": frame the path, leave
        /// foot space clear): flat stone tops near the home jetty and the keeper landing, above the wet band.</summary>
        public const float HomeZoneRadius = 18f;
        public const float KeeperZoneRadius = 15f;
        public const float StoneMinHeight = 1.4f;
        /// <summary>Stone carries tufts only on near-flat tops (≤ 28°), never on ledge lips and faces.</summary>
        public static readonly float StoneMinUp = Mathf.Cos(28f * Mathf.Deg2Rad);
        private const int Seed = 20261217;

        public static string Apply()
        {
            BuilderUtil.RefuseDirtyScenes();
            Scene scene = SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(Sea1Builder.ScenePath, OpenSceneMode.Single);
            Transform world = scene.GetRootGameObjects().Single(g => g.name == "World").transform;

            Transform existingCover = world.Find(RootName);
            var grass = new List<MeshRenderer>();
            var occluders = new List<MeshRenderer>();
            foreach (MeshRenderer r in world.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || r.sharedMaterial == null) continue;
                if (r.GetComponent<MeshFilter>() == null || r.GetComponent<MeshFilter>().sharedMesh == null) continue;
                if (BuilderUtil.IsLodCopy(r.name)) continue;
                if (existingCover != null && r.transform.IsChildOf(existingCover)) continue;
                string shader = r.sharedMaterial.shader.name;
                if (shader == "MyVrGame/Sea1Pelagic" || shader == ShaderName) continue;
                // Tree crowns and the existing fringe blades neither carry tufts nor block them.
                if (IsTreeOrBlades(r)) continue;
                if (IsGrass(r) || IsPlantedStone(r)) grass.Add(r);
                else occluders.Add(r);
            }
            if (grass.Count == 0) throw new InvalidOperationException("Sea1 has no grass ground.");

            // Sample the grass ground from above; anything else on top (rocks, houses, paths) blocks a tuft.
            var samples = new List<(Vector3, Vector3)>();
            Scene preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var surfaces = new Dictionary<MeshRenderer, MeshCollider>();
                foreach (MeshRenderer r in grass.Concat(occluders))
                {
                    var go = new GameObject(r.name);
                    SceneManager.MoveGameObjectToScene(go, preview);
                    go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                    go.transform.localScale = r.transform.lossyScale;
                    var mc = go.AddComponent<MeshCollider>();
                    mc.sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                    surfaces.Add(r, mc);
                }
                Physics.SyncTransforms();
                PhysicsScene physics = preview.GetPhysicsScene();
                foreach (MeshRenderer r in grass)
                {
                    Bounds b = r.bounds;
                    MeshCollider surface = surfaces[r];
                    bool stone = !IsGrass(r);
                    for (float x = b.min.x; x <= b.max.x; x += SampleStep)
                    for (float z = b.min.z; z <= b.max.z; z += SampleStep)
                    {
                        // Deterministic jitter inside the sample cell so rows never show.
                        float jx = Frac(Mathf.Sin(x * 12.9898f + z * 78.233f) * 43758.55f) * SampleStep;
                        float jz = Frac(Mathf.Sin(x * 39.346f + z * 11.135f) * 24634.63f) * SampleStep;
                        var origin = new Vector3(x + jx, b.max.y + 20f, z + jz);
                        // Overlapping bounds must not let a meadow's samples plant the wet stone below it.
                        if (!physics.Raycast(origin, Vector3.down, out RaycastHit hit, b.size.y + 40f) ||
                            hit.collider != surface) continue;
                        // Stone carries tufts only inside the path zones and above the wet band.
                        if (stone && !CanPlantOnStone(hit.point, hit.normal)) continue;
                        samples.Add((hit.point, hit.normal));
                    }
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }

            List<GroundCoverScatter.Tuft> tufts = GroundCoverScatter.Place(samples, Seed);
            if (tufts.Count >= GroundCoverScatter.MaxTufts)
                Debug.LogWarning($"Sea1 ground cover hit the {GroundCoverScatter.MaxTufts}-tuft budget; thinned evenly by hash.");
            Material material = EnsureMaterial(EnsureAtlas());

            // Rebuild the scene root from scratch; chunk meshes are overwritten in place and stale ones removed.
            Transform old = world.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(RootName).transform;
            root.SetParent(world, false);
            BuilderUtil.EnsureFolder(MeshRoot);
            var fans = root.gameObject.AddComponent<Sea1Grass>();
            fans.material = material;
            fans.blades = SaveMesh(MeshRoot + "/Grass.asset", Blades());
            fans.placements = tufts.Where(t => Species(t) == 0).Select(Placement).ToArray();
            int chunks = 0;
            foreach (var group in tufts.GroupBy(t => (Mathf.FloorToInt(t.Position.x / ChunkSize), Mathf.FloorToInt(t.Position.z / ChunkSize))))
            {
                Vector3 centre = new Vector3((group.Key.Item1 + .5f) * ChunkSize, group.Average(t => t.Position.y), (group.Key.Item2 + .5f) * ChunkSize);
                var plants = group.ToList();
                string path = $"{MeshRoot}/Tufts_{group.Key.Item1}_{group.Key.Item2}.asset";
                Mesh saved = SaveMesh(path, ChunkMesh(plants, centre));
                var go = new GameObject($"Tufts_{group.Key.Item1}_{group.Key.Item2}");
                go.transform.SetParent(root, false);
                go.transform.position = centre;
                go.AddComponent<MeshFilter>().sharedMesh = saved;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
                var lod = go.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(CullScreenHeight, new Renderer[] { renderer }) });
                lod.RecalculateBounds();
                // Size from the cell, not from the tufts: a sparse chunk would otherwise vanish a few metres away.
                lod.size = ChunkSize + .4f;
                chunks++;
            }
            int removed = BuilderUtil.SaveAndPruneMeshes(scene, MeshRoot, "");
            return $"Sea1 ground cover: {tufts.Count} plants ({fans.placements.Length} instanced grass fans) in {chunks} chunks ({tufts.Count * GroundCoverScatter.TrianglesPerTuft} tris) on {grass.Count} grass meshes " +
                   $"from {samples.Count} samples, {removed} stale chunks removed.";
        }

        private static bool IsPlantedStone(Renderer r)
        {
            if (r.sharedMaterial.shader.name != "MyVrGame/Sea1Slate") return false;
            // Steps and quay faces are foot space: never planted.
            if (r.name.Contains("Steps") || r.name.Contains("Quay")) return false;
            Bounds b = r.bounds;
            return b.SqrDistance(Sea1Builder.HomeJettyRoot) < HomeZoneRadius * HomeZoneRadius ||
                   b.SqrDistance(Sea1ShelvesBuilder.KeeperProbe) < KeeperZoneRadius * KeeperZoneRadius;
        }

        public static bool CanPlantOnStone(Vector3 p, Vector3 normal)
        {
            if (p.y < StoneMinHeight || normal.y < StoneMinUp) return false;
            Vector2 xz = new Vector2(p.x, p.z);
            return (xz - new Vector2(Sea1Builder.HomeJettyRoot.x, Sea1Builder.HomeJettyRoot.z)).sqrMagnitude < HomeZoneRadius * HomeZoneRadius ||
                   (xz - new Vector2(Sea1ShelvesBuilder.KeeperProbe.x, Sea1ShelvesBuilder.KeeperProbe.z)).sqrMagnitude < KeeperZoneRadius * KeeperZoneRadius;
        }

        private static bool IsTreeOrBlades(Renderer r)
        {
            string n = r.sharedMaterial.name;
            // Leaves, bark and fringe always; "Grass" only for the coast blade shader (not the LH_Grass turf ground).
            return n.Contains("Leaves") || n.Contains("Bark") || n.Contains("Fringe") ||
                   (n.Contains("Grass") && r.sharedMaterial.shader.name == "MyVrGame/ReferenceCoast" &&
                    r.sharedMaterial.IsKeywordEnabled("_COAST_GRASS"));
        }

        /// <summary>Grass ground: the island turf material (URP Lit "LH_Grass") or any material named turf/grass/meadow.</summary>
        public static bool IsGrass(Renderer r)
        {
            string n = r.sharedMaterial.name.ToLowerInvariant();
            return n.Contains("grass") || n.Contains("turf") || n.Contains("meadow");
        }

        private static Mesh SaveMesh(string path, Mesh mesh)
        {
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, saved);
            EditorUtility.SetDirty(saved);
            Object.DestroyImmediate(mesh);
            return saved;
        }

        private static Matrix4x4 Placement(GroundCoverScatter.Tuft tuft)
        {
            Quaternion orient = Quaternion.FromToRotation(Vector3.up, tuft.Up) * Quaternion.Euler(0f, tuft.Yaw, 0f);
            return Matrix4x4.TRS(tuft.Position, orient, Vector3.one * tuft.Scale);
        }

        // Three bent cards per instance, each with its own fade seed.
        private static Mesh Blades()
        {
            var mesh = new Mesh { name = "Sea1 bent grass" };
            var v = new List<Vector3>();
            var nrm = new List<Vector3>();
            var uv = new List<Vector2>();
            var col = new List<Color32>();
            var seed = new List<Vector2>();
            var tri = new List<int>();
            for (int q = 0; q < 3; q++)
            {
                var rotation = Quaternion.Euler(0, q * 60f, 0);
                Vector3 head = rotation * Vector3.forward;
                Vector3 side = rotation * Vector3.right * TuftWidth * .5f;
                Vector3 p = head * .032f - Vector3.up * .022f;
                Vector3 tip = p + Vector3.up * (TuftHeight * (1f - .085f * q)) + Vector3.right * .047f;
                int first = v.Count;
                v.Add(p - side); v.Add(p + side); v.Add(tip + side); v.Add(tip - side);
                Color32 tint = new Color(1f, 1f - .044f * q, 1f - .08f * q);
                for (int i = 0; i < 4; i++) { nrm.Add(head); col.Add(tint); seed.Add(new Vector2((q + .5f) / 3f, 0)); }
                Panel(0, first, uv, tri);
            }
            mesh.SetVertices(v);
            mesh.SetNormals(nrm);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, seed);
            mesh.SetUVs(2, new Vector3[v.Count]); // instance origin is the pivot
            mesh.SetColors(col);
            mesh.SetTriangles(tri, 0);
            Bounds b = mesh.bounds;
            b.Expand(.2f);
            mesh.bounds = b;
            return mesh;
        }

        private static void Panel(int tile, int first, List<Vector2> uv, List<int> tri)
        {
            float left = (tile + .018f) * .25f, right = (tile + .982f) * .25f;
            uv.Add(new Vector2(left, 0)); uv.Add(new Vector2(right, 0));
            uv.Add(new Vector2(right, 1)); uv.Add(new Vector2(left, 1));
            if (tile == 1) // The moss panel fans out from a raised middle vertex.
            {
                uv.Add(new Vector2((left + right) * .5f, .5f));
                for (int i = 0; i < 4; i++)
                {
                    tri.Add(first + 4); tri.Add(first + (i + 1) % 4); tri.Add(first + i);
                }
                return;
            }
            tri.Add(first); tri.Add(first + 2); tri.Add(first + 1);
            tri.Add(first); tri.Add(first + 3); tri.Add(first + 2);
        }

        private static int Species(GroundCoverScatter.Tuft t)
        {
            float k = Frac(t.Yaw * .0861f);
            return k < .17f ? 2 : k < .42f ? 3 : 0;
        }

        private static Mesh ChunkMesh(List<GroundCoverScatter.Tuft> tufts, Vector3 centre)
        {
            var v = new List<Vector3>();
            var nrm = new List<Vector3>();
            var uv = new List<Vector2>();
            var col = new List<Color32>();
            var seed = new List<Vector2>();
            var pivot = new List<Vector3>();
            var tri = new List<int>();
            foreach (var t in tufts)
            {
                // One value per tuft: Sea1Tuft drops the whole tuft at its own distance (no coverage dither).
                var s = new Vector2(Frac(Mathf.Sin(t.Position.x * 12.9898f + t.Position.z * 78.233f) * 43758.5453f), 0);
                Quaternion orient = Quaternion.FromToRotation(Vector3.up, t.Up) * Quaternion.Euler(0f, t.Yaw, 0f);
                int species = Species(t);
                float h = (species == 2 ? .315f : .475f) * t.Scale;
                float w = (species == 3 ? .647f : TuftWidth) * t.Scale;
                // Tint per tuft: moss green with some dry straw (palette lichen / moss #6F8F4F).
                float k = Frac(Mathf.Sin(t.Position.x * 3.1f + t.Position.z * 5.7f) * 9137.3f);
                Color tint = Color.Lerp(new Color(.94f, 1f, .92f), new Color(1f, .97f, .86f), k * k);
                Color32 c = tint;
                // Sink the rim so the moss cannot read as a line floating above a sloping rock.
                {
                    Quaternion padRot = Quaternion.FromToRotation(Vector3.up, t.Normal) * Quaternion.Euler(0f, t.Yaw + 37f, 0f);
                    // Smaller seat: a wide pad read as a flat lime disc on bare stone at 15-25 m (art review, grove8).
                    Vector3 r = padRot * Vector3.right * (w * .5f), f = padRot * Vector3.forward * (w * .5f);
                    Vector3 p = t.Position - centre - t.Normal * (w * .046f);
                    int p0 = v.Count;
                    v.Add(p - r - f); v.Add(p + r - f); v.Add(p + r + f); v.Add(p - r + f);
                    v.Add(t.Position - centre + t.Normal * (w * .053f));
                    Color32 pc = c;
                    pc.a = 0;
                    for (int j = 0; j < 5; j++) { nrm.Add(t.Normal); col.Add(pc); seed.Add(s); }
                    Panel(1, p0, uv, tri);
                }
                while (pivot.Count < v.Count) pivot.Add(t.Position - centre);
                if (species == 0) continue;
                for (int q = 0; q < 3; q++)
                {
                    Quaternion rot = orient * Quaternion.Euler(0f, q * 60f, 0f);
                    Vector3 right = rot * Vector3.right * (w * .5f), up = rot * Vector3.up * h, face = rot * Vector3.forward;
                    // Tuck the spreading shoulders into the moss. Avoid a ring of identical upright fans.
                    Vector3 basePos = t.Position - centre - t.Up * (h * .14f);
                    up += face * (w * (q - .7f) * .12f);
                    int i0 = v.Count;
                    v.Add(basePos - right); v.Add(basePos + right); v.Add(basePos + right + up); v.Add(basePos - right + up);
                    for (int j = 0; j < 4; j++) { nrm.Add(face); col.Add(c); seed.Add(s); }
                    Panel(species, i0, uv, tri);
                }
                // One pivot per tuft: every vertex of a card gets the same distance fade, so Sea1Tuft can drop the
                // card before rasterisation without tearing it (code review, grove11).
                while (pivot.Count < v.Count) pivot.Add(t.Position - centre);
            }
            var mesh = new Mesh { name = "Sea1Tufts" };
            mesh.indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(v);
            mesh.SetNormals(nrm);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, seed);
            mesh.SetUVs(2, pivot);
            mesh.SetColors(col);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            // Room for the sway so the chunk is not culled while its tips lean out.
            Bounds b = mesh.bounds;
            b.Expand(.2f);
            mesh.bounds = b;
            return mesh;
        }

        private static Texture2D EnsureAtlas()
        {
            BuilderUtil.EnsureFolder(Path.GetDirectoryName(AtlasPath).Replace('\\', '/'));
            bool copied = Quest3ArtBuilder.CopyIfChanged(Directory.GetParent(Application.dataPath).FullName,
                "Art/textures/Sea1Slate/Sea1Tuft.png", AtlasPath);
            return ImportAtlas(AtlasPath, 1024, copied);
        }

        internal static Texture2D ImportAtlas(string path, int size, bool changed)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
            if (!changed && importer.mipMapsPreserveCoverage && importer.mipmapEnabled && importer.sRGBTexture && importer.anisoLevel == 4 &&
                importer.alphaIsTransparency && importer.wrapMode == TextureWrapMode.Clamp && android.overridden &&
                android.format == TextureImporterFormat.ASTC_4x4 && android.maxTextureSize == size && importer.filterMode == FilterMode.Trilinear)
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.mipMapsPreserveCoverage = true; // tufts must not thin out in the distance
            importer.alphaTestReferenceValue = .5f;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android", overridden = true, maxTextureSize = size, format = TextureImporterFormat.ASTC_4x4,
            });
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material EnsureMaterial(Texture2D atlas)
        {
            Shader shader = Shader.Find(ShaderName);
            if (shader == null) throw new InvalidOperationException("Missing shader " + ShaderName);
            var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (m == null)
            {
                m = new Material(shader) { name = "M_Sea1Tuft" };
                AssetDatabase.CreateAsset(m, MaterialPath);
            }
            m.shader = shader;
            m.SetTexture("_BaseMap", atlas);
            m.SetColor("_BaseColor", CoverCast);
            m.SetFloat("_Cutoff", .5f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static float Frac(float x) => x - Mathf.Floor(x);
    }
}

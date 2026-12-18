using System.Collections.Generic;
using MyVrGame.EditorTools.Builders;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.Environment.Tests
{
    // 04-art-direction.md "Sea1 Showcase", vegetation: vertex wind, trunks rooted. Reads built state: fails until
    // Sea1FoliageBuilder.Apply() has run.
    public class Sea1FoliageTests
    {
        [Test]
        public void Planting_MeadowAndStoneHaveSeparateSprayLimits()
        {
            var p = Sea1Builder.HomeJettyRoot;
            p.y = GroundCoverScatter.MinHeightAboveSea;
            Assert.IsFalse(Sea1GroundCoverBuilder.CanPlantOnStone(p, Vector3.up));
            p.y = Sea1GroundCoverBuilder.StoneMinHeight;
            Assert.IsTrue(Sea1GroundCoverBuilder.CanPlantOnStone(p, Vector3.up));
            Assert.IsFalse(Sea1GroundCoverBuilder.CanPlantOnStone(p, Vector3.right));
            Assert.IsFalse(Sea1GroundCoverBuilder.CanPlantOnStone(p + Vector3.forward * 150f, Vector3.up));
        }

        [Test]
        public void Sea1GroundCover_InstancesBladeFansAndCullsIntactCards()
        {
            Scene scene = SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Sea1Builder.ScenePath, OpenSceneMode.Additive);
            try
            {
                Transform world = System.Array.Find(scene.GetRootGameObjects(), go => go.name == "World").transform;
                Assert.AreEqual(2, world.Find(Sea1FoliageBuilder.Grove).GetComponentInChildren<LODGroup>().lodCount);
                Transform cover = world.Find(Sea1GroundCoverBuilder.RootName);
                var grass = cover.GetComponent<Sea1Grass>();
                Assert.IsNotNull(grass);
                Assert.IsTrue(grass.enabled && grass.material.enableInstancing);
                Assert.AreSame(cover.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial, grass.material);
                Assert.AreEqual(12, grass.blades.vertexCount);
                Assert.AreEqual(18, grass.blades.GetIndexCount(0));
                Assert.Greater(grass.placements.Length * 3, 1500, "three blade cards on each grass tuft");
                foreach (var uv in grass.blades.uv) Assert.Less(uv.x, .25f);
                var roots = new HashSet<Vector3>();
                foreach (var m in grass.placements)
                {
                    Assert.GreaterOrEqual(m.GetPosition().y, GroundCoverScatter.MinHeightAboveSea - .0001f);
                    Assert.IsTrue(roots.Add(m.GetPosition()), "duplicate blade fan");
                }
                int tris = (int)grass.blades.GetIndexCount(0) / 3 * grass.placements.Length;
                foreach (MeshFilter filter in cover.GetComponentsInChildren<MeshFilter>())
                {
                    Mesh m = filter.sharedMesh;
                    Assert.IsTrue(m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1),
                        m.name + ": per-tuft seed for whole-card thinning");
                    Assert.IsNotNull(filter.GetComponent<LODGroup>(), m.name + " culls as a chunk");
                    Assert.IsTrue(m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord2),
                        m.name + ": per-tuft pivot so a card fades whole and can be dropped in the vertex stage");
                    var pivots = new List<Vector3>();
                    m.GetUVs(2, pivots);
                    int[] indices = m.triangles;
                    foreach (int index in indices) Assert.Less(index, m.vertexCount, m.name + ": triangle index in range");
                    var uv0 = m.uv;
                    var vertices = m.vertices;
                    var normals = m.normals;
                    for (int q = 0; q < pivots.Count;)
                    {
                        bool moss = uv0[q].x < .5f;
                        int length = moss ? 5 : 4;
                        Assert.GreaterOrEqual(filter.transform.TransformPoint(pivots[q]).y,
                            GroundCoverScatter.MinHeightAboveSea - .0001f, m.name + " in the wet band");
                        // The moss crown is visible. Bury the entire perimeter in the sampled rock plane.
                        if (moss)
                        {
                            for (int j = 0; j < 4; j++)
                                Assert.Less(Vector3.Dot(vertices[q + j] - pivots[q], normals[q]), 0f);
                            Assert.Greater(Vector3.Dot(vertices[q + 4] - pivots[q], normals[q]), 0f);
                        }
                        for (int k = 1; k < length; k++)
                            Assert.AreEqual(0f, (pivots[q + k] - pivots[q]).sqrMagnitude, 1e-8f, m.name + " torn pivot " + q);
                        q += length;
                    }
                    foreach (Vector2 uv in uv0)
                        Assert.GreaterOrEqual(uv.x, .25f, "blade fan drawn twice");
                    tris += (int)m.GetIndexCount(0) / 3;
                }
                Assert.LessOrEqual(tris, GroundCoverScatter.MaxTufts * GroundCoverScatter.TrianglesPerTuft);
                var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(Sea1GroundCoverBuilder.AtlasPath);
                Assert.AreEqual(atlas.height * 2, atlas.width, "grass, moss, thrift and scrub panels");
                Assert.Greater(atlas.mipmapCount, 1);
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Sea1Trees_HaveRootedWindWeights()
        {
            var windLeaves = AssetDatabase.LoadAssetAtPath<Material>(Sea1FoliageBuilder.WindLeavesPath);
            var windBark = AssetDatabase.LoadAssetAtPath<Material>(Sea1FoliageBuilder.WindBarkPath);
            Assert.IsNotNull(windLeaves);
            Assert.IsNotNull(windBark);
            Assert.IsTrue(windLeaves.IsKeywordEnabled(Sea1FoliageBuilder.WindKeyword));
            Assert.IsTrue(windLeaves.IsKeywordEnabled("_COAST_PINE"));
            Assert.AreEqual(1f, windLeaves.GetFloat("_Coverage"));
            Color cast = windLeaves.GetColor("_BaseColor");
            for (int ch = 0; ch < 3; ch++)
                Assert.AreEqual(Sea1FoliageBuilder.NeedleCast[ch], cast[ch], 1e-3f, "teal needle cast");
            Assert.Greater(Sea1FoliageBuilder.NeedleCast.b, Sea1FoliageBuilder.NeedleCast.r, "cooler than the painted spray");
            Assert.AreEqual((int)UnityEngine.Rendering.RenderQueue.AlphaTest, windLeaves.renderQueue);
            Assert.AreEqual(Sea1FoliageBuilder.SprayPath, AssetDatabase.GetAssetPath(windLeaves.GetTexture("_BaseMap")));
            var sprays = (TextureImporter)AssetImporter.GetAtPath(Sea1FoliageBuilder.SprayPath);
            Assert.IsTrue(sprays.mipmapEnabled && sprays.mipMapsPreserveCoverage);
            Assert.AreEqual(TextureImporterFormat.ASTC_4x4, sprays.GetPlatformTextureSettings("Android").format);
            Assert.IsTrue(windBark.IsKeywordEnabled(Sea1FoliageBuilder.WindKeyword));
            Scene scene = SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Sea1Builder.ScenePath, OpenSceneMode.Additive);
            try
            {
                int trees = 0;
                var keeperParts = new HashSet<Mesh>();
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (root.name != "World") continue;
                    var headland = root.transform.Find("ReferenceCoast/Keeper headland");
                    // Local wall volume plus the trim and a small sway allowance, from ch1_reference_keeper.cottage.
                    var cabin = new Bounds(new Vector3(6.8f, 6.23f, -.75f), new Vector3(5.26f, 2.88f, 3.5f));
                    foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>())
                    {
                        Material m = r.sharedMaterial;
                        if (m == null) continue;
                        Assert.AreNotEqual(Sea1FoliageBuilder.LeavesMaterial, m.name, r.name + " still on the shared, still leaves");
                        Assert.AreNotEqual(Sea1FoliageBuilder.BarkMaterial, m.name, r.name + " still on the shared, still bark");
                        if (m != windLeaves && m != windBark) continue;
                        Mesh mesh = r.GetComponent<MeshFilter>().sharedMesh;
                        StringAssert.StartsWith(Sea1FoliageBuilder.MeshRoot, AssetDatabase.GetAssetPath(mesh), r.name + " needs its baked copy");
                        if (r.transform.IsChildOf(headland) && keeperParts.Add(mesh))
                        {
                            var toLand = headland.worldToLocalMatrix * r.localToWorldMatrix;
                            Assert.IsFalse(System.Array.Exists(mesh.vertices, v => cabin.Contains(toLand.MultiplyPoint3x4(v))),
                                r.name + " crosses the cottage");
                        }
                        Color32[] c = mesh.colors32;
                        Assert.That(c.Length, Is.GreaterThan(0), r.name);
                        int rooted = 0, swaying = 0;
                        foreach (Color32 x in c)
                        {
                            float w = FoliageWind.DecodeAlpha(x.a / 255f);
                            if (w < .05f) rooted++;
                            if (w > .3f) swaying++;
                        }
                        Assert.That(rooted, Is.GreaterThan(c.Length / 10), r.name + ": trunk bases must stay still");
                        Assert.That(swaying, Is.GreaterThan(c.Length / 20), r.name + ": crowns must sway");
                        trees++;
                    }
                }
                Assert.AreEqual(4, keeperParts.Count, "Keeper bark and needles at both LODs");
                Assert.That(trees, Is.GreaterThanOrEqualTo(4));
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void SharedTreeMaterials_StayStillOutsideSea1()
        {
            // LampRoom and archived scenes use the shared originals; only the Sea1 copies may carry wind.
            foreach (string name in new[] { Sea1FoliageBuilder.LeavesMaterial, Sea1FoliageBuilder.BarkMaterial })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/ReferenceCoast/" + name + ".mat");
                Assert.IsNotNull(m, name);
                Assert.IsFalse(m.IsKeywordEnabled(Sea1FoliageBuilder.WindKeyword), name);
            }
        }

        [Test]
        public void Sea1GroundCover_IsCoverageCutChunksCulledAtDistance()
        {
            Scene scene = SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Sea1Builder.ScenePath, OpenSceneMode.Additive);
            try
            {
                Transform root = null;
                foreach (GameObject g in scene.GetRootGameObjects())
                    if (g.name == "World") root = g.transform.Find(Sea1GroundCoverBuilder.RootName);
                Assert.IsNotNull(root, "run Sea1GroundCoverBuilder.Apply()");
                int tris = 0;
                foreach (Transform chunk in root)
                {
                    var r = chunk.GetComponent<MeshRenderer>();
                    Assert.AreEqual(Sea1GroundCoverBuilder.ShaderName, r.sharedMaterial.shader.name);
                    Assert.IsTrue(r.sharedMaterial.enableInstancing);
                    Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, r.shadowCastingMode);
                    LOD[] lods = chunk.GetComponent<LODGroup>().GetLODs();
                    Assert.AreEqual(1, lods.Length);
                    Assert.AreEqual(Sea1GroundCoverBuilder.CullScreenHeight, lods[0].screenRelativeTransitionHeight, 1e-4f);
                    // Culled within ~20-40 m with the Quest 3 vertical FOV (~96 deg): only near the path, never at the horizon.
                    float cull = GroundCoverScatter.CullDistance(chunk.GetComponent<LODGroup>().size, 96f, lods[0].screenRelativeTransitionHeight);
                    Assert.That(cull, Is.InRange(15f, 45f), chunk.name);
                    tris += chunk.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3;
                }
                Assert.That(root.childCount, Is.GreaterThan(0));
                Assert.That(tris, Is.LessThanOrEqualTo(GroundCoverScatter.MaxTufts * GroundCoverScatter.TrianglesPerTuft));
                // Alpha-to-coverage cut, drawn with the opaque/alpha-test queue (never sorted, never blended).
                var material = root.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial;
                Assert.AreEqual((int)UnityEngine.Rendering.RenderQueue.AlphaTest, material.renderQueue);
                string tuft = System.IO.File.ReadAllText("Assets/_Game/Art/Shaders/Sea1Tuft.shader");
                StringAssert.Contains("AlphaToMask On", tuft);
                Color cover = AssetDatabase.LoadAssetAtPath<Material>(Sea1GroundCoverBuilder.MaterialPath).GetColor("_BaseColor");
                Assert.Less(cover.g, .9f, "ground cover tinted down from white");
                // The distance fade is binary per card; a fractional fade would dither through MSAA 2x coverage.
                StringAssert.Contains("? 1.0 : 0.0", tuft);
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}

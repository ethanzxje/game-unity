using MyVrGame.EditorTools.Builders;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.Environment.Tests
{
    // 04-art-direction.md "Sea1 Showcase" Stone row: one family of stratified blocks, occluded joints in vertex colour.
    // The scene test reads built state: it fails until Sea1RockBuilder.Apply() has run.
    public class Sea1StoneTests
    {
        [Test]
        public void OriginalName_StripsEveryAoSuffix()
        {
            Assert.AreEqual("Reef", Sea1RockBuilder.OriginalName("Reef"));
            Assert.AreEqual("Reef", Sea1RockBuilder.OriginalName("Reef_AO"));
            Assert.AreEqual("Reef", Sea1RockBuilder.OriginalName("Reef_AO_AO"));
        }

        [Test]
        public void StableKey_IsDeterministicAndSeparatesPaths()
        {
            Assert.AreEqual(Sea1RockBuilder.StableKey("World/SeaRocks_A"), Sea1RockBuilder.StableKey("World/SeaRocks_A"));
            Assert.AreNotEqual(Sea1RockBuilder.StableKey("World/SeaRocks_A"), Sea1RockBuilder.StableKey("World/SeaRocks_B"));
            Assert.AreEqual("811c9dc5", Sea1RockBuilder.StableKey(""), "FNV-1a offset basis");
        }

        [Test]
        public void Sea1Stone_EveryRockSharesTheSlateFamilyWithBakedOcclusion()
        {
            Scene scene = SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Sea1Builder.ScenePath, OpenSceneMode.Additive);
            try
            {
                var wet = AssetDatabase.LoadAssetAtPath<Material>(Sea1RockBuilder.WetStonePath);
                var warm = AssetDatabase.LoadAssetAtPath<Material>(Sea1RockBuilder.WarmStonePath);
                Assert.IsNotNull(wet);
                Assert.IsNotNull(warm);
                Assert.AreSame(wet.shader, warm.shader, "one stone family");
                Assert.IsTrue(wet.IsKeywordEnabled(Sea1RockBuilder.AoKeyword));
                Assert.IsTrue(warm.IsKeywordEnabled(Sea1RockBuilder.AoKeyword));
                var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(Sea1RockBuilder.DetailPath);
                Assert.IsNotNull(normal);
                Assert.AreSame(normal, wet.GetTexture("_DetailNormal"));
                Assert.AreSame(normal, warm.GetTexture("_DetailNormal"));
                var importer = (TextureImporter)AssetImporter.GetAtPath(Sea1RockBuilder.DetailPath);
                Assert.AreEqual(TextureImporterType.NormalMap, importer.textureType);
                Assert.IsTrue(importer.mipmapEnabled);
                Assert.AreEqual(TextureImporterFormat.ASTC_4x4, importer.GetPlatformTextureSettings("Android").format);
                int rocks = 0, warmRocks = 0, vertices = 0, occluded = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (root.name != "World") continue;
                    Transform shelves = root.transform.Find(Sea1RockBuilder.Shelves);
                    Assert.IsNotNull(shelves);
                    Assert.IsEmpty(shelves.GetComponentsInChildren<Collider>(true), "no added collision surface");
                    Assert.AreEqual(10, shelves.childCount, "ten formations from sea1_strata.py");
                    foreach (Transform formation in shelves)
                    {
                        Assert.That(Vector3.Dot(formation.up, Vector3.up), Is.GreaterThan(.99f), formation.name);
                        LOD[] tiers = formation.GetComponent<LODGroup>().GetLODs();
                        Assert.AreEqual(4, tiers.Length, formation.name);
                        int last = int.MaxValue;
                        for (int i = 0; i < tiers.Length; i++)
                        {
                            Assert.AreEqual(1, tiers[i].renderers.Length);
                            var renderer = tiers[i].renderers[0];
                            Assert.AreEqual(formation.name + "_LOD" + i, renderer.name);
                            Assert.AreEqual(i != 0, BuilderUtil.IsLodCopy(renderer.name), renderer.name);
                            Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                            int indices = (int)mesh.GetIndexCount(0);
                            Assert.That(indices, Is.InRange(3, last - 1), renderer.name);
                            last = indices;
                            if (i == 0)
                            {
                                Assert.That(renderer.lightmapIndex, Is.InRange(0, 65533), renderer.name);
                                if (renderer.name.Contains("TidalArch"))
                                    Assert.That(renderer.bounds.max.y, Is.GreaterThan(10f), "arch shelves cannot be upside down");
                            }
                        }
                    }
                    foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>())
                    {
                        if (!r.enabled || r.sharedMaterial == null) continue;
                        if (Sea1RockBuilder.IsBedRock(r)) Assert.Fail(r.name + " still uses the second rock style");
                        if (r.sharedMaterial != wet && r.sharedMaterial != warm) continue;
                        Mesh mesh = r.GetComponent<MeshFilter>().sharedMesh;
                        Color32[] colors = mesh.colors32;
                        Assert.That(colors.Length, Is.EqualTo(mesh.vertexCount), r.name + " needs baked occlusion");
                        foreach (Color32 c in colors)
                        {
                            Assert.That(c.r, Is.GreaterThanOrEqualTo(MyVrGame.Water.RockAmbientOcclusion.Encode(0f)));
                            if (c.r < 255) occluded++;
                        }
                        vertices += colors.Length;
                        if (r.lightmapIndex >= 0)
                            Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1),
                                r.name + " lost its lightmap UVs");
                        rocks++;
                        if (r.sharedMaterial == warm) warmRocks++;
                    }
                }
                // Counts from the stone pass in docs/captures/sea1-showcase/README.md (21 renderers incl. LODs; arch,
                // scree, headland and layered rock on the warm tint).
                Assert.That(rocks, Is.GreaterThanOrEqualTo(15));
                Assert.That(warmRocks, Is.GreaterThanOrEqualTo(4), "arch and keeper headland keep their warm tint");
                Assert.That(occluded, Is.GreaterThan(vertices / 10), "joints and contacts must actually be darkened");
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}

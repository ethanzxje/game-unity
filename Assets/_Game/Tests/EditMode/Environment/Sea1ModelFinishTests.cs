using System.Collections.Generic;
using MyVrGame.EditorTools.Builders;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.Environment.Tests
{
    // 04-art-direction.md "Sea1 Showcase": low high-frequency texture detail, weathered matte wood. The team's wood maps
    // carry a regular grain that read as stripes on the S33 deck. Reads built state: run Sea1ModelFinishBuilder.Apply().
    public class Sea1ModelFinishTests
    {
        [Test]
        public void Tower_ReusesWeatheredStoneInItsExistingMaterial()
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(ReferenceCoastBuilder.MaterialRoot + "/M_RefCoastIvoryAshlar.mat");
            Texture map = m.GetTexture("_BaseMap");
            Assert.AreEqual("LH_StoneCream_Albedo", map.name);
            Assert.LessOrEqual(map.width, 1024);
            Assert.AreEqual(-1f, m.GetFloat("_Surface"));
        }

        [Test]
        public void Sea1Lods_OneOwnerPerRenderer()
        {
            Scene scene = SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Sea1Builder.ScenePath, OpenSceneMode.Additive);
            try
            {
                var owners = new Dictionary<Renderer, LODGroup>();
                foreach (var root in scene.GetRootGameObjects())
                foreach (var group in root.GetComponentsInChildren<LODGroup>(true))
                foreach (var tier in group.GetLODs())
                foreach (var part in tier.renderers)
                {
                    Assert.IsNotNull(part, group.name);
                    if (owners.TryGetValue(part, out var owner))
                        Assert.AreSame(owner, group, part.name + " belongs to multiple LOD groups");
                    else owners.Add(part, group);
                }
                Assert.IsNotEmpty(owners);
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Sea1Joinery_HasTwoVisualTiersAndGroundedFeet()
        {
            Scene scene = SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Sea1Builder.ScenePath, OpenSceneMode.Additive);
            try
            {
                int count = 0, near = 0;
                foreach (var root in scene.GetRootGameObjects())
                {
                    if (root.name != "World") continue;
                    var keeper = root.transform.Find("ReferenceCoast/Keeper headland");
                    var cottage = keeper.Find("Keeper_CottageAndRails_LOD0").GetComponent<Renderer>().sharedMaterial;
                    Assert.AreSame(cottage, keeper.Find("Keeper_CottageAndRails_LOD1").GetComponent<Renderer>().sharedMaterial);
                    Assert.AreEqual(MarineWoodFinishBuilder.WoodShader, cottage.shader.name);
                    Assert.AreEqual(4f, cottage.GetFloat("_WoodMode"));
                    Assert.AreEqual("MarineWoodColor", cottage.GetTexture("_WoodColor").name);
                    Assert.AreEqual("MarineWoodDetail", cottage.GetTexture("_WoodData").name);
                    foreach (string pier in new[] { "Jetty", "HomeJetty" })
                    {
                        var dressing = root.transform.Find(pier + "/Dressing").GetComponent<LODGroup>();
                        Assert.AreEqual(.11f, dressing.GetLODs()[0].screenRelativeTransitionHeight, .001f, pier);
                    }
                }
                foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name != "Sea1 joinery") continue;
                    count++;
                    Assert.IsEmpty(t.GetComponentsInChildren<Collider>(true));
                    Assert.IsEmpty(t.GetComponentsInChildren<MonoBehaviour>(true));
                    var lods = t.GetComponentInParent<LODGroup>().GetLODs();
                    Assert.AreEqual(2, lods.Length);
                    int Tris(int tier)
                    {
                        int total = 0;
                        foreach (var r in lods[tier].renderers)
                        {
                            if (!r.transform.IsChildOf(t)) continue;
                            StringAssert.EndsWith("_LOD" + tier, r.name);
                            Assert.IsNotNull(r.sharedMaterial);
                            var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                            Assert.IsFalse(mesh.isReadable, r.name + " retained a CPU copy");
                            if (!r.name.Contains("_Ash_"))
                                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), r.name);
                            if (root.name == "World" && tier == 0)
                            {
                                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1), r.name);
                                Assert.That(r.lightmapIndex, Is.InRange(0, LightmapSettings.lightmaps.Length - 1), r.name);
                            }
                            total += (int)mesh.GetIndexCount(0) / 3;
                        }
                        return total;
                    }
                    int high = Tris(0);
                    near += high;
                    Assert.That(Tris(1), Is.InRange(1, high - 1), t.parent.name);
                    if (t.parent.name == "Keeper headland")
                    {
                        var cottage = t.parent.Find("Keeper_CottageAndRails_LOD0").GetComponent<Renderer>().bounds;
                        Assert.IsTrue(cottage.Intersects(t.GetChild(0).GetComponent<Renderer>().bounds), "Cottage frame detached");
                    }
                    if (t.parent.name == "HomeHouse")
                    {
                        foreach (var tier in new[] { 0, 1 })
                            Assert.Less(t.Find("Craft_Landing_Timber_LOD" + tier).GetComponent<Renderer>().bounds.min.y, -.5f);
                    }
                    if (t.parent.name == "RowBoatEdit1_Quest3")
                    {
                        Assert.Greater(Vector3.Dot(t.up, t.parent.parent.up), .999f, "Sole must be level with hull");
                        Assert.AreEqual(Vector3.zero, t.localPosition);
                    }
                    if (t.parent.name == "PlayerOarArt")
                    {
                        foreach (Transform part in t)
                            Assert.AreEqual(t.parent.Find(PlayerRowingVisualBuilder.AshName).gameObject.layer,
                                part.gameObject.layer, part.name);
                        Transform low = t.Find("Craft_Oar_Ash_LOD1");
                        Assert.AreEqual(Vector3.zero, low.localPosition);
                        Assert.AreEqual(Quaternion.identity, low.localRotation);
                        Bounds far = low.GetComponent<MeshFilter>().sharedMesh.bounds;
                        Bounds original = t.parent.Find(PlayerRowingVisualBuilder.AshName).GetComponent<MeshFilter>().sharedMesh.bounds;
                        Assert.AreEqual(original.min.y, far.min.y, .001f);
                        Assert.AreEqual(original.max.y, far.max.y, .001f);
                        Assert.AreEqual(original.size.x, far.size.x, .003f);
                    }
                }
                Assert.AreEqual(7, count, "home, keeper cottage, two piers, hull, two oars");
                // Even with every site present, the joinery must stay below 3% of a 750k view.
                Assert.LessOrEqual(near, 20000, "joinery LOD0 triangles near the dock");
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }


        [Test]
        public void Sea1Wood_UsesCalmMatteFinishCopies()
        {
            Scene scene = SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(Sea1Builder.ScenePath, OpenSceneMode.Additive);
            try
            {
                int finished = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                foreach (Material m in renderer.sharedMaterials)
                {
                    if (m == null) continue;
                    Assert.IsFalse(Sea1ModelFinishBuilder.Finishes.ContainsKey(m.name),
                        renderer.name + " still uses the striped original " + m.name);
                    if (!m.name.StartsWith(Sea1ModelFinishBuilder.Prefix)) continue;
                    finished++;
                    Assert.LessOrEqual(m.GetFloat("_Smoothness"), Sea1ModelFinishBuilder.MaxSmoothness + 1e-4f, m.name);
                    string map = AssetDatabase.GetAssetPath(m.GetTexture("_BaseMap"));
                    StringAssert.StartsWith(Sea1ModelFinishBuilder.TextureRoot + "/", map, m.name);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(map);
                    TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
                    Assert.IsTrue(importer.mipmapEnabled, map);
                    Assert.IsTrue(android.overridden, map);
                    Assert.That(android.format, Is.EqualTo(TextureImporterFormat.ASTC_4x4).Or.EqualTo(TextureImporterFormat.ASTC_6x6), map);
                    Assert.LessOrEqual(android.maxTextureSize, 1024, map);
                    Texture bump = m.GetTexture("_BumpMap");
                    if (bump != null)
                    {
                        var normal = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(bump));
                        Assert.AreEqual(TextureImporterType.NormalMap, normal.textureType, m.name + " normal map type");
                    }
                    Texture gloss = m.GetTexture("_MetallicGlossMap");
                    if (gloss != null && AssetDatabase.GetAssetPath(gloss).StartsWith(Sea1ModelFinishBuilder.TextureRoot))
                    {
                        var mask = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(gloss));
                        Assert.IsFalse(mask.sRGBTexture, m.name + " metallic-smoothness mask is linear");
                        Assert.AreEqual(TextureImporterAlphaSource.FromInput, mask.alphaSource, m.name + " smoothness lives in alpha");
                    }
                    if (m.IsKeywordEnabled("_EMISSION") && m.GetTexture("_EmissionMap") != null)
                        Assert.AreSame(m.GetTexture("_BaseMap"), m.GetTexture("_EmissionMap"), m.name + " sky-bounce emission follows the calm albedo");
                }
                Assert.Greater(finished, 10, "house, dock and keeper-quay wood slots");
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Sea1WoodFinish_StaysOutOfTheSharedPrefabAndIntro()
        {
            // The team's WoodHouse prefab and the Intro keep the original maps; only Sea1 overrides its instance.
            foreach (string path in new[] { "Assets/_Game/Prefabs/Art/WoodHouse.prefab", "Assets/_Game/Scenes/Intro.unity" })
            foreach (string dependency in AssetDatabase.GetDependencies(path, true))
                StringAssert.DoesNotContain("Sea1Finish", dependency, path);
        }
    }
}

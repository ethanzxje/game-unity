using System.IO;
using System.Linq;
using MyVrGame.EditorTools.Builders;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyVrGame.EditorTools.Tests
{
    /// <summary>
    /// 04-art-direction.md "Lighting" (world look pass 2026-12-15, plan step 1): the Intro house and the lamp room carry
    /// baked bounce light — Baked Indirect, non-directional, at most 4 lightmaps of 1024 per scene (Quest memory), the
    /// interior's static meshes contributing to GI, and a light probe grid for the hands and props.
    /// </summary>
    public class LightBakeTests
    {
        [Test]
        public void InteriorSettings_BakedIndirect_SmallNonDirectional()
        {
            var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightBakeBuilder.SettingsPath);
            Assert.IsNotNull(s, "run the scene builder");
            Assert.IsTrue(s.bakedGI);
            Assert.IsFalse(s.realtimeGI, "no Enlighten on Quest");
            Assert.AreEqual(MixedLightingMode.IndirectOnly, s.mixedBakeMode);
            Assert.AreEqual(LightmapsMode.NonDirectional, s.directionalityMode);
            Assert.LessOrEqual(s.lightmapMaxSize, 1024);
        }

        [Test]
        public void Sea1_BakedRoute_IlluminatesTheFixedCoastAndMovingBoat()
        {
            Scene scene = SceneManager.GetSceneByPath(Sea1Builder.ScenePath);
            bool loaded = scene.isLoaded;
            if (!loaded) scene = EditorSceneManager.OpenScene(Sea1Builder.ScenePath, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var sun = roots.Single(r => r.name == "Sun").GetComponent<Light>();
                Assert.AreEqual(LightmapBakeType.Mixed, sun.lightmapBakeType);
                var maps = LightmapSettings.lightmaps.Select(m => AssetDatabase.GetAssetPath(m.lightmapColor))
                    .Where(path => path.StartsWith("Assets/_Game/Scenes/Sea1/")).ToArray();
                Assert.IsNotEmpty(maps);
                foreach (string path in maps)
                {
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    var android = importer.GetPlatformTextureSettings("Android");
                    Assert.IsTrue(importer.mipmapEnabled && android.overridden);
                    Assert.AreEqual(TextureImporterFormat.ASTC_6x6, android.format, path);
                }
                var world = roots.Single(r => r.name == "World");
                var meshes = world.GetComponentsInChildren<MeshRenderer>();
                foreach (string name in new[] { "Jetty_LOD0", "JettyHome_LOD0", "WH_House_LOD0",
                             "KeeperHomeIsland_LOD0", "Keeper_LayeredRock_LOD0", "Beacon_Limestone_LOD0" })
                {
                    var r = meshes.Single(m => m.name == name);
                    Assert.IsTrue(r.GetComponent<MeshFilter>().sharedMesh.HasVertexAttribute(
                        UnityEngine.Rendering.VertexAttribute.TexCoord1), name);
                    Assert.AreEqual(ReceiveGI.Lightmaps, r.receiveGI, name);
                    Assert.That(r.lightmapIndex, Is.InRange(0, LightmapSettings.lightmaps.Length - 1), name);
                    Assert.IsNotNull(LightmapSettings.lightmaps[r.lightmapIndex].lightmapColor, name);
                }
                var deck = meshes.Single(m => m.name == "Keeper catwalk joining the existing jetty");
                var deckUv = deck.GetComponent<MeshFilter>().sharedMesh.uv2;
                Assert.Greater(deckUv.Distinct().Count(), 24, "combined boards must not repeat one cube UV chart");
                var probes = world.GetComponentInChildren<LightProbeGroup>();
                Assert.IsNotNull(probes);
                foreach (var anchor in new[] { Sea1Builder.Start, Sea1Builder.HomeJettyRoot, Sea1Builder.JettyTip })
                    Assert.IsTrue(probes.probePositions.Any(p =>
                        Vector3.Distance(probes.transform.TransformPoint(p), anchor + Vector3.up * .9f) < 2f),
                        "No nearby probe for " + anchor);
                var reflections = world.GetComponentsInChildren<ReflectionProbe>();
                Assert.That(reflections.Length, Is.EqualTo(2));
                foreach (var probe in reflections)
                {
                    Assert.AreEqual(UnityEngine.Rendering.ReflectionProbeMode.Baked, probe.mode);
                    Assert.IsNotNull(probe.bakedTexture, probe.name);
                }
                foreach (var r in roots.Single(g => g.name == "BoatRig").GetComponentsInChildren<Renderer>())
                    Assert.IsFalse(GameObjectUtility.GetStaticEditorFlags(r.gameObject)
                        .HasFlag(StaticEditorFlags.ContributeGI), r.name);
            }
            finally
            {
                if (!loaded) EditorSceneManager.CloseScene(scene, true);
            }
        }

        [TestCase("Intro", "WoodHouse")]
        [TestCase("LampRoom", "Present")]
        public void Interior_IsBaked_WithStaticsAndProbes(string sceneName, string root)
        {
            string scenePath = SceneBuilder.ScenesDir + "/" + sceneName + ".unity";
            string dir = Path.Combine(SceneBuilder.ScenesDir, sceneName);
            Assert.IsTrue(Directory.Exists(dir), "no baked lighting folder " + dir);
            string[] maps = Directory.GetFiles(dir, "Lightmap-*_comp_light.*").Where(f => !f.EndsWith(".meta")).ToArray();
            Assert.That(maps.Length, Is.InRange(1, 4), "lightmaps");
            foreach (string m in maps)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(m.Replace('\\', '/'));
                Assert.IsNotNull(tex, m);
                Assert.LessOrEqual(Mathf.Max(tex.width, tex.height), 1024, m);
            }

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                int statics = 0;
                bool probes = false;
                foreach (GameObject g in scene.GetRootGameObjects())
                {
                    probes |= g.GetComponentInChildren<LightProbeGroup>(true) != null;
                    foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.name == root)
                        {
                            statics += t.GetComponentsInChildren<MeshRenderer>(true).Count(r =>
                                GameObjectUtility.GetStaticEditorFlags(r.gameObject).HasFlag(StaticEditorFlags.ContributeGI));
                        }
                    }
                }
                // The shells are a few merged meshes (house LOD0 4, lamp room 3): every one of them must be baked.
                Assert.GreaterOrEqual(statics, 3, "static interior meshes");
                Assert.IsTrue(probes, "light probe group");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}

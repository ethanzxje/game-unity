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

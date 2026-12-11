using System;
using System.Collections;
using System.Reflection;
using MyVrGame.Water;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MyVrGame.Water.Tests
{
    // Engine-loop behavior of the water: the source registers in the anchor on enable, the applier builds the radial
    // mesh in Awake, keeps it centred (snapped) and allocates nothing per frame (09-performance.md: 0 B GC per frame).
    public sealed class WaterRuntimeTests
    {
        private GameObject root;
        private WaterAnchor anchor;
        private WaveSet set;

        private static void SetField(object target, string name, object value)
        {
            FieldInfo f = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(f, name);
            f.SetValue(target, value);
        }

        [SetUp]
        public void SetUp()
        {
            anchor = ScriptableObject.CreateInstance<WaterAnchor>();
            set = ScriptableObject.CreateInstance<WaveSet>();
            set.Configure(new[]
            {
                new WaveComponent(20f, 3f, 0.014f, 1f, 0f), new WaveComponent(-35f, 1.9f, 0.011f, 1f, 0.3f),
                new WaveComponent(75f, 1.1f, 0.008f, 1f, 0.6f), new WaveComponent(130f, 0.7f, 0.005f, 1f, 0.2f),
            });
            root = new GameObject("Water");
            root.SetActive(false);
            var surface = new GameObject("Surface");
            surface.transform.SetParent(root.transform, false);
            MeshFilter filter = surface.AddComponent<MeshFilter>();
            surface.AddComponent<MeshRenderer>();
            WaterSource source = root.AddComponent<WaterSource>();
            SetField(source, "anchor", anchor);
            SetField(source, "waveSet", set);
            SetField(source, "levelY", 0.2f);
            var applier = root.AddComponent<WaterSurfaceApplier>();
            SetField(applier, "surface", filter);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(root);
            Object.Destroy(anchor);
            Object.Destroy(set);
        }

        [UnityTest]
        public IEnumerator Enable_RegistersTheAnchor_BuildsTheMesh_AndDisableClears()
        {
            root.SetActive(true);
            yield return null;
            Assert.IsNotNull(anchor.Query);
            anchor.Query.Sample(1f, 2f, 3f, out WaterPoint p);
            Assert.AreEqual(0.2f, p.SurfaceY, 0.04f);
            Mesh mesh = root.GetComponentInChildren<MeshFilter>().sharedMesh;
            Assert.IsNotNull(mesh);
            Assert.LessOrEqual(mesh.GetIndexCount(0) / 3, 40000, "water mesh triangles");
            root.SetActive(false);
            Assert.IsNull(anchor.Query);
        }

        [UnityTest]
        public IEnumerator LateUpdate_PerFrame_AllocatesNothing_AndShaderGlobalsFollowTheClock()
        {
            root.SetActive(true);
            yield return null;
            WaterSurfaceApplier applier = root.GetComponent<WaterSurfaceApplier>();
            applier.SetCenterOverride(new Vector3(4.2f, 0f, -3.3f));
            for (int i = 0; i < 5; i++)
            {
                yield return null;
            }
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 30; i++)
            {
                yield return null;
            }
            long after = GC.GetAllocatedBytesForCurrentThread();
            // The test runner itself allocates a little per yield; the applier's own cost is proven in the EditMode test
            // (200 Apply calls = 0 B). Here: well under one KB per frame including the runner.
            Assert.Less(after - before, 30 * 1024, "bytes over 30 frames incl. test runner");
            Assert.AreEqual(0.2f, Shader.GetGlobalFloat("_WaterLevel"), 1e-5f);
            Assert.AreEqual(applier.WaterNow, Shader.GetGlobalFloat(WaterTime.ShaderGlobal), 0.1f);
            Vector3 c = root.GetComponentInChildren<MeshFilter>().transform.position;
            Assert.AreEqual(4.2f, c.x, 0.1f);
            Assert.AreEqual(-3.3f, c.z, 0.1f);
        }
    }
}
